#!/usr/bin/env python3
"""
Force RGB Studio — Official Linux & Steam Deck (BlueZ D-Bus) Edition
Author & Owner: Mustafa Burak Özcan (RRechz)
License: MIT License with Mandatory Attribution (see LICENSE)
"""

import argparse
import asyncio
import colorsys
import json
import math
import os
import sys
import threading
import time
from pathlib import Path

try:
    from bleak import BleakClient, BleakScanner
except ImportError:
    print("Missing dependency: bleak. Install via: pip install bleak", file=sys.stderr)
    sys.exit(1)

CONFIG_SERVICE = "d7f010e0-660d-46e9-96c3-19c4148bdab5"
CONFIG_WRITE = "d7f010e1-660d-46e9-96c3-19c4148bdab5"
CONFIG_NOTIFY = "d7f010e2-660d-46e9-96c3-19c4148bdab5"

SEND_DATA_KEY = [51, 99, 157, 121, 242, 219, 162, 26, 170, 33, 139, 232, 116, 211, 88]
SERIAL_KEY = [
    161, 82, 213, 163, 245, 137, 246, 143, 240, 157, 72, 147, 234, 52, 49, 186, 195, 77, 198, 235,
    73, 96, 216, 163, 218, 42, 83, 141, 244, 97, 24, 191, 174, 215, 111, 81, 228, 160, 217, 146,
]
FACTORY_LIGHTING_24 = bytes([
    0xFF, 0x00, 0x00, 0x00, 0x00, 0x20,
    0x00, 0xFF, 0x00, 0x10, 0x80, 0x40,
    0x00, 0x00, 0xFF, 0x40, 0x80, 0x80,
    0x80, 0x80, 0x80, 0xA0, 0x80, 0xFF,
])
DEFAULT_NAME_PREFIXES = ("AL-", "NS2286", "AOLION", "XPERT", "EASYSMX", "FANTECH", "MACHENIKE", "THUNDEROBOT", "KEYLINKER", "IINE")
DEFAULT_MAC_PREFIXES = ("98:B6:E9", "98:B6:EA", "98:B6:EC", "98:B6:ED")


def _build_crc_table():
    tbl = []
    for v in range(256):
        crc = v
        for _ in range(8):
            crc = ((crc >> 1) ^ 0xEB) if (crc & 1) else (crc >> 1)
        tbl.append(crc & 0xFF)
    return tbl


CRC_TABLE = _build_crc_table()


def crc8(data: bytes) -> int:
    crc = 0
    for b in data:
        crc = CRC_TABLE[crc ^ b]
    return crc


def scramble(pkt: bytes) -> bytes:
    n = len(pkt)
    out = bytearray(n)
    b2, b3 = pkt[2], pkt[3]
    s = (b2 + b3) & 0xFF
    out[0] = pkt[0] ^ ((s - 154) & 0xFF)
    out[1] = pkt[1] ^ ((s + 155) & 0xFF)
    out[2] = ((b2 - 173) & 0xFF) ^ b3
    out[3] = ((b3 + 191) & 0xFF) ^ 219
    for i in range(4, n - 1):
        out[i] = pkt[i] ^ ((s - SEND_DATA_KEY[i - 4]) & 0xFF)
    out[n - 1] = pkt[n - 1]
    off = (out[3] & 2) * 10
    for i in range(n):
        out[i] ^= SERIAL_KEY[off + i]
    return bytes(out)


def unscramble(pkt: bytes) -> bytes:
    n = len(pkt)
    off = 20 if ((pkt[3] ^ SERIAL_KEY[3]) & 2) else 0
    out = bytearray(pkt[i] ^ SERIAL_KEY[off + i] for i in range(n))
    b3 = ((out[3] ^ 219) - 191) & 0xFF
    out[3] = b3
    b2 = ((out[2] ^ b3) + 173) & 0xFF
    out[2] = b2
    s = (b2 + b3) & 0xFF
    out[1] ^= (s + 155) & 0xFF
    out[0] ^= (s - 154) & 0xFF
    for i in range(4, n - 1):
        out[i] ^= (s - SEND_DATA_KEY[i - 4]) & 0xFF
    return bytes(out)


def build_packet(opcode: int, payload: bytes, serial: int, len_override: int | None, nonce: int) -> bytes:
    total_len = len(payload) + 5
    len_byte = len_override if len_override is not None else total_len
    body = bytearray([opcode, len_byte, serial, nonce]) + bytearray(payload)
    body.append(crc8(body))
    return scramble(bytes(body))


def parse_hex(hex_str: str) -> tuple[int, int, int]:
    c = hex_str.strip().lstrip("#")
    if len(c) != 6:
        raise ValueError(f"Invalid hex color: {hex_str}")
    return int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16)


class LinuxKeyLinkerBle:
    def __init__(self):
        self.client: BleakClient | None = None
        self.address: str | None = None
        self.name: str = ""
        self._serial = 0
        self._nonce = 0x5A
        self._rx_queue: asyncio.Queue[bytes] = asyncio.Queue()
        self._baseline24 = bytearray(FACTORY_LIGHTING_24)

    @staticmethod
    async def scan_controllers(timeout: float = 5.0) -> list[tuple[str, str]]:
        devices = await BleakScanner.discover(timeout=timeout)
        matches = []
        for d in devices:
            name = (d.name or "").upper()
            addr = (d.address or "").upper()
            if any(p in name for p in DEFAULT_NAME_PREFIXES) or any(addr.startswith(m) for m in DEFAULT_MAC_PREFIXES):
                matches.append((d.address, d.name or d.address))
        return matches

    async def connect(self, address: str | None = None) -> bool:
        if not address:
            found = await self.scan_controllers(5.0)
            if not found:
                return False
            address, self.name = found[0]
        else:
            self.name = address

        self.address = address
        self.client = BleakClient(address)
        await self.client.connect()
        await self.client.start_notify(CONFIG_NOTIFY, self._on_notify)

        try:
            raw = await self._read_lighting()
            if raw and len(raw) == 25 and raw[0] == 24:
                self._baseline24 = bytearray(raw[1:25])
        except Exception:
            pass
        return True

    def _on_notify(self, _sender, data: bytearray):
        self._rx_queue.put_nowait(bytes(data))

    async def _exchange(self, opcode: int, payload: bytes, ser_override: int | None = None, len_override: int | None = None) -> bytes:
        assert self.client is not None
        if ser_override is not None:
            ser = ser_override
        else:
            self._serial = (self._serial + 1) & 0xFF
            ser = self._serial
        self._nonce = (self._nonce * 37 + 11) & 0xFF
        pkt = build_packet(opcode, payload, ser, len_override, self._nonce)

        while not self._rx_queue.empty():
            self._rx_queue.get_nowait()

        await self.client.write_gatt_char(CONFIG_WRITE, pkt, response=True)

        deadline = time.monotonic() + 2.5
        while time.monotonic() < deadline:
            try:
                raw = await asyncio.wait_for(self._rx_queue.get(), timeout=max(0.05, deadline - time.monotonic()))
            except asyncio.TimeoutError:
                break
            if len(raw) < 5:
                continue
            dec = unscramble(raw)
            if crc8(dec[:-1]) == dec[-1] and (dec[1] & 0x1F) == len(raw) and dec[0] == 0x19 and dec[2] == ser:
                return dec[4:-1]
        raise TimeoutError(f"BLE timeout waiting for reply to 0x{opcode:02X}")

    async def _read_lighting(self) -> bytes:
        first = await self._exchange(0xB7, bytes([0]))
        expected = first[0] + 1
        data = bytearray(first)
        idx = 1
        while len(data) < expected and idx < 16:
            more = await self._exchange(0xB7, bytes([idx]))
            if not more:
                break
            data.extend(more)
            idx += 1
        return bytes(data)

    async def set_solid_rgb(self, r: int, g: int, b: int, brightness_pct: int = 100) -> bool:
        clamped = max(0, min(100, brightness_pct))
        hw_bright = round(clamped * 255 / 100)
        sr, sg, sb = (0, 0, 0) if clamped == 0 else (r, g, b)
        rec = bytearray(self._baseline24)
        for off in range(0, 24, 6):
            rec[off] = sr
            rec[off + 1] = sg
            rec[off + 2] = sb
            rec[off + 5] = hw_bright
        return await self.write_lighting_24(bytes(rec))

    async def write_lighting_24(self, rec24: bytes) -> bool:
        full = bytes([len(rec24)]) + rec24
        for idx, offset in enumerate(range(0, len(full), 15)):
            chunk = full[offset : offset + 15]
            counter = idx + 1
            ser = ((counter & 1) << 7) | ((idx & 0x0F) << 3) | (counter & 7)
            len_byte = ((counter & 7) << 5) | ((len(chunk) + 5) & 0x1F)
            ack = await self._exchange(0x37, chunk, ser, len_byte)
            if ack[:3] != b"\x02\xdf\xaa":
                return False
            if offset + 15 < len(full):
                await asyncio.sleep(0.09)
        self._baseline24 = bytearray(rec24)
        return True

    async def read_battery(self) -> tuple[int, bool] | None:
        result = None
        try:
            payload = await self._exchange(0x1D, bytes([0x02, 0xDF, 0xAB]), None, 8)
            if payload and len(payload) >= 5 and payload[1] == 0xDF and payload[2] == 0xAA:
                status = payload[4]
                charging = bool(status & 0x10)
                level = 4 if (status & 0x80) else (3 if (status & 0x40) else (2 if (status & 0x20) else 1))
                result = (level * 25, charging)
        except Exception:
            pass
        try:
            self._serial = (self._serial + 1) & 0xFF
            self._nonce = (self._nonce * 37 + 11) & 0xFF
            norm = build_packet(0x1E, b"", self._serial, None, self._nonce)
            await self.client.write_gatt_char(CONFIG_WRITE, norm, response=True)
        except Exception:
            pass
        return result

    async def disconnect(self):
        if self.client and self.client.is_connected:
            await self.client.disconnect()


async def run_cli(args):
    if args.scan:
        found = await LinuxKeyLinkerBle.scan_controllers(5.0)
        if not found:
            print("No compatible KeyLinker BLE controllers found.")
        else:
            for addr, name in found:
                print(f"Found: {name} ({addr})")
        return

    ble = LinuxKeyLinkerBle()
    ok = await ble.connect(args.mac)
    if not ok:
        print("Controller not found. Make sure Bluetooth is enabled and controller is powered on.", file=sys.stderr)
        sys.exit(2)

    try:
        if args.battery:
            pwr = await ble.read_battery()
            if pwr:
                print(f"Battery: ~{pwr[0]}% | Charging: {pwr[1]}")
            else:
                print("Battery query unsupported by this controller.")
        elif args.factory:
            await ble.write_lighting_24(FACTORY_LIGHTING_24)
            print("Restored factory RGB.")
        elif args.off:
            await ble.set_solid_rgb(0, 0, 0, 0)
            print("Lights turned off.")
        elif args.mode == "solid":
            r, g, b = parse_hex(args.color)
            await ble.set_solid_rgb(r, g, b, args.brightness)
            print(f"Applied {args.color} at {args.brightness}% brightness to {ble.name}.")
        elif args.mode in ("rainbow", "breathing", "dual"):
            r1, g1, b1 = parse_hex(args.color)
            r2, g2, b2 = parse_hex(args.color2)
            print(f"Running {args.mode} mode on {ble.name} (Ctrl+C to stop)...")
            phase = 0.0
            while True:
                if args.mode == "rainbow":
                    phase = (phase + args.speed * 0.02) % 1.0
                    rf, gf, bf = colorsys.hsv_to_rgb(phase, 1.0, 1.0)
                    await ble.set_solid_rgb(int(rf * 255), int(gf * 255), int(bf * 255), args.brightness)
                elif args.mode == "breathing":
                    phase = (phase + args.speed * 0.1) % (math.pi * 2)
                    br = int(args.brightness * (0.15 + 0.85 * (0.5 + 0.5 * math.sin(phase))))
                    await ble.set_solid_rgb(r1, g1, b1, br)
                elif args.mode == "dual":
                    phase = (phase + args.speed * 0.09) % (math.pi * 2)
                    t = 0.5 + 0.5 * math.sin(phase)
                    await ble.set_solid_rgb(int(r1 + (r2 - r1) * t), int(g1 + (g2 - g1) * t), int(b1 + (b2 - b1) * t), args.brightness)
                await asyncio.sleep(0.55)
    finally:
        await ble.disconnect()


def launch_minimal_gui():
    import tkinter as tk
    from tkinter import colorchooser

    loop = asyncio.new_event_loop()
    threading.Thread(target=loop.run_forever, daemon=True).start()
    ble = LinuxKeyLinkerBle()

    root = tk.Tk()
    root.title("Force RGB Studio — Linux / SteamOS")
    root.geometry("460x340")
    root.resizable(False, False)
    root.configure(bg="#F8F7F4")

    status_var = tk.StringVar(value="Connecting via BlueZ BLE...")
    hex_var = tk.StringVar(value="#00D4FF")
    bright_var = tk.IntVar(value=100)

    tk.Label(root, text="FORCE RGB STUDIO  ·  LINUX / STEAMOS", bg="#F8F7F4", fg="#787670", font=("Monospace", 8)).pack(anchor="w", padx=22, pady=(18, 2))
    tk.Label(root, text="Controller lighting, effortlessly.", bg="#F8F7F4", fg="#141413", font=("Sans", 15, "bold")).pack(anchor="w", padx=22, pady=(0, 12))
    tk.Label(root, textvariable=status_var, bg="#F8F7F4", fg="#16824B", font=("Sans", 9, "bold")).pack(anchor="w", padx=22, pady=(0, 10))

    row = tk.Frame(root, bg="#FFFFFF", highlightbackground="#E6E4DF", highlightthickness=1)
    row.pack(fill="x", padx=22, pady=6)
    tk.Label(row, text="HEX Color:", bg="#FFFFFF", fg="#2E2D2A").grid(row=0, column=0, padx=12, pady=12, sticky="w")
    tk.Entry(row, textvariable=hex_var, width=12, bg="#F4F3EF", relief="flat").grid(row=0, column=1, padx=6)

    def pick_color():
        c = colorchooser.askcolor(color=hex_var.get())[1]
        if c:
            hex_var.set(c.upper())
            apply_now()

    tk.Button(row, text="Pick Color", command=pick_color, bg="#141413", fg="#FFFFFF", relief="flat", padx=12, pady=4).grid(row=0, column=2, padx=10)

    tk.Label(row, text="Brightness:", bg="#FFFFFF", fg="#2E2D2A").grid(row=1, column=0, padx=12, pady=(0, 12), sticky="w")
    tk.Scale(row, from_=0, to=100, orient="horizontal", variable=bright_var, bg="#FFFFFF", highlightthickness=0, length=240).grid(row=1, column=1, columnspan=2, padx=6, pady=(0, 10))

    def apply_now():
        try:
            r, g, b = parse_hex(hex_var.get())
            br = bright_var.get()
            asyncio.run_coroutine_threadsafe(ble.set_solid_rgb(r, g, b, br), loop)
            status_var.set(f"Applied {hex_var.get()} · {br}%")
        except Exception as ex:
            status_var.set(f"Error: {ex}")

    btns = tk.Frame(root, bg="#F8F7F4")
    btns.pack(fill="x", padx=22, pady=14)
    tk.Button(btns, text="Apply Color  →", command=apply_now, bg="#141413", fg="#FFFFFF", relief="flat", padx=18, pady=8, font=("Sans", 10, "bold")).pack(side="left")
    tk.Button(btns, text="Lights Off", command=lambda: asyncio.run_coroutine_threadsafe(ble.set_solid_rgb(0, 0, 0, 0), loop), bg="#FFFFFF", fg="#141413", relief="solid", bd=1, padx=14, pady=8).pack(side="right")

    async def init_connect():
        ok = await ble.connect(None)
        root.after(0, lambda: status_var.set(f"Connected · {ble.name}" if ok else "Controller not found (check Bluetooth)"))

    asyncio.run_coroutine_threadsafe(init_connect(), loop)
    root.mainloop()
    asyncio.run_coroutine_threadsafe(ble.disconnect(), loop)


def main():
    p = argparse.ArgumentParser(description="Force RGB Studio for Linux & Steam Deck (BlueZ BLE)")
    p.add_argument("--scan", action="store_true", help="Scan for nearby compatible controllers")
    p.add_argument("--mac", type=str, default=None, help="Controller BLE MAC address")
    p.add_argument("--color", type=str, default="#00D4FF", help="Primary hex color (e.g. #00D4FF)")
    p.add_argument("--color2", type=str, default="#A000FF", help="Secondary hex color for dual mode")
    p.add_argument("--brightness", type=int, default=100, help="Hardware brightness 0..100")
    p.add_argument("--mode", choices=["solid", "rainbow", "breathing", "dual"], default="solid")
    p.add_argument("--speed", type=int, default=5, help="Effect speed 1..10")
    p.add_argument("--off", action="store_true", help="Turn RGB lights off")
    p.add_argument("--factory", action="store_true", help="Restore factory RGB record")
    p.add_argument("--battery", action="store_true", help="Read controller battery level and charging status")
    p.add_argument("--gui", action="store_true", help="Launch minimalist desktop GUI")
    args = p.parse_args()

    if args.gui or len(sys.argv) == 1:
        launch_minimal_gui()
    else:
        asyncio.run(run_cli(args))


if __name__ == "__main__":
    main()

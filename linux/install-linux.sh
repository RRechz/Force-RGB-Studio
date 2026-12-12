#!/usr/bin/env bash
set -euo pipefail

APP_DIR="$HOME/.local/share/force-rgb-studio"
BIN_DIR="$HOME/.local/bin"
DESKTOP_DIR="$HOME/.local/share/applications"

echo "Installing Force RGB Studio for Linux / SteamOS..."
mkdir -p "$APP_DIR" "$BIN_DIR" "$DESKTOP_DIR"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cp "$SCRIPT_DIR/force_rgb_linux.py" "$APP_DIR/force_rgb_linux.py"
chmod +x "$APP_DIR/force_rgb_linux.py"

python3 -m venv "$APP_DIR/venv"
"$APP_DIR/venv/bin/pip" install --quiet --upgrade pip bleak

cat > "$BIN_DIR/force-rgb" <<'EOF'
#!/usr/bin/env bash
exec "$HOME/.local/share/force-rgb-studio/venv/bin/python" "$HOME/.local/share/force-rgb-studio/force_rgb_linux.py" "$@"
EOF
chmod +x "$BIN_DIR/force-rgb"

cat > "$DESKTOP_DIR/force-rgb-studio.desktop" <<EOF
[Desktop Entry]
Name=Force RGB Studio
Comment=Minimalist RGB lighting studio for GamePower Force RGB & KeyLinker controllers
Exec=$BIN_DIR/force-rgb --gui
Terminal=false
Type=Application
Categories=Utility;Game;
EOF

echo "Installed successfully!"
echo "  CLI : force-rgb --color '#00D4FF' --brightness 100"
echo "  GUI : force-rgb --gui  (also added to your Application Menu)"

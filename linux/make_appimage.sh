#!/bin/bash
set -e

APPDIR=/root/SuperVolume.AppDir
rm -rf "$APPDIR"
mkdir -p "$APPDIR/usr/bin"
mkdir -p "$APPDIR/usr/share/applications"
mkdir -p "$APPDIR/usr/share/icons/hicolor/512x512/apps"
mkdir -p "$APPDIR/usr/share/icons/hicolor/scalable/apps"

# Copiar binário
cp /root/sv_build/dist/supervolume "$APPDIR/usr/bin/supervolume"
chmod 755 "$APPDIR/usr/bin/supervolume"

# Copiar ícones
cp /mnt/c/SuperVolume/linux/supervolume.png "$APPDIR/supervolume.png"
cp /mnt/c/SuperVolume/linux/supervolume.png "$APPDIR/.DirIcon"
cp /mnt/c/SuperVolume/linux/supervolume.png "$APPDIR/usr/share/icons/hicolor/512x512/apps/supervolume.png"
cp /mnt/c/SuperVolume/linux/supervolume.svg "$APPDIR/usr/share/icons/hicolor/scalable/apps/supervolume.svg"

# Criar supervolume.desktop na raiz do AppDir
cat << 'EOF_DESK' > "$APPDIR/supervolume.desktop"
[Desktop Entry]
Version=1.0
Type=Application
Name=SuperVolume
GenericName=Amplificador de Volume 300%
Comment=Amplificador de volume global até 300% com alta fidelidade para Linux
Exec=supervolume %U
Icon=supervolume
Terminal=false
Categories=AudioVideo;Audio;Mixer;Player;
Keywords=volume;audio;sound;boost;amplifier;pipewire;pulseaudio;
StartupNotify=true
EOF_DESK
chmod 644 "$APPDIR/supervolume.desktop"
cp "$APPDIR/supervolume.desktop" "$APPDIR/usr/share/applications/supervolume.desktop"

# Criar script AppRun inteligente
cat << 'EOF_APPRUN' > "$APPDIR/AppRun"
#!/bin/bash
HERE="$(dirname "$(readlink -f "${0}")")"
export PATH="${HERE}/usr/bin:${PATH}"
export LD_LIBRARY_PATH="${HERE}/usr/lib:${LD_LIBRARY_PATH}"

# Integração automática opcional com o menu de aplicativos se executado em desktop gráfico
DESKTOP_TARGET="$HOME/.local/share/applications/supervolume.desktop"
ICON_TARGET_DIR="$HOME/.local/share/icons/hicolor/512x512/apps"
ICON_TARGET="$ICON_TARGET_DIR/supervolume.png"

if [ -n "$APPIMAGE" ] && [ ! -f "$DESKTOP_TARGET" ] && [ -n "$DISPLAY" ]; then
    mkdir -p "$HOME/.local/share/applications" "$ICON_TARGET_DIR"
    cp "$HERE/supervolume.png" "$ICON_TARGET" 2>/dev/null || true
    cat << DESK_INST > "$DESKTOP_TARGET"
[Desktop Entry]
Version=1.0
Type=Application
Name=SuperVolume
GenericName=Amplificador de Volume 300%
Comment=Amplificador de volume global até 300% com alta fidelidade para Linux
Exec="$APPIMAGE" %U
Icon=supervolume
Terminal=false
Categories=AudioVideo;Audio;Mixer;Player;
Keywords=volume;audio;sound;boost;amplifier;pipewire;pulseaudio;
StartupNotify=true
DESK_INST
    chmod +x "$DESKTOP_TARGET" 2>/dev/null || true
fi

exec "${HERE}/usr/bin/supervolume" "$@"
EOF_APPRUN
chmod 755 "$APPDIR/AppRun"

# Gerar AppImage
export ARCH=x86_64
/root/squashfs-root/AppRun "$APPDIR" /root/SuperVolume-1.0.0-x86_64.AppImage

# Copiar para pasta dist do Windows
cp /root/SuperVolume-1.0.0-x86_64.AppImage /mnt/c/SuperVolume/linux/dist/SuperVolume-1.0.0-x86_64.AppImage
chmod 755 /mnt/c/SuperVolume/linux/dist/SuperVolume-1.0.0-x86_64.AppImage

echo "AppImage gerado com sucesso em /mnt/c/SuperVolume/linux/dist/SuperVolume-1.0.0-x86_64.AppImage"

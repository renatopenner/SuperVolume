#!/bin/bash
set -e

PKG_DIR=/root/deb_pkg/supervolume_1.0.0_amd64
rm -rf /root/deb_pkg
mkdir -p "$PKG_DIR/DEBIAN"
mkdir -p "$PKG_DIR/usr/bin"
mkdir -p "$PKG_DIR/usr/share/applications"
mkdir -p "$PKG_DIR/usr/share/icons/hicolor/512x512/apps"
mkdir -p "$PKG_DIR/usr/share/icons/hicolor/256x256/apps"
mkdir -p "$PKG_DIR/usr/share/icons/hicolor/scalable/apps"
mkdir -p "$PKG_DIR/usr/share/doc/supervolume"

# Copiar binário ELF
cp /root/sv_build/dist/supervolume "$PKG_DIR/usr/bin/supervolume"
chmod 755 "$PKG_DIR/usr/bin/supervolume"

# Copiar ícones
cp /mnt/c/SuperVolume/linux/supervolume.png "$PKG_DIR/usr/share/icons/hicolor/512x512/apps/supervolume.png"
cp /mnt/c/SuperVolume/linux/supervolume.png "$PKG_DIR/usr/share/icons/hicolor/256x256/apps/supervolume.png"
cp /mnt/c/SuperVolume/linux/supervolume.svg "$PKG_DIR/usr/share/icons/hicolor/scalable/apps/supervolume.svg"

# Criar supervolume.desktop
cat << 'EOF_DESK' > "$PKG_DIR/usr/share/applications/supervolume.desktop"
[Desktop Entry]
Version=1.0
Type=Application
Name=SuperVolume
GenericName=Amplificador de Volume 300%
Comment=Amplificador de volume global até 300% com alta fidelidade para Linux
Exec=/usr/bin/supervolume
Icon=supervolume
Terminal=false
Categories=AudioVideo;Audio;Mixer;Player;
Keywords=volume;audio;sound;boost;amplifier;pipewire;pulseaudio;
StartupNotify=true
EOF_DESK
chmod 644 "$PKG_DIR/usr/share/applications/supervolume.desktop"

# Criar DEBIAN/control
cat << 'EOF_CTRL' > "$PKG_DIR/DEBIAN/control"
Package: supervolume
Version: 1.0.0
Section: sound
Priority: optional
Architecture: amd64
Depends: libc6 (>= 2.17), libasound2, pulseaudio-utils | pipewire-pulse
Maintainer: Renato Penner Soares <renato@pennertech.com.br>
Installed-Size: 14000
Homepage: https://github.com/renatopenner/SuperVolume
Description: SuperVolume - Amplificador de Volume Global ate 300% para Linux
 SuperVolume e um aplicativo gratuito e moderno para amplificar o volume
 do computador alem do limite convencional de 100%, alcancando ate 300% (+9.5 dB)
 com maxima fidelidade e sem distorcao.
 .
 Totalmente compativel com PipeWire e PulseAudio no Ubuntu, Debian, Linux Mint,
 Pop!_OS e demais distribuicoes.
 Desenvolvido por Renato Penner Soares (Engenheiro da Computacao).
EOF_CTRL

# Criar DEBIAN/postinst
cat << 'EOF_POST' > "$PKG_DIR/DEBIAN/postinst"
#!/bin/sh
set -e
if which update-desktop-database >/dev/null 2>&1; then
    update-desktop-database /usr/share/applications || true
fi
if which gtk-update-icon-cache >/dev/null 2>&1; then
    gtk-update-icon-cache -f -t /usr/share/icons/hicolor || true
fi
exit 0
EOF_POST
chmod 755 "$PKG_DIR/DEBIAN/postinst"

# Criar DEBIAN/postrm
cat << 'EOF_POSTRM' > "$PKG_DIR/DEBIAN/postrm"
#!/bin/sh
set -e
if which update-desktop-database >/dev/null 2>&1; then
    update-desktop-database /usr/share/applications || true
fi
if which gtk-update-icon-cache >/dev/null 2>&1; then
    gtk-update-icon-cache -f -t /usr/share/icons/hicolor || true
fi
exit 0
EOF_POSTRM
chmod 755 "$PKG_DIR/DEBIAN/postrm"

# Construir pacote .deb
dpkg-deb --build --root-owner-group "$PKG_DIR" /root/deb_pkg/supervolume_1.0.0_amd64.deb

# Copiar para pasta do Windows
mkdir -p /mnt/c/SuperVolume/linux/dist
cp /root/deb_pkg/supervolume_1.0.0_amd64.deb /mnt/c/SuperVolume/linux/dist/supervolume_1.0.0_amd64.deb
cp /root/sv_build/dist/supervolume /mnt/c/SuperVolume/linux/dist/supervolume

echo "Pacote DEB e executavel gerados com sucesso!"

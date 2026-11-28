#!/bin/bash
# SuperVolume Linux Installer - Por Renato Penner Soares
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BIN_SRC=""
ICON_SRC=""

# Identificar binário fonte
if [ -f "$SCRIPT_DIR/supervolume" ]; then
    BIN_SRC="$SCRIPT_DIR/supervolume"
elif [ -f "$SCRIPT_DIR/dist/supervolume" ]; then
    BIN_SRC="$SCRIPT_DIR/dist/supervolume"
elif [ -f "$SCRIPT_DIR/SuperVolume-1.0.0-x86_64.AppImage" ]; then
    BIN_SRC="$SCRIPT_DIR/SuperVolume-1.0.0-x86_64.AppImage"
fi

# Identificar ícone fonte
if [ -f "$SCRIPT_DIR/supervolume.png" ]; then
    ICON_SRC="$SCRIPT_DIR/supervolume.png"
elif [ -f "$SCRIPT_DIR/dist/supervolume.png" ]; then
    ICON_SRC="$SCRIPT_DIR/dist/supervolume.png"
fi

# Notificação gráfica ou terminal
notify() {
    local msg="$1"
    if which zenity >/dev/null 2>&1; then
        zenity --info --title="SuperVolume" --text="$msg" --width=350 2>/dev/null || true
    elif which kdialog >/dev/null 2>&1; then
        kdialog --title "SuperVolume" --msgbox "$msg" 2>/dev/null || true
    else
        echo -e "\n\033[1;36m[SuperVolume]\033[0m $msg\n"
    fi
}

ask_confirm() {
    local prompt="$1"
    if which zenity >/dev/null 2>&1; then
        zenity --question --title="Instalador SuperVolume" --text="$prompt" --width=380 2>/dev/null
        return $?
    elif which kdialog >/dev/null 2>&1; then
        kdialog --title "Instalador SuperVolume" --yesno "$prompt" 2>/dev/null
        return $?
    else
        read -p "$prompt (S/n): " ans
        [[ "$ans" =~ ^[Nn] ]] && return 1 || return 0
    fi
}

# Confirmação do usuário
if ! ask_confirm "Deseja instalar o SuperVolume no seu sistema?\n\n• Amplificador de Volume até 300% (+9.5 dB)\n• Suporte nativo a PipeWire e PulseAudio\n• Desenvolvido por Renato Penner"; then
    exit 0
fi

# Destinos
TARGET_BIN_DIR="$HOME/.local/bin"
TARGET_APPS_DIR="$HOME/.local/share/applications"
TARGET_ICONS_DIR="$HOME/.local/share/icons/hicolor/512x512/apps"

mkdir -p "$TARGET_BIN_DIR" "$TARGET_APPS_DIR" "$TARGET_ICONS_DIR"

# Instalar binário
if [ -n "$BIN_SRC" ]; then
    cp -f "$BIN_SRC" "$TARGET_BIN_DIR/supervolume"
    chmod 755 "$TARGET_BIN_DIR/supervolume"
fi

# Instalar ícone
if [ -n "$ICON_SRC" ]; then
    cp -f "$ICON_SRC" "$TARGET_ICONS_DIR/supervolume.png"
fi

# Criar atalho no Menu de Aplicativos (.desktop)
cat << 'EOF' > "$TARGET_APPS_DIR/supervolume.desktop"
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
EOF
chmod +x "$TARGET_APPS_DIR/supervolume.desktop"

# Atualizar bancos de dados do desktop se ferramentas existirem
if which update-desktop-database >/dev/null 2>&1; then
    update-desktop-database "$TARGET_APPS_DIR" 2>/dev/null || true
fi
if which gtk-update-icon-cache >/dev/null 2>&1; then
    gtk-update-icon-cache -f -t "$HOME/.local/share/icons/hicolor" 2>/dev/null || true
fi

notify "SuperVolume instalado com sucesso!\n\nVocê já pode abri-lo a qualquer momento pelo menu de aplicativos ou digitando 'supervolume'."

# Pergunta se deseja iniciar agora
if ask_confirm "Deseja abrir o SuperVolume agora?"; then
    "$TARGET_BIN_DIR/supervolume" &
fi

exit 0

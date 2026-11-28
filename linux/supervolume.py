#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
SuperVolume for Linux - Amplificador de Volume Global até 300%
Desenvolvido por Renato Penner Soares (Engenheiro da Computação)
Compatível com PipeWire e PulseAudio em qualquer distribuição Linux.
"""

import os
import sys
import math
import subprocess
import threading
import time
import re
import tkinter as tk
from tkinter import ttk, messagebox

APP_NAME = "SuperVolume"
APP_VERSION = "1.0.0"
AUTHOR = "Renato Penner"
MAX_VOLUME = 300

# Paleta Cyber Dark / Ciano
COLOR_BG = "#0B0E14"
COLOR_CARD = "#131923"
COLOR_CARD_BORDER = "#1E293B"
COLOR_ACCENT = "#00E5FF"
COLOR_ACCENT_HOVER = "#33EBFF"
COLOR_ACCENT_DARK = "#0099B8"
COLOR_TEXT_MAIN = "#F8FAFC"
COLOR_TEXT_MUTED = "#94A3B8"
COLOR_TEXT_DIM = "#64748B"
COLOR_PRESET_BG = "#1A2230"
COLOR_PRESET_BORDER = "#253347"
COLOR_PRESET_HOVER = "#243248"
COLOR_BOOST_ORANGE = "#FF9F1C"
COLOR_BOOST_RED = "#FF4040"

AUTOSTART_DIR = os.path.expanduser("~/.config/autostart")
AUTOSTART_FILE = os.path.join(AUTOSTART_DIR, "supervolume.desktop")

class LinuxAudioManager:
    """Gerenciador de áudio Linux com suporte universal a PulseAudio e PipeWire."""
    
    def __init__(self):
        self._cached_sink = None
        self._lock = threading.Lock()

    def _run_cmd(self, args):
        try:
            res = subprocess.run(args, capture_output=True, text=True, timeout=1.5)
            return res.stdout.strip()
        except Exception:
            return ""

    def get_default_sink(self):
        # Tenta obter sink padrão do pactl
        out = self._run_cmd(["pactl", "get-default-sink"])
        if out:
            return out
        # Fallback via pactl info
        info = self._run_cmd(["pactl", "info"])
        for line in info.splitlines():
            if "Default Sink:" in line:
                return line.split(":", 1)[1].strip()
        return "@DEFAULT_SINK@"

    def get_volume(self):
        """Retorna o volume atual como porcentagem inteira (ex: 100, 150, 300)."""
        sink = self.get_default_sink()
        out = self._run_cmd(["pactl", "get-sink-volume", sink])
        if not out:
            # Tenta com @DEFAULT_SINK@ genérico
            out = self._run_cmd(["pactl", "get-sink-volume", "@DEFAULT_SINK@"])
        
        matches = re.findall(r'(\d+)%', out)
        if matches:
            try:
                # Retorna a média de todos os canais (geralmente L e R)
                vols = [int(m) for m in matches]
                return int(sum(vols) / len(vols))
            except Exception:
                pass
        return 100

    def set_volume(self, pct):
        """Define o volume global de 0% até 300%."""
        pct = max(0, min(MAX_VOLUME, int(pct)))
        sink = self.get_default_sink()
        
        # Executa pactl set-sink-volume
        # Tanto PulseAudio quanto PipeWire suportam valores acima de 100% nativamente
        with self._lock:
            # Tenta no sink detectado
            subprocess.run(
                ["pactl", "set-sink-volume", sink, f"{pct}%"],
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL
            )
            # Também reforça no @DEFAULT_SINK@ caso o sink nomeado tenha mudado
            if sink != "@DEFAULT_SINK@":
                subprocess.run(
                    ["pactl", "set-sink-volume", "@DEFAULT_SINK@", f"{pct}%"],
                    stdout=subprocess.DEVNULL,
                    stderr=subprocess.DEVNULL
                )

class SuperVolumeApp:
    def __init__(self, root, audio_mgr, start_minimized=False):
        self.root = root
        self.audio_mgr = audio_mgr
        self.current_volume = 100
        self._dragging_slider = False
        self._sync_active = True
        
        self.root.title(f"{APP_NAME} - 300% Audio Booster")
        self.root.geometry("460x650")
        self.root.resizable(False, False)
        self.root.configure(bg=COLOR_BG)
        
        # Configurar ícone se existir
        self._load_app_icon()

        # Construir UI
        self._build_ui()
        
        # Inicializar volume real do sistema
        self._init_volume_state()
        
        # Thread de monitoramento para sincronizar quando o usuário aperta teclas de volume no teclado
        self._monitor_thread = threading.Thread(target=self._background_sync_loop, daemon=True)
        self._monitor_thread.start()

        if start_minimized:
            self.root.iconify()

    def _load_app_icon(self):
        icon_paths = [
            os.path.join(os.path.dirname(os.path.abspath(__file__)), "supervolume.png"),
            os.path.join(os.path.dirname(os.path.abspath(__file__)), "SuperVolume.png"),
            "/usr/share/icons/hicolor/512x512/apps/supervolume.png",
            "/usr/share/icons/hicolor/256x256/apps/supervolume.png",
        ]
        for p in icon_paths:
            if os.path.exists(p):
                try:
                    img = tk.PhotoImage(file=p)
                    self.root.iconphoto(True, img)
                    break
                except Exception:
                    pass

    def _build_ui(self):
        # Container principal com borda sutil de cartão
        main_frame = tk.Frame(self.root, bg=COLOR_BG, padx=22, pady=18)
        main_frame.pack(fill=tk.BOTH, expand=True)

        # Header: Título + Badge de Edição
        header_frame = tk.Frame(main_frame, bg=COLOR_BG)
        header_frame.pack(fill=tk.X, pady=(0, 16))

        title_label = tk.Label(
            header_frame,
            text="SUPERVOLUME",
            font=("Segoe UI", 18, "bold"),
            fg=COLOR_ACCENT,
            bg=COLOR_BG
        )
        title_label.pack(side=tk.LEFT)

        edition_badge = tk.Label(
            header_frame,
            text="LINUX 300%",
            font=("Segoe UI", 9, "bold"),
            fg="#0B0E14",
            bg=COLOR_ACCENT,
            padx=8,
            pady=2
        )
        edition_badge.pack(side=tk.RIGHT)

        # Cartão Central do Display de Volume
        card_frame = tk.Frame(
            main_frame,
            bg=COLOR_CARD,
            highlightbackground=COLOR_CARD_BORDER,
            highlightthickness=1,
            padx=20,
            pady=18
        )
        card_frame.pack(fill=tk.X, pady=(0, 16))

        # Rótulo de Status
        self.status_label = tk.Label(
            card_frame,
            text="VOLUME MASTER GLOBAL",
            font=("Segoe UI", 9, "bold"),
            fg=COLOR_TEXT_DIM,
            bg=COLOR_CARD
        )
        self.status_label.pack()

        # Display Grande de Porcentagem
        display_frame = tk.Frame(card_frame, bg=COLOR_CARD)
        display_frame.pack(pady=(6, 2))

        self.lbl_volume = tk.Label(
            display_frame,
            text="100%",
            font=("Segoe UI", 48, "bold"),
            fg=COLOR_TEXT_MAIN,
            bg=COLOR_CARD
        )
        self.lbl_volume.pack(side=tk.LEFT)

        # Badge de dB ao lado da porcentagem
        self.lbl_db = tk.Label(
            display_frame,
            text="0.0 dB",
            font=("Segoe UI", 12, "bold"),
            fg=COLOR_ACCENT,
            bg="#162536",
            padx=8,
            pady=4
        )
        self.lbl_db.pack(side=tk.LEFT, padx=(12, 0), pady=(14, 0))

        # Indicador de modo (Normal / Amplificado)
        self.lbl_mode = tk.Label(
            card_frame,
            text="● Áudio Padrão (Sem distorção)",
            font=("Segoe UI", 9),
            fg=COLOR_TEXT_MUTED,
            bg=COLOR_CARD
        )
        self.lbl_mode.pack(pady=(4, 10))

        # Medidor Gráfico (VU Meter estilizado de 18 segmentos)
        self.canvas_meter = tk.Canvas(
            card_frame,
            height=16,
            bg=COLOR_CARD,
            highlightthickness=0
        )
        self.canvas_meter.pack(fill=tk.X, pady=(0, 4))
        self._draw_meter(100)

        # Seção do Slider Customizado
        slider_frame = tk.Frame(main_frame, bg=COLOR_BG)
        slider_frame.pack(fill=tk.X, pady=(0, 16))

        slider_label_frame = tk.Frame(slider_frame, bg=COLOR_BG)
        slider_label_frame.pack(fill=tk.X, pady=(0, 4))

        tk.Label(
            slider_label_frame,
            text="0% (Silêncio)",
            font=("Segoe UI", 8),
            fg=COLOR_TEXT_DIM,
            bg=COLOR_BG
        ).pack(side=tk.LEFT)

        tk.Label(
            slider_label_frame,
            text="100% (Padrão)",
            font=("Segoe UI", 8, "bold"),
            fg=COLOR_TEXT_MUTED,
            bg=COLOR_BG
        ).pack(side=tk.LEFT, expand=True)

        tk.Label(
            slider_label_frame,
            text="300% (Super Boost)",
            font=("Segoe UI", 8, "bold"),
            fg=COLOR_ACCENT,
            bg=COLOR_BG
        ).pack(side=tk.RIGHT)

        # Canvas Slider Customizado (Sem dependências externas)
        self.slider_canvas = tk.Canvas(
            slider_frame,
            height=36,
            bg=COLOR_BG,
            highlightthickness=0,
            cursor="hand2"
        )
        self.slider_canvas.pack(fill=tk.X)
        self.slider_canvas.bind("<Configure>", lambda e: self._draw_slider())
        self.slider_canvas.bind("<Button-1>", self._on_slider_click)
        self.slider_canvas.bind("<B1-Motion>", self._on_slider_drag)
        self.slider_canvas.bind("<ButtonRelease-1>", self._on_slider_release)

        # Seção de Presets Rápidos
        preset_frame = tk.Frame(main_frame, bg=COLOR_BG)
        preset_frame.pack(fill=tk.X, pady=(0, 16))

        tk.Label(
            preset_frame,
            text="PRESETS RÁPIDOS",
            font=("Segoe UI", 8, "bold"),
            fg=COLOR_TEXT_DIM,
            bg=COLOR_BG
        ).pack(anchor="w", pady=(0, 6))

        presets_grid = tk.Frame(preset_frame, bg=COLOR_BG)
        presets_grid.pack(fill=tk.X)

        self.preset_buttons = {}
        preset_values = [50, 100, 150, 200, 300]
        for val in preset_values:
            btn = tk.Button(
                presets_grid,
                text=f"{val}%",
                font=("Segoe UI", 10, "bold"),
                fg=COLOR_TEXT_MAIN,
                bg=COLOR_PRESET_BG,
                activebackground=COLOR_ACCENT,
                activeforeground="#0B0E14",
                relief=tk.FLAT,
                bd=0,
                padx=8,
                pady=8,
                cursor="hand2",
                command=lambda v=val: self.set_volume_smooth(v)
            )
            btn.pack(side=tk.LEFT, expand=True, fill=tk.X, padx=3)
            self.preset_buttons[val] = btn

        # Seção de Configurações e Inicialização
        settings_frame = tk.Frame(
            main_frame,
            bg=COLOR_CARD,
            highlightbackground=COLOR_CARD_BORDER,
            highlightthickness=1,
            padx=14,
            pady=10
        )
        settings_frame.pack(fill=tk.X, pady=(0, 14))

        self.var_autostart = tk.BooleanVar(value=self._is_autostart_enabled())
        self.chk_autostart = tk.Checkbutton(
            settings_frame,
            text="Iniciar automaticamente com o sistema",
            font=("Segoe UI", 9),
            fg=COLOR_TEXT_MAIN,
            bg=COLOR_CARD,
            activebackground=COLOR_CARD,
            activeforeground=COLOR_ACCENT,
            selectcolor=COLOR_BG,
            variable=self.var_autostart,
            command=self._toggle_autostart,
            cursor="hand2"
        )
        self.chk_autostart.pack(anchor="w")

        # Rodapé: Autoria e Controles
        footer_frame = tk.Frame(main_frame, bg=COLOR_BG)
        footer_frame.pack(fill=tk.X, side=tk.BOTTOM)

        author_label = tk.Label(
            footer_frame,
            text=f"{APP_NAME} v{APP_VERSION} • Por {AUTHOR}\nEngenharia da Computação",
            font=("Segoe UI", 8),
            fg=COLOR_TEXT_DIM,
            bg=COLOR_BG,
            justify=tk.LEFT
        )
        author_label.pack(side=tk.LEFT)

        btn_minimize = tk.Button(
            footer_frame,
            text="Minimizar",
            font=("Segoe UI", 9, "bold"),
            fg="#0B0E14",
            bg=COLOR_ACCENT,
            activebackground=COLOR_ACCENT_HOVER,
            relief=tk.FLAT,
            padx=14,
            pady=6,
            cursor="hand2",
            command=self.root.iconify
        )
        btn_minimize.pack(side=tk.RIGHT)

    def _calc_db(self, pct):
        """Calcula decibéis relativos ao limite de 100%."""
        if pct <= 0:
            return "-∞ dB"
        if pct == 100:
            return "0.0 dB"
        # 100% = 0 dB. Para >100%, ganho de amplificação
        db = 20 * math.log10(pct / 100.0)
        sign = "+" if db > 0 else ""
        return f"{sign}{db:.1f} dB"

    def _draw_meter(self, pct):
        """Desenha barras do VU Meter."""
        self.canvas_meter.delete("all")
        width = self.canvas_meter.winfo_width()
        if width <= 1:
            width = 370
        height = 14
        num_bars = 24
        bar_width = (width - (num_bars * 3)) / num_bars
        active_bars = int((pct / MAX_VOLUME) * num_bars)

        for i in range(num_bars):
            x1 = i * (bar_width + 3)
            x2 = x1 + bar_width
            y1 = 2
            y2 = height - 2

            # Cores conforme a intensidade
            pct_bar = (i / num_bars) * MAX_VOLUME
            if pct_bar <= 100:
                color_on = "#00E5FF"
                color_off = "#132736"
            elif pct_bar <= 200:
                color_on = "#FFB300"
                color_off = "#332612"
            else:
                color_on = "#FF3366"
                color_off = "#33121E"

            color = color_on if i < active_bars else color_off
            self.canvas_meter.create_rectangle(
                x1, y1, x2, y2,
                fill=color,
                outline="",
                tags="meter"
            )

    def _draw_slider(self):
        """Desenha a trilha e o cursor do slider estilizado."""
        self.slider_canvas.delete("all")
        w = self.slider_canvas.winfo_width()
        if w <= 1:
            w = 416
        h = 36
        cy = h // 2
        margin = 14
        track_w = w - (margin * 2)

        # Trilha de fundo
        self.slider_canvas.create_line(
            margin, cy, w - margin, cy,
            width=8,
            capstyle=tk.ROUND,
            fill="#1E293B"
        )

        # Trilha ativa preenchida
        pct = max(0, min(MAX_VOLUME, self.current_volume))
        thumb_x = margin + (pct / MAX_VOLUME) * track_w

        fill_color = COLOR_ACCENT if pct <= 100 else (COLOR_BOOST_ORANGE if pct <= 200 else COLOR_BOOST_RED)
        if thumb_x > margin:
            self.slider_canvas.create_line(
                margin, cy, thumb_x, cy,
                width=8,
                capstyle=tk.ROUND,
                fill=fill_color
            )

        # Ponto de 100% (marca de referência)
        mark_100 = margin + (100 / MAX_VOLUME) * track_w
        self.slider_canvas.create_line(
            mark_100, cy - 8, mark_100, cy + 8,
            width=2,
            fill="#FFFFFF"
        )

        # Thumb (botão deslizante com brilho)
        r = 10
        self.slider_canvas.create_oval(
            thumb_x - r - 2, cy - r - 2, thumb_x + r + 2, cy + r + 2,
            fill="",
            outline=fill_color,
            width=2
        )
        self.slider_canvas.create_oval(
            thumb_x - r, cy - r, thumb_x + r, cy + r,
            fill="#FFFFFF",
            outline=fill_color,
            width=3
        )

    def _on_slider_click(self, event):
        self._dragging_slider = True
        self._update_slider_from_x(event.x)

    def _on_slider_drag(self, event):
        if self._dragging_slider:
            self._update_slider_from_x(event.x)

    def _on_slider_release(self, event):
        self._dragging_slider = False
        self._update_slider_from_x(event.x)

    def _update_slider_from_x(self, x):
        w = self.slider_canvas.winfo_width()
        margin = 14
        track_w = w - (margin * 2)
        if track_w <= 0:
            return
        clamped_x = max(margin, min(w - margin, x))
        pct = int(((clamped_x - margin) / track_w) * MAX_VOLUME)
        self.apply_volume(pct)

    def apply_volume(self, pct, sync_audio=True):
        """Aplica o volume na UI e no hardware de áudio."""
        self.current_volume = max(0, min(MAX_VOLUME, int(pct)))
        
        # Atualiza labels
        self.lbl_volume.config(text=f"{self.current_volume}%")
        db_text = self._calc_db(self.current_volume)
        self.lbl_db.config(text=db_text)

        # Atualiza estilo do badge de dB e texto de modo
        if self.current_volume <= 100:
            self.lbl_db.config(fg=COLOR_ACCENT, bg="#162536")
            self.lbl_mode.config(
                text="● Áudio Padrão (Sem distorção)",
                fg=COLOR_TEXT_MUTED
            )
        elif self.current_volume <= 200:
            self.lbl_db.config(fg=COLOR_BOOST_ORANGE, bg="#362816")
            self.lbl_mode.config(
                text=f"⚡ Super Boost Ativo (+{self.current_volume - 100}% ganho)",
                fg=COLOR_BOOST_ORANGE
            )
        else:
            self.lbl_db.config(fg=COLOR_BOOST_RED, bg="#36161E")
            self.lbl_mode.config(
                text=f"🔥 Potência Máxima 300% (+{self.current_volume - 100}% boost)",
                fg=COLOR_BOOST_RED
            )

        # Atualiza destaques dos botões de preset
        for val, btn in self.preset_buttons.items():
            if val == self.current_volume:
                btn.config(bg=COLOR_ACCENT, fg="#0B0E14")
            else:
                btn.config(bg=COLOR_PRESET_BG, fg=COLOR_TEXT_MAIN)

        # Redesenha slider e VU meter
        self._draw_slider()
        self._draw_meter(self.current_volume)

        # Envia comando de volume ao PulseAudio / PipeWire
        if sync_audio:
            threading.Thread(target=self.audio_mgr.set_volume, args=(self.current_volume,), daemon=True).start()

    def set_volume_smooth(self, target_pct):
        """Transição suave ao clicar em presets."""
        self.apply_volume(target_pct, sync_audio=True)

    def _init_volume_state(self):
        try:
            vol = self.audio_mgr.get_volume()
            if 0 <= vol <= MAX_VOLUME:
                self.apply_volume(vol, sync_audio=False)
            else:
                self.apply_volume(100, sync_audio=False)
        except Exception:
            self.apply_volume(100, sync_audio=False)

    def _background_sync_loop(self):
        """Monitora alterações externas de volume (ex: teclado multimídia)."""
        while self._sync_active:
            time.sleep(0.6)
            if not self._dragging_slider:
                try:
                    vol = self.audio_mgr.get_volume()
                    if 0 <= vol <= MAX_VOLUME and abs(vol - self.current_volume) >= 2:
                        # Agenda atualização na thread da UI
                        self.root.after(0, lambda v=vol: self.apply_volume(v, sync_audio=False))
                except Exception:
                    pass

    def _is_autostart_enabled(self):
        return os.path.exists(AUTOSTART_FILE)

    def _toggle_autostart(self):
        enable = self.var_autostart.get()
        try:
            if enable:
                os.makedirs(AUTOSTART_DIR, exist_ok=True)
                # Localiza executável atual
                exe_path = os.path.abspath(sys.argv[0])
                if not exe_path.endswith(".py"):
                    cmd = f'"{exe_path}" --minimized'
                else:
                    cmd = f'python3 "{exe_path}" --minimized'
                
                content = f"""[Desktop Entry]
Type=Application
Name={APP_NAME}
Comment=Amplificador de Volume Global 300% por Renato Penner
Exec={cmd}
Icon=supervolume
Terminal=false
Categories=AudioVideo;Audio;Mixer;
X-GNOME-Autostart-enabled=true
"""
                with open(AUTOSTART_FILE, "w", encoding="utf-8") as f:
                    f.write(content)
            else:
                if os.path.exists(AUTOSTART_FILE):
                    os.remove(AUTOSTART_FILE)
        except Exception as e:
            messagebox.showerror("Erro de Inicialização", f"Não foi possível alterar a inicialização:\n{e}")

def main():
    start_minimized = "--minimized" in sys.argv
    audio_mgr = LinuxAudioManager()
    
    root = tk.Tk()
    app = SuperVolumeApp(root, audio_mgr, start_minimized=start_minimized)
    
    # Tratamento limpo ao fechar
    def on_closing():
        app._sync_active = False
        root.destroy()

    root.protocol("WM_DELETE_WINDOW", on_closing)
    root.mainloop()

if __name__ == "__main__":
    main()

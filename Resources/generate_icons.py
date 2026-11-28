import os
import math
from PIL import Image, ImageDraw, ImageFilter

def create_supervolume_icon(size=512):
    # High-resolution rendering canvas with anti-aliasing (2x supersampling)
    canvas_size = size * 2
    img = Image.new('RGBA', (canvas_size, canvas_size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    cx = canvas_size // 2
    cy = canvas_size // 2
    radius = int(canvas_size * 0.44)

    # 1. Subtle Outer Glow
    for i in range(12, 0, -1):
        glow_rad = radius + i * 8
        alpha = int(18 * (1.0 - i / 13.0))
        glow_color = (0, 210, 255, alpha)
        draw.ellipse([cx - glow_rad, cy - glow_rad, cx + glow_rad, cy + glow_rad], fill=glow_color)

    # 2. Main Background Squircle / Rounded Circle with Radial Gradient
    # Deep midnight titanium background: #0B0E14 to #1A2234
    for r in range(radius, 0, -1):
        t = r / radius
        # Interpolate between inner (#1C2538) and outer (#0D111A)
        cr = int(13 + (28 - 13) * (1.0 - t))
        cg = int(17 + (37 - 17) * (1.0 - t))
        cb = int(26 + (56 - 26) * (1.0 - t))
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(cr, cg, cb, 255))

    # Metallic Rim with Cyan-to-Purple accent
    rim_thickness = int(canvas_size * 0.02)
    for offset in range(rim_thickness):
        r_rim = radius - offset
        # Draw rim
        for angle in range(0, 360, 2):
            rad = math.radians(angle)
            t_angle = (math.sin(rad) + 1.0) / 2.0
            # Cyan (0, 229, 255) to Violet (157, 78, 221)
            rr = int(0 * (1 - t_angle) + 157 * t_angle)
            rg = int(229 * (1 - t_angle) + 78 * t_angle)
            rb = int(255 * (1 - t_angle) + 221 * t_angle)
            x1 = cx + (r_rim - 1) * math.cos(rad)
            y1 = cy + (r_rim - 1) * math.sin(rad)
            x2 = cx + r_rim * math.cos(rad)
            y2 = cy + r_rim * math.sin(rad)
            draw.line([(x1, y1), (x2, y2)], fill=(rr, rg, rb, 220), width=3)

    # 3. Inner Decorative Ring
    inner_ring_r = int(radius * 0.88)
    draw.ellipse([cx - inner_ring_r, cy - inner_ring_r, cx + inner_ring_r, cy + inner_ring_r],
                 outline=(40, 55, 80, 180), width=4)

    # 4. Stylized Modern Speaker Icon (Left-Center)
    # Speaker coordinates
    # Back body: small rounded rectangle
    body_x0 = cx - int(canvas_size * 0.22)
    body_y0 = cy - int(canvas_size * 0.10)
    body_x1 = cx - int(canvas_size * 0.10)
    body_y1 = cy + int(canvas_size * 0.10)
    
    # Speaker cone flare: polygon expanding towards cx + 0.02
    cone_tip_x = cx - int(canvas_size * 0.10)
    cone_front_x = cx + int(canvas_size * 0.02)
    cone_top_y = cy - int(canvas_size * 0.20)
    cone_bot_y = cy + int(canvas_size * 0.20)

    # Draw Speaker Cone with Neon Cyan Gradient
    cone_poly = [
        (cone_tip_x, body_y0),
        (cone_front_x, cone_top_y),
        (cone_front_x, cone_bot_y),
        (cone_tip_x, body_y1)
    ]
    draw.polygon(cone_poly, fill=(0, 210, 255, 240))
    # Draw Speaker body
    draw.rounded_rectangle([body_x0, body_y0, body_x1, body_y1], radius=16, fill=(0, 180, 235, 255))

    # Inner speaker highlight
    highlight_poly = [
        (cone_tip_x + 8, body_y0 + 8),
        (cone_front_x - 8, cone_top_y + 16),
        (cone_front_x - 8, cy),
        (cone_tip_x + 8, cy)
    ]
    draw.polygon(highlight_poly, fill=(180, 245, 255, 120))

    # 5. Expanding Dynamic Sound Boost Waves (Right Side)
    # Wave 1 (Close - Normal): Soft Cyan
    # Wave 2 (Middle - Boost): Vibrant Cyan-Violet
    # Wave 3 (Far - Super Boost 300%): Electric Purple/Magenta with extra thickness & glow
    wave_cx = cone_front_x - int(canvas_size * 0.04)
    wave_cy = cy

    waves = [
        # (radius_pct, angle_spread, stroke_width, color, glow)
        (0.12, 42, 16, (0, 230, 255, 240)),
        (0.20, 48, 20, (64, 190, 255, 250)),
        (0.28, 54, 24, (140, 110, 255, 255)),
        (0.36, 60, 28, (230, 70, 255, 255)),  # 300% Super Boost Wave!
    ]

    for wr_pct, spread, stroke, col in waves:
        wr = int(canvas_size * wr_pct)
        bbox = [wave_cx - wr, wave_cy - wr, wave_cx + wr, wave_cy + wr]
        # Draw arc
        draw.arc(bbox, start=-spread, end=spread, fill=col, width=stroke)
        # Round caps for arcs
        for end_angle in [-spread, spread]:
            rad = math.radians(end_angle)
            px = wave_cx + wr * math.cos(rad)
            py = wave_cy + wr * math.sin(rad)
            cap_r = stroke // 2
            draw.ellipse([px - cap_r, py - cap_r, px + cap_r, py + cap_r], fill=col)

    # 6. Elegant "300%" Badge / Lightning Spark indicator
    # Draw a sleek circular mini-badge in bottom-right corner or top:
    # "300%" or energy indicator
    badge_cx = cx + int(canvas_size * 0.22)
    badge_cy = cy - int(canvas_size * 0.22)
    badge_r = int(canvas_size * 0.11)

    # Badge glow
    draw.ellipse([badge_cx - badge_r - 6, badge_cy - badge_r - 6, badge_cx + badge_r + 6, badge_cy + badge_r + 6],
                 fill=(255, 80, 180, 60))
    # Badge background
    draw.ellipse([badge_cx - badge_r, badge_cy - badge_r, badge_cx + badge_r, badge_cy + badge_r],
                 fill=(20, 22, 38, 245), outline=(255, 75, 180, 220), width=4)

    # Stylized lightning bolt in badge (Super Boost energy)
    bolt_pts = [
        (badge_cx + 4, badge_cy - int(badge_r * 0.65)),
        (badge_cx - int(badge_r * 0.45), badge_cy + 2),
        (badge_cx, badge_cy + 2),
        (badge_cx - 4, badge_cy + int(badge_r * 0.65)),
        (badge_cx + int(badge_r * 0.45), badge_cy - 2),
        (badge_cx, badge_cy - 2),
    ]
    draw.polygon(bolt_pts, fill=(255, 235, 60, 255))

    # Resize down with Lanczos anti-aliasing
    final_img = img.resize((size, size), Image.Resampling.LANCZOS)
    return final_img

def main():
    out_dir = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out_dir, exist_ok=True)

    # 1. 512x512 Master PNG
    img512 = create_supervolume_icon(512)
    png_path = os.path.join(out_dir, "SuperVolume.png")
    img512.save(png_path, "PNG")
    print(f"Saved PNG: {png_path}")

    # 2. Multi-size ICO (256, 128, 64, 48, 32, 24, 16)
    sizes = [256, 128, 64, 48, 32, 24, 16]
    icon_images = [create_supervolume_icon(s) for s in sizes]
    ico_path = os.path.join(out_dir, "SuperVolume.ico")
    icon_images[0].save(ico_path, format="ICO", sizes=[(s, s) for s in sizes], append_images=icon_images[1:])
    print(f"Saved ICO: {ico_path}")

    # 3. Clean SVG version
    svg_content = '''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="100%" height="100%">
  <defs>
    <linearGradient id="bgGrad" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#1A2234" />
      <stop offset="100%" stop-color="#0B0E17" />
    </linearGradient>
    <linearGradient id="rimGrad" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#00E5FF" />
      <stop offset="50%" stop-color="#7928CA" />
      <stop offset="100%" stop-color="#FF0080" />
    </linearGradient>
    <linearGradient id="coneGrad" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" stop-color="#00A8FF" />
      <stop offset="100%" stop-color="#00E5FF" />
    </linearGradient>
    <linearGradient id="waveGrad" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" stop-color="#00E5FF" />
      <stop offset="60%" stop-color="#9D4EDD" />
      <stop offset="100%" stop-color="#FF007F" />
    </linearGradient>
    <filter id="neonGlow" x="-20%" y="-20%" width="140%" height="140%">
      <feGaussianBlur stdDeviation="8" result="blur" />
      <feComposite in="SourceGraphic" in2="blur" operator="over" />
    </filter>
  </defs>

  <!-- Background Circle with Metallic Neon Border -->
  <circle cx="256" cy="256" r="236" fill="url(#bgGrad)" stroke="url(#rimGrad)" stroke-width="8" filter="url(#neonGlow)"/>
  <circle cx="256" cy="256" r="218" fill="none" stroke="#25324D" stroke-width="2" opacity="0.6"/>

  <!-- Speaker Body -->
  <rect x="140" y="206" width="60" height="100" rx="10" fill="#00A8FF"/>
  <!-- Speaker Cone -->
  <polygon points="200,206 270,150 270,362 200,306" fill="url(#coneGrad)"/>
  <polygon points="204,212 264,162 264,256 204,256" fill="#B4F5FF" opacity="0.35"/>

  <!-- Dynamic Sound Waves (Boost up to 300%) -->
  <!-- Wave 1 (100%) -->
  <path d="M 296 216 A 55 55 0 0 1 296 296" fill="none" stroke="#00E5FF" stroke-width="8" stroke-linecap="round"/>
  <!-- Wave 2 (180%) -->
  <path d="M 326 190 A 95 95 0 0 1 326 322" fill="none" stroke="#40BEFF" stroke-width="10" stroke-linecap="round"/>
  <!-- Wave 3 (240%) -->
  <path d="M 358 164 A 135 135 0 0 1 358 348" fill="none" stroke="#8C6EFF" stroke-width="12" stroke-linecap="round"/>
  <!-- Wave 4 (300% Super Boost) -->
  <path d="M 392 138 A 175 175 0 0 1 392 374" fill="none" stroke="url(#waveGrad)" stroke-width="14" stroke-linecap="round" filter="url(#neonGlow)"/>

  <!-- Super Boost Badge (Top Right) -->
  <circle cx="370" cy="136" r="34" fill="#141626" stroke="#FF007F" stroke-width="3" filter="url(#neonGlow)"/>
  <polygon points="372,114 354,136 368,136 366,158 386,132 372,132" fill="#FFEB3B"/>
</svg>'''
    svg_path = os.path.join(out_dir, "SuperVolume.svg")
    with open(svg_path, "w", encoding="utf-8") as f:
        f.write(svg_content)
    print(f"Saved SVG: {svg_path}")

if __name__ == "__main__":
    main()

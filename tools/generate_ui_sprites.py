import math
import os
from PIL import Image, ImageDraw

OUT_DIR = r"D:\GameDev\MergeDefence\Assets\_Project\Art\Generated\UI"


def hex_rgba(hex_str, alpha=255):
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


def supersampled(w, h, draw_fn):
    ss = 4
    big = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    draw_fn(d, w * ss, h * ss)
    return big.resize((w, h), Image.Resampling.LANCZOS)


def draw_glossy_box(d, w, h, radius, outline_col, lip_col, body_col, sheen_col):
    # Outer dark outline
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=outline_col)
    pad = int(min(w, h) * 0.055)
    # 3D bottom lip layer
    d.rounded_rectangle([pad, pad, w - 1 - pad, h - 1 - pad], radius=max(4, radius - pad), fill=lip_col)
    # Main body shifted up slightly so bottom lip shows
    lip_h = int(min(w, h) * 0.075)
    d.rounded_rectangle(
        [pad, pad, w - 1 - pad, h - 1 - pad - lip_h],
        radius=max(4, radius - pad),
        fill=body_col,
    )
    # Top glossy sheen bar
    sheen_pad_x = pad + int(min(w, h) * 0.06)
    sheen_top = pad + int(min(w, h) * 0.03)
    sheen_bot = sheen_top + int(min(w, h) * 0.14)
    d.rounded_rectangle(
        [sheen_pad_x, sheen_top, w - 1 - sheen_pad_x, sheen_bot],
        radius=max(3, (sheen_bot - sheen_top) // 2),
        fill=sheen_col,
    )


def generate_all():
    os.makedirs(OUT_DIR, exist_ok=True)

    # 1. ui_btn_glossy (128x128, border 28)
    supersampled(128, 128, lambda d, w, h: draw_glossy_box(
        d, w, h, int(w * 0.20),
        hex_rgba("#1E293B"),
        hex_rgba("#CBD5E1"),
        hex_rgba("#FFFFFF"),
        hex_rgba("#FFFFFF", 255),
    )).save(os.path.join(OUT_DIR, "ui_btn_glossy.png"))

    # 2. ui_card_glossy (128x128, border 28)
    def draw_card(d, w, h):
        draw_glossy_box(
            d, w, h, int(w * 0.18),
            hex_rgba("#1E293B"),
            hex_rgba("#D6E0EC"),
            hex_rgba("#F8FAFC"),
            hex_rgba("#FFFFFF", 230),
        )
        pad = int(w * 0.09)
        d.rounded_rectangle(
            [pad, pad, w - 1 - pad, h - 1 - int(w * 0.14)],
            radius=int(w * 0.12),
            outline=hex_rgba("#FFFFFF", 180),
            width=int(w * 0.015),
        )

    supersampled(128, 128, draw_card).save(os.path.join(OUT_DIR, "ui_card_glossy.png"))

    # 3. ui_panel_cream (128x128, border 28)
    def draw_cream(d, w, h):
        draw_glossy_box(
            d, w, h, int(w * 0.18),
            hex_rgba("#1E293B"),
            hex_rgba("#EAB308"),
            hex_rgba("#FFFBEB"),
            hex_rgba("#FFFFFF", 200),
        )
        pad = int(w * 0.085)
        d.rounded_rectangle(
            [pad, pad, w - 1 - pad, h - 1 - int(w * 0.14)],
            radius=int(w * 0.12),
            outline=hex_rgba("#FDE68A"),
            width=int(w * 0.025),
        )

    supersampled(128, 128, draw_cream).save(os.path.join(OUT_DIR, "ui_panel_cream.png"))

    # 4. ui_bar_frame (128x128, border 28)
    def draw_bar(d, w, h):
        draw_glossy_box(
            d, w, h, int(w * 0.16),
            hex_rgba("#09101E"),
            hex_rgba("#0F1A2E"),
            hex_rgba("#172744"),
            hex_rgba("#38BDF8", 65),
        )

    supersampled(128, 128, draw_bar).save(os.path.join(OUT_DIR, "ui_bar_frame.png"))

    # 5. ui_pill_badge (128x64, border 28,20,28,20)
    def draw_pill(d, w, h):
        r = h // 2
        d.rounded_rectangle([0, 0, w - 1, h - 1], radius=r, fill=hex_rgba("#1E293B"))
        pad = int(h * 0.08)
        d.rounded_rectangle([pad, pad, w - 1 - pad, h - 1 - pad], radius=r - pad, fill=hex_rgba("#CBD5E1"))
        d.rounded_rectangle([pad, pad, w - 1 - pad, h - 1 - pad - int(h * 0.08)], radius=r - pad, fill=hex_rgba("#FFFFFF"))

    supersampled(128, 64, draw_pill).save(os.path.join(OUT_DIR, "ui_pill_badge.png"))

    # 6. ui_icon_heart (128x128)
    def draw_heart(d, w, h):
        # Smooth heart parametric polygon
        pts = []
        for i in range(120):
            t = (i / 120.0) * 2.0 * math.pi
            x = 16 * (math.sin(t) ** 3)
            y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
            pts.append((w * 0.5 + x * (w * 0.0235), h * 0.48 + y * (h * 0.0235)))
        d.polygon(pts, fill=hex_rgba("#EF4444"))
        d.line(pts + [pts[0]], fill=hex_rgba("#1E293B"), width=int(w * 0.065), joint="curve")
        # Specular highlight
        d.ellipse([w * 0.25, h * 0.27, w * 0.39, h * 0.38], fill=hex_rgba("#FCA5A5"))

    supersampled(128, 128, draw_heart).save(os.path.join(OUT_DIR, "ui_icon_heart.png"))

    # 7. ui_icon_coin (128x128)
    def draw_coin(d, w, h):
        m = int(w * 0.08)
        d.ellipse([m, m, w - m, h - m], fill=hex_rgba("#F59E0B"), outline=hex_rgba("#1E293B"), width=int(w * 0.065))
        m2 = int(w * 0.18)
        d.ellipse([m2, m2, w - m2, h - m2], fill=hex_rgba("#FDE047"), outline=hex_rgba("#D97706"), width=int(w * 0.03))
        # Center star
        cx, cy = w * 0.5, h * 0.51
        pts = []
        for i in range(10):
            ang = -math.pi / 2 + i * math.pi / 5
            rad = w * 0.20 if i % 2 == 0 else w * 0.09
            pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
        d.polygon(pts, fill=hex_rgba("#FFFBEB"))

    supersampled(128, 128, draw_coin).save(os.path.join(OUT_DIR, "ui_icon_coin.png"))

    # 8. ui_icon_shuffle (128x128)
    def draw_shuffle(d, w, h):
        lw = int(w * 0.095)
        col = hex_rgba("#FFFFFF")
        ol = hex_rgba("#1E293B")
        # Draw outline then white on top for two crossing S-arrows
        paths = [
            [(w * 0.16, h * 0.30), (w * 0.40, h * 0.30), (w * 0.60, h * 0.70), (w * 0.80, h * 0.70)],
            [(w * 0.16, h * 0.70), (w * 0.40, h * 0.70), (w * 0.60, h * 0.30), (w * 0.80, h * 0.30)],
        ]
        heads = [
            [(w * 0.72, h * 0.56), (w * 0.90, h * 0.70), (w * 0.72, h * 0.84)],
            [(w * 0.72, h * 0.16), (w * 0.90, h * 0.30), (w * 0.72, h * 0.44)],
        ]
        for p in paths:
            d.line(p, fill=ol, width=lw + int(w * 0.055), joint="curve")
        for hd in heads:
            d.polygon(hd, fill=ol, outline=ol)
            d.line(hd + [hd[0]], fill=ol, width=int(w * 0.05), joint="curve")
        for p in paths:
            d.line(p, fill=col, width=lw, joint="curve")
        for hd in heads:
            d.polygon(hd, fill=col)

    supersampled(128, 128, draw_shuffle).save(os.path.join(OUT_DIR, "ui_icon_shuffle.png"))

    # 9. ui_icon_sound_on / ui_icon_sound_off (128x128)
    def draw_sound(on):
        def _fn(d, w, h):
            ol = hex_rgba("#1E293B")
            col = hex_rgba("#FFFFFF")
            body = [(w * 0.14, h * 0.38), (w * 0.32, h * 0.38), (w * 0.54, h * 0.20),
                    (w * 0.54, h * 0.80), (w * 0.32, h * 0.62), (w * 0.14, h * 0.62)]
            d.polygon(body, fill=col)
            d.line(body + [body[0]], fill=ol, width=int(w * 0.055), joint="curve")
            if on:
                d.arc([w * 0.48, h * 0.32, w * 0.72, h * 0.68], start=-55, end=55, fill=col, width=int(w * 0.07))
                d.arc([w * 0.56, h * 0.20, w * 0.88, h * 0.80], start=-55, end=55, fill=col, width=int(w * 0.07))
            else:
                d.line([(w * 0.64, h * 0.34), (w * 0.86, h * 0.66)], fill=hex_rgba("#FCA5A5"), width=int(w * 0.09))
                d.line([(w * 0.86, h * 0.34), (w * 0.64, h * 0.66)], fill=hex_rgba("#FCA5A5"), width=int(w * 0.09))
        return _fn

    supersampled(128, 128, draw_sound(True)).save(os.path.join(OUT_DIR, "ui_icon_sound_on.png"))
    supersampled(128, 128, draw_sound(False)).save(os.path.join(OUT_DIR, "ui_icon_sound_off.png"))

    # 10. ui_icon_info (128x128)
    def draw_info(d, w, h):
        m = int(w * 0.07)
        d.ellipse([m, m, w - m, h - m], fill=hex_rgba("#38BDF8"), outline=hex_rgba("#1E293B"), width=int(w * 0.065))
        # Draw bold '?' icon manually
        d.arc([w * 0.34, h * 0.22, w * 0.66, h * 0.52], start=180, end=50, fill=hex_rgba("#FFFFFF"), width=int(w * 0.10))
        d.line([(w * 0.60, h * 0.44), (w * 0.50, h * 0.55), (w * 0.50, h * 0.63)], fill=hex_rgba("#FFFFFF"), width=int(w * 0.10), joint="curve")
        r = int(w * 0.06)
        d.ellipse([w * 0.50 - r, h * 0.76 - r, w * 0.50 + r, h * 0.76 + r], fill=hex_rgba("#FFFFFF"))

    supersampled(128, 128, draw_info).save(os.path.join(OUT_DIR, "ui_icon_info.png"))
    print("Generated 11 UI sprites in", OUT_DIR)


if __name__ == "__main__":
    generate_all()

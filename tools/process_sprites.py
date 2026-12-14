import math
import os
from collections import deque
from PIL import Image, ImageDraw

BRAIN_DIR = r"C:\Users\wackyky\.gemini\antigravity\brain\2c9914d2-00af-4df8-8817-50ac44329745"
OUT_DIR = r"D:\GameDev\MergeDefence\Assets\_Project\Art\Generated"

NANO_BANANA_ASSETS = [
    ("tower_dart_1797225279923.jpg", "tower_dart.png", 256, 0.08),
    ("tower_bomb_1797225280072.jpg", "tower_bomb.png", 256, 0.08),
    ("tower_ice_v2_1797225294517.jpg", "tower_ice.png", 256, 0.08),
    ("tower_lightning_1797225280225.jpg", "tower_lightning.png", 256, 0.08),
    ("tower_joker_1797225279880.jpg", "tower_joker.png", 256, 0.08),
    ("balloon_basic_1797225279160.jpg", "balloon_basic.png", 256, 0.10),
    ("balloon_ceramic_1797225281347.jpg", "balloon_ceramic.png", 256, 0.10),
    ("balloon_lead_1797230435031.jpg", "balloon_lead.png", 256, 0.10),
    ("balloon_regrow_1797230434252.jpg", "balloon_regrow.png", 256, 0.10),
    ("balloon_shielded_1797230434004.jpg", "balloon_shielded.png", 256, 0.08),
    ("balloon_turbo_1797230433888.jpg", "balloon_turbo.png", 256, 0.08),
    ("boss_moab_1797225284655.jpg", "boss_moab.png", 512, 0.08),
    ("boss_bfb_1797230437534.jpg", "boss_bfb.png", 512, 0.08),
    ("boss_zomg_v2_1797230459224.jpg", "boss_zomg.png", 512, 0.08),
]


def color_dist(c1, c2):
    dr = c1[0] - c2[0]
    dg = c1[1] - c2[1]
    db = c1[2] - c2[2]
    return math.sqrt(dr * dr + dg * dg + db * db)


def extract_foreground_rgba(src_path, target_size, pad_ratio):
    img = Image.open(src_path).convert("RGBA")
    w, h = img.size
    px = img.load()

    # Sample corners to determine background color
    corners = [px[0, 0][:3], px[w - 1, 0][:3], px[0, h - 1][:3], px[w - 1, h - 1][:3]]
    bg = (
        sum(c[0] for c in corners) // 4,
        sum(c[1] for c in corners) // 4,
        sum(c[2] for c in corners) // 4,
    )

    visited = bytearray(w * h)
    is_bg = bytearray(w * h)
    q = deque()

    def try_seed(x, y):
        idx = y * w + x
        if visited[idx]:
            return
        if color_dist(px[x, y][:3], bg) <= 42.0:
            visited[idx] = 1
            is_bg[idx] = 1
            q.append((x, y))

    for x in range(w):
        try_seed(x, 0)
        try_seed(x, h - 1)
    for y in range(h):
        try_seed(0, y)
        try_seed(w - 1, y)

    while q:
        cx, cy = q.popleft()
        for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
            if 0 <= nx < w and 0 <= ny < h:
                idx = ny * w + nx
                if not visited[idx]:
                    visited[idx] = 1
                    if color_dist(px[nx, ny][:3], bg) <= 42.0:
                        is_bg[idx] = 1
                        q.append((nx, ny))

    # Apply transparency + 1px anti-aliased edge feathering (only adjacent to background)
    for y in range(h):
        for x in range(w):
            idx = y * w + x
            if is_bg[idx]:
                px[x, y] = (0, 0, 0, 0)
            else:
                adj_bg = False
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h and is_bg[ny * w + nx]:
                        adj_bg = True
                        break
                if adj_bg:
                    r, g, b, _ = px[x, y]
                    d = color_dist((r, g, b), bg)
                    if d < 78.0:
                        alpha = int(max(0, min(255, ((d - 36.0) / 42.0) * 255)))
                        px[x, y] = (r, g, b, alpha)

    bbox = img.getbbox()
    if bbox is None:
        return Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))

    cropped = img.crop(bbox)
    cw, ch = cropped.size
    usable = int(target_size * (1.0 - 2.0 * pad_ratio))
    scale = min(usable / cw, usable / ch)
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (target_size, target_size), (0, 0, 0, 0))
    ox = (target_size - nw) // 2
    oy = (target_size - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def hex_rgba(hex_str, alpha=255):
    h = hex_str.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


def supersampled(size, draw_fn):
    ss = 4
    big = Image.new("RGBA", (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    draw_fn(d, size * ss)
    return big.resize((size, size), Image.Resampling.LANCZOS)


def make_supporting_sprites():
    # 1. pip_dot (128x128)
    def draw_pip_dot(d, s):
        m = int(s * 0.12)
        d.ellipse([m, m, s - m, s - m], fill=hex_rgba("#FFFFFF"), outline=hex_rgba("#1E293B"), width=int(s * 0.10))

    supersampled(128, draw_pip_dot).save(os.path.join(OUT_DIR, "pip_dot.png"))

    # 2. pip_star (128x128) for Pip 7
    def draw_pip_star(d, s):
        cx, cy = s * 0.5, s * 0.52
        r_out = s * 0.42
        r_in = s * 0.20
        pts = []
        for i in range(10):
            ang = -math.pi / 2 + i * math.pi / 5
            r = r_out if i % 2 == 0 else r_in
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        d.polygon(pts, fill=hex_rgba("#FDE047"), outline=hex_rgba("#1E293B"))
        # Thick outline pass
        d.line(pts + [pts[0]], fill=hex_rgba("#1E293B"), width=int(s * 0.06), joint="curve")

    supersampled(128, draw_pip_star).save(os.path.join(OUT_DIR, "pip_star.png"))

    # 3. tile_grass & tile_grass_alt (256x256)
    def draw_grass(base_hex, accent_hex):
        def _fn(d, s):
            d.rectangle([0, 0, s, s], fill=hex_rgba(base_hex))
            # Subtle flat tufts
            tufts = [(0.22, 0.28), (0.72, 0.65), (0.35, 0.78)]
            for tx, ty in tufts:
                x0, y0 = s * tx, s * ty
                d.ellipse([x0 - s * 0.05, y0 - s * 0.025, x0 + s * 0.05, y0 + s * 0.025], fill=hex_rgba(accent_hex, 130))
        return _fn

    supersampled(256, draw_grass("#68C151", "#57B043")).save(os.path.join(OUT_DIR, "tile_grass.png"))
    supersampled(256, draw_grass("#5EB747", "#4FA33B")).save(os.path.join(OUT_DIR, "tile_grass_alt.png"))

    # 4. tile_path (256x256)
    def draw_path(d, s):
        d.rectangle([0, 0, s, s], fill=hex_rgba("#E8C88A"))
        d.rectangle([0, 0, s - 1, s - 1], outline=hex_rgba("#C49A58", 90), width=int(s * 0.03))
        pebbles = [(0.24, 0.30, 0.045), (0.70, 0.25, 0.035), (0.58, 0.72, 0.05), (0.28, 0.74, 0.03)]
        for px0, py0, pr in pebbles:
            d.ellipse(
                [s * (px0 - pr), s * (py0 - pr * 0.7), s * (px0 + pr), s * (py0 + pr * 0.7)],
                fill=hex_rgba("#D7B26E", 160),
            )

    supersampled(256, draw_path).save(os.path.join(OUT_DIR, "tile_path.png"))

    # 5. tile_slot & tile_slot_prime (256x256)
    def draw_slot(is_prime):
        def _fn(d, s):
            m = int(s * 0.07)
            r = int(s * 0.16)
            fill = hex_rgba("#3D8A32") if is_prime else hex_rgba("#4C9A3C")
            border = hex_rgba("#FDE047", 210) if is_prime else hex_rgba("#FFFFFF", 115)
            d.rounded_rectangle([m, m, s - m, s - m], radius=r, fill=fill, outline=border, width=int(s * 0.045))
            inner = int(s * 0.16)
            d.rounded_rectangle(
                [inner, inner, s - inner, s - inner],
                radius=int(s * 0.11),
                outline=hex_rgba("#FFFFFF", 45),
                width=int(s * 0.02),
            )
            if is_prime:
                # Subtle golden star watermark in center of prime slot
                cx, cy = s * 0.5, s * 0.5
                r_out, r_in = s * 0.14, s * 0.065
                pts = []
                for i in range(10):
                    ang = -math.pi / 2 + i * math.pi / 5
                    rad = r_out if i % 2 == 0 else r_in
                    pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
                d.polygon(pts, fill=hex_rgba("#FDE047", 95))
        return _fn

    supersampled(256, draw_slot(False)).save(os.path.join(OUT_DIR, "tile_slot.png"))
    supersampled(256, draw_slot(True)).save(os.path.join(OUT_DIR, "tile_slot_prime.png"))

    # 6. slot_highlight (256x256) white ring for tinting
    def draw_highlight(d, s):
        m = int(s * 0.04)
        d.rounded_rectangle(
            [m, m, s - m, s - m],
            radius=int(s * 0.18),
            fill=hex_rgba("#FFFFFF", 45),
            outline=hex_rgba("#FFFFFF", 245),
            width=int(s * 0.06),
        )

    supersampled(256, draw_highlight).save(os.path.join(OUT_DIR, "slot_highlight.png"))

    # 7. range_circle (512x512) white circle for tinting
    def draw_range(d, s):
        m = int(s * 0.03)
        d.ellipse([m, m, s - m, s - m], fill=hex_rgba("#FFFFFF", 38), outline=hex_rgba("#FFFFFF", 190), width=int(s * 0.02))

    supersampled(512, draw_range).save(os.path.join(OUT_DIR, "range_circle.png"))

    # 8. Projectiles (128x128)
    def draw_proj_dart(d, s):
        pts = [(s * 0.88, s * 0.50), (s * 0.22, s * 0.72), (s * 0.34, s * 0.50), (s * 0.22, s * 0.28)]
        d.polygon(pts, fill=hex_rgba("#93C5FD"))
        d.line(pts + [pts[0]], fill=hex_rgba("#1E293B"), width=int(s * 0.07), joint="curve")

    def draw_proj_bomb(d, s):
        m = int(s * 0.18)
        d.ellipse([m, m, s - m, s - m], fill=hex_rgba("#1E293B"), outline=hex_rgba("#EF4444"), width=int(s * 0.09))
        d.ellipse([s * 0.34, s * 0.32, s * 0.48, s * 0.46], fill=hex_rgba("#F87171"))

    def draw_proj_ice(d, s):
        pts = [(s * 0.5, s * 0.12), (s * 0.82, s * 0.5), (s * 0.5, s * 0.88), (s * 0.18, s * 0.5)]
        d.polygon(pts, fill=hex_rgba("#67E8F9"))
        d.line(pts + [pts[0]], fill=hex_rgba("#0E7490"), width=int(s * 0.07), joint="curve")

    def draw_proj_lightning(d, s):
        m = int(s * 0.18)
        d.ellipse([m, m, s - m, s - m], fill=hex_rgba("#FEF08A"), outline=hex_rgba("#F59E0B"), width=int(s * 0.09))

    def draw_proj_joker(d, s):
        cx, cy = s * 0.5, s * 0.5
        pts = []
        for i in range(8):
            ang = i * math.pi / 4
            r = s * 0.36 if i % 2 == 0 else s * 0.16
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        d.polygon(pts, fill=hex_rgba("#D8B4FE"))
        d.line(pts + [pts[0]], fill=hex_rgba("#7E22CE"), width=int(s * 0.06), joint="curve")

    supersampled(128, draw_proj_dart).save(os.path.join(OUT_DIR, "proj_dart.png"))
    supersampled(128, draw_proj_bomb).save(os.path.join(OUT_DIR, "proj_bomb.png"))
    supersampled(128, draw_proj_ice).save(os.path.join(OUT_DIR, "proj_ice.png"))
    supersampled(128, draw_proj_lightning).save(os.path.join(OUT_DIR, "proj_lightning.png"))
    supersampled(128, draw_proj_joker).save(os.path.join(OUT_DIR, "proj_joker.png"))

    # 9. decor_bush (256x256)
    def draw_bush(d, s):
        circles = [
            (0.32, 0.58, 0.22, "#3E8E35"),
            (0.68, 0.58, 0.22, "#3E8E35"),
            (0.50, 0.44, 0.26, "#4AA83F"),
        ]
        for cx, cy, r, _ in circles:
            d.ellipse(
                [s * (cx - r) - s * 0.03, s * (cy - r) - s * 0.03, s * (cx + r) + s * 0.03, s * (cy + r) + s * 0.03],
                fill=hex_rgba("#1E293B"),
            )
        for cx, cy, r, col in circles:
            d.ellipse([s * (cx - r), s * (cy - r), s * (cx + r), s * (cy + r)], fill=hex_rgba(col))
        # Cute flowers
        for fx, fy in ((0.36, 0.54), (0.62, 0.46)):
            d.ellipse([s * (fx - 0.04), s * (fy - 0.04), s * (fx + 0.04), s * (fy + 0.04)], fill=hex_rgba("#FDE047"))

    supersampled(256, draw_bush).save(os.path.join(OUT_DIR, "decor_bush.png"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for src_name, dst_name, target_size, pad in NANO_BANANA_ASSETS:
        src_path = os.path.join(BRAIN_DIR, src_name)
        dst_path = os.path.join(OUT_DIR, dst_name)
        if not os.path.exists(src_path):
            raise FileNotFoundError(f"Missing Nano Banana source: {src_path}")
        out_img = extract_foreground_rgba(src_path, target_size, pad)
        out_img.save(dst_path, format="PNG")
        print(f"Processed {dst_name} ({out_img.size})")

    make_supporting_sprites()
    print("Generated all supporting vector sprites.")


if __name__ == "__main__":
    main()

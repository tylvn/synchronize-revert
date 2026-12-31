"""Generate Workshop preview and in-game mod_image from the supplied Synchronize card art."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
CARD = Path(r"C:/Users/xlium/.workbuddy-ai/clipboard-images/clipboard-2026-12-31T08-01-15-318Z-65bf4a42.webp")
WORKSHOP_IMG = ROOT / "workshop" / "workshop_preview.png"
MOD_IMAGE = ROOT / "release" / "mod_image.png"

FONT_ZH = r"C:/Windows/Fonts/msyhbd.ttc"
FONT_EN = r"C:/Windows/Fonts/arialbd.ttf"
FONT_EN_REG = r"C:/Windows/Fonts/arial.ttf"


def font(path, size):
    return ImageFont.truetype(path, size)


def gradient_bg(size, top=(18, 14, 44), bottom=(44, 20, 82)):
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        r = int(top[0] + (bottom[0] - top[0]) * t)
        g = int(top[1] + (bottom[1] - top[1]) * t)
        b = int(top[2] + (bottom[2] - top[2]) * t)
        for x in range(w):
            px[x, y] = (r, g, b)
    return img


def glow_overlay(base, center, radius, color, strength=90):
    """Soft radial glow blended onto base (RGB)."""
    w, h = base.size
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cx, cy = center
    d.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), fill=(*color, strength))
    layer = layer.filter(ImageFilter.GaussianBlur(radius * 0.65))
    return Image.alpha_composite(base.convert("RGBA"), layer).convert("RGB")


def draw_orb(draw, cx, cy, r, color, rim):
    draw.ellipse((cx - r - 4, cy - r - 4, cx + r + 4, cy + r + 4), outline=rim, width=2)
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=color)
    draw.ellipse((cx - r // 2, cy - r // 2, cx - r // 6, cy - r // 6), fill=(255, 255, 255, 190))


def rounded_box(draw, box, fill, outline, radius=14, width=2):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def make_workshop_preview():
    w, h = 1280, 720
    img = gradient_bg((w, h), (15, 12, 38), (52, 22, 88))
    img = glow_overlay(img, (310, 360), 310, (118, 56, 220), 110)
    img = glow_overlay(img, (960, 210), 300, (32, 178, 196), 55)
    img = img.convert("RGBA")
    d = ImageDraw.Draw(img)

    # Outer frame in Defect teal
    d.rounded_rectangle((18, 18, w - 18, h - 18), radius=22, outline=(72, 214, 224, 210), width=4)
    d.rounded_rectangle((30, 30, w - 30, h - 30), radius=16, outline=(255, 208, 96, 110), width=2)

    # Decorative orbs
    for cx, cy, r, col in [
        (56, 650, 11, (58, 176, 232)), (470, 56, 8, (120, 226, 120)),
        (1210, 620, 11, (242, 196, 80)), (1135, 650, 8, (92, 196, 230)),
        (1160, 92, 10, (148, 110, 240)),
    ]:
        draw_orb(d, cx, cy, r, col, (255, 255, 255, 120))

    # Card hero with glow and drop shadow
    card = Image.open(CARD).convert("RGBA")
    card_h = 560
    card_w = int(card.width * card_h / card.height)
    card = card.resize((card_w, card_h), Image.Resampling.LANCZOS)
    cx, cy = 92, (h - card_h) // 2
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle((cx + 10, cy + 14, cx + card_w + 10, cy + card_h + 14), radius=18, fill=(0, 0, 0, 150))
    shadow = shadow.filter(ImageFilter.GaussianBlur(16))
    img = Image.alpha_composite(img, shadow)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((cx - 8, cy - 8, cx + card_w + 8, cy + card_h + 8), radius=20,
                        outline=(96, 228, 232, 220), width=4)
    img.alpha_composite(card, (cx, cy))
    d = ImageDraw.Draw(img)

    # Right-hand text column
    tx = cx + card_w + 56
    right = w - 62
    f_title = font(FONT_EN, 62)
    f_sub = font(FONT_ZH, 30)
    f_label = font(FONT_EN, 25)
    f_desc = font(FONT_EN_REG, 20)
    f_zh = font(FONT_ZH, 19)
    f_badge = font(FONT_EN, 18)

    d.text((tx, 86), "SYNCHRONIZE", font=f_title, fill=(255, 224, 138, 255))
    d.text((tx, 160), "REVERT", font=f_title, fill=(112, 232, 236, 255))
    d.text((tx, 240), "故障机器人「同步」回调 · 版本可选", font=f_sub, fill=(232, 238, 255, 255))
    d.line((tx, 290, right, 290), fill=(112, 232, 236, 150), width=2)

    rows = [
        ("V0.110 BETA", "2 (3+) Focus / unique Orb  ·  No Exhaust", "v0.110：每球 2(3) 集中，不消耗"),
        ("V0.104 ERA", "2 Focus / unique Orb  ·  Exhaust; + removes Exhaust", "v0.104：2 集中并消耗，升级移除消耗"),
        ("VANILLA", "1 (2+) Focus / unique Orb  ·  No Exhaust", "原版：每球 1(2) 集中，不消耗"),
    ]
    y = 308
    for tag, en, zh in rows:
        rounded_box(d, (tx, y, right, y + 102), (16, 12, 40, 185), (110, 220, 228, 150), radius=14)
        rounded_box(d, (tx + 14, y + 10, tx + 168, y + 40), (44, 120, 152, 230), (130, 236, 240, 220), radius=8)
        d.text((tx + 26, y + 12), tag, font=f_badge, fill=(255, 255, 255, 255))
        d.text((tx + 14, y + 48), en, font=f_desc, fill=(238, 240, 252, 255))
        d.text((tx + 14, y + 74), zh, font=f_zh, fill=(184, 214, 228, 255))
        y += 112

    rounded_box(d, (tx, 650, right, 692), (38, 96, 118, 220), (112, 232, 236, 220), radius=10)
    d.text((tx + 18, 658), "Choose the version in Mod Settings", font=f_label, fill=(255, 255, 255, 255))

    WORKSHOP_IMG.parent.mkdir(parents=True, exist_ok=True)
    img.convert("RGB").save(WORKSHOP_IMG, optimize=True)
    print("Wrote", WORKSHOP_IMG, img.size)


def make_mod_image():
    size = 874
    img = gradient_bg((size, size), (15, 12, 38), (52, 22, 88))
    img = glow_overlay(img, (size // 2, 320), 330, (118, 56, 220), 110)
    img = glow_overlay(img, (size // 2, 700), 260, (32, 178, 196), 50)
    img = img.convert("RGBA")
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((14, 14, size - 14, size - 14), radius=24, outline=(72, 214, 224, 220), width=4)

    card = Image.open(CARD).convert("RGBA")
    card_h = 475
    card_w = int(card.width * card_h / card.height)
    card = card.resize((card_w, card_h), Image.Resampling.LANCZOS)
    cx = (size - card_w) // 2
    cy = 40
    d.rounded_rectangle((cx - 8, cy - 8, cx + card_w + 8, cy + card_h + 8), radius=18,
                        outline=(96, 228, 232, 220), width=4)
    img.alpha_composite(card, (cx, cy))
    d = ImageDraw.Draw(img)

    f_title = font(FONT_EN, 52)
    f_sub = font(FONT_ZH, 26)
    f_small = font(FONT_EN_REG, 21)
    d.text((size // 2, 548), "SYNCHRONIZE REVERT", font=f_title, fill=(255, 224, 138, 255), anchor="mm")
    d.text((size // 2, 606), "同步回调 · 模组设置自由切换版本", font=f_sub, fill=(112, 232, 236, 255), anchor="mm")
    d.line((90, 644, size - 90, 644), fill=(112, 232, 236, 150), width=2)
    d.text((size // 2, 680), "v0.110  2(3) Focus / Orb", font=f_small, fill=(238, 240, 252, 255), anchor="mm")
    d.text((size // 2, 718), "v0.104  2 Focus + Exhaust", font=f_small, fill=(238, 240, 252, 255), anchor="mm")
    d.text((size // 2, 756), "Vanilla 1(2) Focus / Orb", font=f_small, fill=(238, 240, 252, 255), anchor="mm")
    d.text((size // 2, 812), "IN-PLACE PATCH · NO NEW CARD IDs", font=font(FONT_EN, 17), fill=(184, 214, 228, 255), anchor="mm")

    MOD_IMAGE.parent.mkdir(parents=True, exist_ok=True)
    img.convert("RGB").save(MOD_IMAGE, optimize=True)
    print("Wrote", MOD_IMAGE, img.size)


if __name__ == "__main__":
    make_workshop_preview()
    make_mod_image()

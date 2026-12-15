#!/usr/bin/env python3
"""
Generates the sprites for the Fountain of Ambrosia, the Celestial Waystone, the Warden and the Sanctified buff.
Run from the mod folder:   python3 tools/make_city_sprites.py
Any PNG can be replaced by hand: keep the same name and size.
(Tile sheets are 18 px per tile: 16 px of picture + 2 px of padding, like the vanilla ones.)
"""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def path(*p):
    full = os.path.join(ROOT, "Content", *p)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    return full


CLEAR = (0, 0, 0, 0)
OUT = (70, 46, 14, 255)
BROWN = (130, 88, 28, 255)
GOLD = (222, 174, 62, 255)
BRIGHT = (255, 214, 96, 255)
PALE = (255, 240, 170, 255)
CREAM = (246, 238, 218, 255)
SHADE = (196, 184, 160, 255)
DEEP = (150, 138, 118, 255)
WATER = (255, 196, 70, 255)
WATER2 = (255, 228, 130, 255)
WATER3 = (255, 250, 200, 255)
BLUE = (120, 200, 255, 255)
BLUE2 = (200, 235, 255, 255)
BLUE3 = (70, 130, 220, 255)


def sheet(art, tiles_w, tiles_h):
    """Spreads a (w*16 x h*16) picture over an (w*18 x h*18) tile sheet with 2px padding."""
    out = Image.new("RGBA", (tiles_w * 18, tiles_h * 18), CLEAR)
    for i in range(tiles_w):
        for j in range(tiles_h):
            cell = art.crop((i * 16, j * 16, i * 16 + 16, j * 16 + 16))
            out.paste(cell, (i * 18, j * 18))
    return out


def rect(d, x0, y0, x1, y1, fill, outline=OUT):
    d.rectangle([x0, y0, x1, y1], fill=fill, outline=outline)


# ------------------------------------------------------------------ Fountain of Ambrosia (5 x 4 tiles)
def fountain():
    W, H = 80, 64
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    cx = W // 2

    # plinth + lower basin
    rect(d, 4, 56, 75, 63, CREAM)
    d.line([5, 58, 74, 58], fill=SHADE)
    d.line([5, 61, 74, 61], fill=DEEP)
    rect(d, 8, 46, 71, 56, GOLD)
    d.line([9, 48, 70, 48], fill=BRIGHT)
    d.line([9, 54, 70, 54], fill=BROWN)
    # lower pool of golden water
    rect(d, 11, 41, 68, 47, WATER)
    d.line([13, 43, 66, 43], fill=WATER2)
    for x in range(15, 66, 9):
        d.point((x, 45), fill=WATER3)
        d.point((x + 1, 44), fill=WATER3)
    # rim
    d.line([8, 46, 71, 46], fill=BRIGHT)
    d.rectangle([6, 40, 73, 41], fill=BRIGHT, outline=OUT)
    d.rectangle([6, 40, 9, 46], fill=BRIGHT, outline=OUT)
    d.rectangle([70, 40, 73, 46], fill=BRIGHT, outline=OUT)

    # central column
    rect(d, cx - 5, 26, cx + 4, 41, CREAM)
    d.line([cx - 3, 27, cx - 3, 40], fill=SHADE)
    d.line([cx + 2, 27, cx + 2, 40], fill=DEEP)
    rect(d, cx - 7, 38, cx + 6, 41, GOLD)

    # upper bowl
    rect(d, cx - 15, 22, cx + 14, 28, GOLD)
    d.line([cx - 14, 23, cx + 13, 23], fill=BRIGHT)
    rect(d, cx - 13, 18, cx + 12, 22, WATER)
    d.line([cx - 11, 19, cx + 10, 19], fill=WATER2)
    d.rectangle([cx - 15, 17, cx + 14, 18], fill=BRIGHT, outline=OUT)

    # top finial and the jet that rises from it
    rect(d, cx - 2, 8, cx + 1, 17, GOLD)
    d.polygon([(cx - 3, 8), (cx + 2, 8), (cx, 2), (cx - 1, 2)], fill=BRIGHT, outline=OUT)
    for dx, h in ((-1, 14), (0, 15), (1, 13)):
        d.line([cx + dx, 16, cx + dx, 16 - h + 11], fill=WATER3)
    # arcs of falling ambrosia
    for sx in (-1, 1):
        d.arc([cx + sx * 2 - (18 if sx < 0 else 0), 4, cx + sx * 2 + (18 if sx > 0 else 0), 24], 180 if sx > 0 else 270, 270 if sx > 0 else 360, fill=WATER2)
    # sparkles
    for (x, y) in ((cx - 12, 14), (cx + 11, 12), (cx - 22, 34), (cx + 23, 32), (cx, 0)):
        d.point((x, y), fill=PALE)
        d.point((x - 1, y), fill=BRIGHT)
        d.point((x + 1, y), fill=BRIGHT)
        d.point((x, y - 1), fill=BRIGHT)
        d.point((x, y + 1), fill=BRIGHT)
    return sheet(img, 5, 4)


# ------------------------------------------------------------------ Celestial Waystone (3 x 4 tiles)
def waystone():
    W, H = 48, 64
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    cx = W // 2

    # stepped base
    rect(d, 3, 56, 44, 63, CREAM)
    d.line([4, 58, 43, 58], fill=SHADE)
    rect(d, 8, 50, 39, 56, GOLD)
    d.line([9, 52, 38, 52], fill=BRIGHT)
    # pillar
    rect(d, cx - 7, 24, cx + 6, 50, CREAM)
    d.line([cx - 5, 25, cx - 5, 49], fill=SHADE)
    d.line([cx + 4, 25, cx + 4, 49], fill=DEEP)
    # gold bands
    for y in (28, 44):
        rect(d, cx - 8, y, cx + 7, y + 2, GOLD)
        d.line([cx - 7, y + 1, cx + 6, y + 1], fill=BRIGHT)
    # glowing rune
    d.line([cx - 1, 34, cx - 1, 40], fill=BLUE)
    d.line([cx - 3, 36, cx + 1, 36], fill=BLUE)
    d.line([cx - 3, 40, cx + 1, 40], fill=BLUE)
    d.point((cx - 1, 33), fill=BLUE2)
    # cradle and the floating crystal above it
    rect(d, cx - 9, 20, cx + 8, 24, GOLD)
    d.polygon([(cx - 6, 20), (cx - 8, 14), (cx - 6, 14)], fill=GOLD, outline=OUT)
    d.polygon([(cx + 5, 20), (cx + 7, 14), (cx + 5, 14)], fill=GOLD, outline=OUT)
    d.polygon([(cx, 1), (cx + 7, 10), (cx, 19), (cx - 7, 10)], fill=BLUE, outline=BLUE3)
    d.polygon([(cx, 3), (cx + 4, 10), (cx, 10)], fill=BLUE2)
    d.line([cx, 3, cx, 17], fill=BLUE2)
    for (x, y) in ((cx - 13, 8), (cx + 13, 12), (cx - 10, 26), (cx + 11, 4)):
        d.point((x, y), fill=BLUE2)
        d.point((x - 1, y), fill=BLUE)
        d.point((x + 1, y), fill=BLUE)
        d.point((x, y - 1), fill=BLUE)
        d.point((x, y + 1), fill=BLUE)
    return sheet(img, 3, 4)


# ------------------------------------------------------------------ the Warden (one frame, faces left)
def warden():
    W, H = 40, 56
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    cx = 20

    # wings, behind the body
    for sx in (-1, 1):
        pts = [(cx + sx * 4, 20), (cx + sx * 18, 6), (cx + sx * 19, 18), (cx + sx * 16, 32), (cx + sx * 6, 38)]
        d.polygon(pts, fill=CREAM, outline=DEEP)
        for k in range(3):
            d.line([cx + sx * 6, 22 + k * 5, cx + sx * (16 - k), 14 + k * 6], fill=SHADE)

    # robe
    d.polygon([(cx - 6, 20), (cx + 6, 20), (cx + 10, 54), (cx - 10, 54)], fill=CREAM, outline=DEEP)
    d.polygon([(cx - 2, 22), (cx + 2, 22), (cx + 3, 54), (cx - 3, 54)], fill=GOLD, outline=BROWN)
    d.rectangle([cx - 7, 36, cx + 7, 38], fill=GOLD, outline=BROWN)          # belt
    d.polygon([(cx - 7, 19), (cx + 7, 19), (cx + 8, 25), (cx - 8, 25)], fill=GOLD, outline=BROWN)   # pauldrons
    # head and hood
    d.ellipse([cx - 6, 9, cx + 6, 22], fill=CREAM, outline=DEEP)
    d.ellipse([cx - 4, 12, cx + 4, 21], fill=(246, 214, 176, 255))
    d.point((cx - 2, 16), fill=OUT)
    d.point((cx + 2, 16), fill=OUT)
    # halo
    d.ellipse([cx - 7, 2, cx + 7, 8], outline=BRIGHT, width=2)
    # halberd held in front (left side)
    d.line([6, 8, 6, 55], fill=BROWN, width=2)
    d.polygon([(6, 0), (11, 8), (6, 14), (1, 8)], fill=BRIGHT, outline=OUT)
    d.polygon([(7, 16), (12, 18), (7, 22)], fill=GOLD, outline=OUT)
    d.line([6, 24, cx - 7, 28], fill=CREAM)                                    # hand to the pole
    return img


def warden_head():
    img = Image.new("RGBA", (28, 28), CLEAR)
    d = ImageDraw.Draw(img)
    d.ellipse([5, 7, 22, 26], fill=CREAM, outline=DEEP)
    d.ellipse([8, 11, 19, 24], fill=(246, 214, 176, 255))
    d.point((11, 17), fill=OUT)
    d.point((16, 17), fill=OUT)
    d.ellipse([5, 1, 22, 8], outline=BRIGHT, width=2)
    return img


# ------------------------------------------------------------------ the buff icon (32 x 32)
def buff():
    img = Image.new("RGBA", (32, 32), CLEAR)
    d = ImageDraw.Draw(img)
    d.ellipse([3, 3, 28, 28], fill=(255, 214, 96, 70))
    d.ellipse([5, 11, 26, 20], outline=BRIGHT, width=2)                     # halo
    d.polygon([(16, 1), (19, 12), (30, 16), (19, 20), (16, 31), (13, 20), (2, 16), (13, 12)], fill=PALE, outline=GOLD)
    d.ellipse([13, 13, 18, 18], fill=WATER3)
    return img


if __name__ == "__main__":
    fountain().save(path("Tiles", "AmbrosiaFountain.png"))
    waystone().save(path("Tiles", "CelestialWaystone.png"))
    warden().save(path("NPCs", "CityWarden.png"))
    warden_head().save(path("NPCs", "CityWarden_Head.png"))
    buff().save(path("Buffs", "Sanctified.png"))
    print("done")

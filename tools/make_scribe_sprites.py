#!/usr/bin/env python3
"""
Sprites for the Twin Scribes, the Human Self and everything they drop.
Run from the mod folder:   python3 tools/make_scribe_sprites.py
Any PNG can be replaced by hand: keep the same name and size.
"""
import math, os, random
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
random.seed(7)

PARCH, PSHADE, WHITE = (246, 240, 218), (200, 188, 156), (255, 255, 255)
GOLD, GDARK = (240, 190, 50), (140, 96, 24)
VELL, VSHADE, CHAR = (70, 50, 44), (42, 28, 28), (20, 10, 12)
RED, RDARK = (206, 32, 36), (110, 8, 20)


def canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def save(img, folder, name, line=(30, 18, 14), scale=2):
    """1px outline, then doubled to match Terraria's pixel size."""
    src = img.load()
    out = img.copy()
    for x in range(img.width):
        for y in range(img.height):
            if src[x, y][3] == 0 and any(
                    0 <= x + a < img.width and 0 <= y + b < img.height and src[x + a, y + b][3] > 0
                    for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                out.putpixel((x, y), line + (255,))
    full = os.path.join(ROOT, "Content", folder, name + ".png")
    os.makedirs(os.path.dirname(full), exist_ok=True)
    out.resize((img.width * scale, img.height * scale), Image.NEAREST).save(full)


def script(d, x0, x1, y0, y1, ink, step=4):
    """Rows of broken strokes, like handwriting."""
    for y in range(y0, y1, step):
        x = x0
        while x < x1:
            n = random.randint(1, 3)
            d.line([x, y, min(x1, x + n), y + random.choice((0, 0, 1))], fill=ink)
            x += n + 2


def metatron_body():
    img, d = canvas(36, 56)
    d.ellipse([11, 0, 25, 6], outline=GOLD)                                    # halo
    d.ellipse([13, 6, 23, 17], fill=WHITE)                                     # blank face
    d.line([15, 11, 21, 11], fill=GOLD)
    d.polygon([(12, 17), (24, 17), (31, 53), (25, 50), (18, 55), (11, 50), (5, 53)], fill=PARCH)
    d.polygon([(24, 17), (31, 53), (25, 50), (22, 30)], fill=PSHADE)
    script(d, 11, 25, 24, 49, GDARK)
    d.line([18, 18, 18, 52], fill=GOLD, width=2)
    d.polygon([(12, 18), (4, 32), (8, 34), (15, 24)], fill=PARCH)              # arms
    d.polygon([(24, 18), (32, 32), (28, 34), (21, 24)], fill=PARCH)
    d.line([31, 24, 34, 40], fill=GOLD, width=2)                               # golden quill
    d.polygon([(31, 24), (27, 14), (33, 18)], fill=WHITE)
    return img


def samael_body():
    img, d = canvas(36, 56)
    d.polygon([(13, 9), (5, 0), (8, 8), (12, 14)], fill=RDARK)                 # horns
    d.polygon([(23, 9), (31, 0), (28, 8), (24, 14)], fill=RDARK)
    d.ellipse([12, 6, 24, 18], fill=CHAR)
    for x in (15, 20):
        d.line([x, 11, x + 1, 11], fill=(255, 70, 40))
    d.polygon([(11, 17), (25, 17), (32, 50), (28, 46), (26, 55), (21, 47), (17, 54), (13, 46), (8, 53), (4, 47)], fill=VELL)
    d.polygon([(11, 17), (4, 47), (8, 53), (15, 30)], fill=VSHADE)
    script(d, 12, 25, 24, 44, CHAR)
    for x, n in ((13, 9), (18, 15), (23, 6), (8, 5), (27, 8)):                  # dripping wax
        y = 18 if 10 < x < 26 else 40
        d.line([x, y, x, y + n], fill=RED, width=1)
        d.ellipse([x - 1, y + n - 1, x + 1, y + n + 1], fill=RED)
    d.ellipse([15, 19, 21, 25], fill=RED)                                      # seal
    d.polygon([(11, 18), (3, 30), (7, 33), (14, 24)], fill=VELL)
    d.polygon([(25, 18), (33, 30), (29, 33), (22, 24)], fill=VELL)
    return img


def wing(base, shade, tip, ink):
    img, d = canvas(40, 18)
    d.polygon([(1, 9), (10, 3), (24, 1), (38, 2), (32, 6), (37, 8), (28, 10), (32, 14),
               (21, 13), (22, 17), (12, 13), (4, 12)], fill=base)
    for end in ((36, 3), (33, 8), (28, 13), (20, 15)):
        d.line([3, 9, end[0], end[1]], fill=shade)
        d.point(end, fill=tip)
    d.line([1, 9, 10, 3, 24, 1, 37, 2], fill=ink, width=2)
    return img


def glyph(i):
    img, d = canvas(12, 12)
    strokes = [[(2, 9, 5, 2), (5, 2, 9, 8), (3, 6, 8, 6)], [(3, 2, 8, 2), (8, 2, 4, 6), (4, 6, 8, 9)],
               [(6, 1, 6, 10), (3, 4, 9, 4), (3, 9, 6, 10)], [(2, 3, 5, 9), (5, 9, 7, 3), (7, 3, 10, 7)]][i]
    for s in strokes:
        d.line(s, fill=GOLD, width=2)
    d.point(strokes[0][:2], fill=WHITE)
    return img


def quill_scythe():
    img, d = canvas(20, 20)
    d.line([4, 17, 13, 6], fill=VELL, width=2)
    d.polygon([(13, 6), (16, 2), (9, 1), (3, 4), (1, 10), (6, 6), (11, 5)], fill=RDARK)
    d.line([3, 6, 12, 3], fill=RED)
    d.ellipse([3, 16, 5, 18], fill=RED)
    return img


def orb(size, core, rim):
    img, d = canvas(size, size)
    d.ellipse([1, 1, size - 2, size - 2], fill=rim)
    d.ellipse([3, 3, size - 4, size - 4], fill=core)
    return img


def quill_spear():
    img, d = canvas(26, 26)
    d.line([2, 23, 17, 8], fill=(150, 112, 60), width=2)
    d.polygon([(14, 11), (12, 4), (19, 5)], fill=WHITE)                        # holy vane
    d.polygon([(14, 11), (21, 13), (20, 6)], fill=RDARK)                       # hell vane
    d.polygon([(16, 7), (24, 1), (19, 10)], fill=GOLD)                         # nib
    d.line([17, 8, 23, 2], fill=GDARK)
    return img


def tome():
    img, d = canvas(15, 16)
    d.rectangle([1, 1, 12, 14], fill=(60, 36, 60))
    d.rectangle([3, 2, 13, 13], fill=PARCH)
    d.line([3, 2, 3, 13], fill=GOLD)
    for colour, y in ((GOLD, 5), (RED, 8), ((140, 80, 220), 11)):
        script(d, 5, 11, y, y + 1, colour)
    return img


def seal():
    img, d = canvas(14, 14)
    d.ellipse([1, 1, 12, 12], fill=(176, 36, 40))
    d.ellipse([3, 3, 10, 10], outline=GOLD)
    d.line([7, 4, 7, 9], fill=GOLD)
    d.line([5, 6, 9, 6], fill=GOLD)
    d.line([8, 0, 6, 4, 8, 7, 5, 10, 6, 13], fill=(0, 0, 0, 0))                # the break
    return img


def soul():
    img, d = canvas(12, 14)
    d.polygon([(6, 0), (9, 5), (11, 8), (9, 12), (6, 13), (2, 11), (1, 8), (4, 5)], fill=(150, 70, 210))
    d.polygon([(6, 4), (8, 8), (7, 11), (4, 10), (4, 7)], fill=(255, 150, 90))
    d.point((6, 8), fill=WHITE)
    return img


def ledger():
    img, d = canvas(16, 14)
    d.rectangle([1, 2, 7, 12], fill=PARCH)
    d.rectangle([8, 2, 14, 12], fill=VELL)
    d.line([7, 1, 7, 12], fill=GOLD)
    d.line([8, 1, 8, 12], fill=RED)
    return img


def mirror():
    img, d = canvas(14, 16)
    d.ellipse([1, 0, 12, 12], fill=(150, 150, 165))
    d.ellipse([3, 2, 10, 10], fill=(180, 220, 240))
    d.line([9, 2, 6, 6, 8, 7, 4, 10], fill=CHAR)
    d.rectangle([5, 12, 8, 15], fill=(120, 110, 130))
    return img


def head(colour, horns=False, halo=False):
    img, d = canvas(16, 16)
    if halo:
        d.ellipse([3, 0, 12, 4], outline=GOLD)
    if horns:
        d.polygon([(4, 6), (1, 0), (6, 4)], fill=RDARK)
        d.polygon([(11, 6), (14, 0), (9, 4)], fill=RDARK)
    d.ellipse([3, 3, 12, 14], fill=colour)
    for x in (5, 9):
        d.line([x, 8, x + 1, 8], fill=RED if horns else GDARK)
    return img


def holy_icon():
    img, d = canvas(16, 16)
    d.rectangle([0, 0, 15, 15], fill=(90, 66, 20, 255))
    d.polygon([(8, 1), (12, 7), (12, 12), (8, 14), (4, 12), (4, 8), (6, 9)], fill=GOLD)
    d.polygon([(8, 7), (10, 11), (8, 13), (6, 11)], fill=WHITE)
    return img


B, P, M = "NPCs/Bosses", "Projectiles/Bosses", "Items/Materials"
save(metatron_body(), B, "Metatron", (120, 90, 40))
save(wing(PARCH, GOLD, WHITE, GDARK), B, "Metatron_Wing", (120, 90, 40))
save(head(WHITE, halo=True), B, "Metatron_Head_Boss", scale=2)
save(samael_body(), B, "Samael", (8, 2, 4))
save(wing(VELL, RDARK, RED, CHAR), B, "Samael_Wing", (8, 2, 4))
save(head(CHAR, horns=True), B, "Samael_Head_Boss")
blank = canvas(20, 21)[0]
save(blank, B, "HumanSelf")                                   # it is drawn as a copy of the player
save(head((224, 168, 130)), B, "HumanSelf_Head_Boss")

sheet = Image.new("RGBA", (12, 48), (0, 0, 0, 0))
for i in range(4):
    sheet.paste(glyph(i), (0, i * 12))
save(sheet, P, "ScribeGlyph", (110, 72, 16))
save(orb(9, WHITE, (255, 232, 150)), P, "ScribeLight", (190, 150, 60))
save(quill_scythe(), P, "QuillScythe")
save(canvas(8, 8)[0], P, "ReflectedShot")

inks = [(240, 190, 50), (60, 170, 240), (60, 210, 120), (220, 40, 60), (150, 80, 220)]
sheet = Image.new("RGBA", (9, 45), (0, 0, 0, 0))
for i, c in enumerate(inks):
    sheet.paste(orb(9, c, tuple(v // 2 for v in c)), (0, i * 9))
save(sheet, "Projectiles", "ChaosInk")

save(ledger(), "Items/Boss", "BlankLedger")
save(mirror(), "Items/Boss", "CrackedMirror")
save(tome(), "Items/Boss", "UnwrittenPage")
save(quill_spear(), "Items/Boss", "QuillOfDualities")
save(seal(), M, "ShatteredSeal")
save(soul(), M, "ChaosSoul")
save(holy_icon(), "Buffs", "HolyFire")

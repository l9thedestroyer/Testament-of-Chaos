#!/usr/bin/env python3
"""
Generates the wing sprites (item icon + 4-frame worn sheet) and the dust / soul icons.
Run from the mod folder:   python3 tools/make_wing_sprites.py
Any PNG can be replaced by hand: keep the same name and size.
"""
import math, os, random
from PIL import Image, ImageDraw
from make_gear_sprites import ORES, ramp

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WINGS = os.path.join(ROOT, "Content", "Items", "Wings")
MATS = os.path.join(ROOT, "Content", "Items", "Materials")

FW, FH = 83, 73          # one frame at half size; saved at 2x like the game's own art
ROOT_AT = (44, 36)       # where the wing joins the back
# angle of the wing's leading edge per frame (degrees above straight back), and its length factor
POSES = [(-35, 0.8), (55, 1.0), (15, 1.05), (-20, 1.0)]


def point(angle, dist, origin):
    a = math.radians(angle)
    return (origin[0] - math.cos(a) * dist, origin[1] - math.sin(a) * dist)


def outline(img, colour):
    src = img.copy()
    for x in range(img.width):
        for y in range(img.height):
            if src.getpixel((x, y))[3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and src.getpixel((nx, ny))[3]:
                    img.putpixel((x, y), colour + (255,))
                    break
    return img


def wing(size, origin, angle, length, base, accent, angelic, tier):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    dark, shade, mid, light, pale = [c + (255,) for c in ramp(base)]
    elbow = point(angle + 12, length * 0.5, origin)
    tip = point(angle, length, origin)
    feathers = 4 + tier // 2

    if angelic:
        # layered feathers hanging from the arm, longest at the tip
        for i in range(feathers, -1, -1):
            t = i / feathers
            start = point(angle + 8, length * (0.15 + 0.75 * t), origin)
            end = point(angle - 62 + 45 * t, length * (0.45 + 0.2 * t), start)
            d.line([start, end], fill=shade if i % 2 else mid, width=4)
            d.line([start, end], fill=light if i % 2 else pale, width=2)
        d.line([origin, elbow, tip], fill=pale, width=3)
    else:
        # bat membrane with scalloped lower edge and finger bones
        ends = [point(angle - 80 * i / feathers, length * (1.0 - 0.45 * i / feathers), origin)
                for i in range(feathers + 1)]
        edge = [origin, elbow, tip]
        for a, b in zip(ends, ends[1:]):
            m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
            edge += [(m[0] + (elbow[0] - m[0]) * 0.3, m[1] + (elbow[1] - m[1]) * 0.3), b]
        d.polygon(edge, fill=shade)
        for e in ends[1:]:
            d.line([elbow, e], fill=mid, width=1)
        d.line([origin, elbow, tip], fill=light, width=2)

    if tier >= 3:        # gem at the joint
        d.ellipse([elbow[0] - 2, elbow[1] - 2, elbow[0] + 2, elbow[1] + 2], fill=accent + (255,))
    if tier >= 5:        # glowing tip
        d.ellipse([tip[0] - 1, tip[1] - 1, tip[0] + 1, tip[1] + 1], fill=accent + (255,))
    return outline(img, ramp(base)[0])


def double(img):
    return img.resize((img.width * 2, img.height * 2), Image.NEAREST)


def make_wings(name, base, accent, angelic, tier):
    sheet = Image.new("RGBA", (FW, FH * 4), (0, 0, 0, 0))
    for f, (angle, scale) in enumerate(POSES):
        length = (16 + tier) * scale
        sheet.paste(wing((FW, FH), ROOT_AT, angle, length, base, accent, angelic, tier), (0, FH * f))
    double(sheet).save(os.path.join(WINGS, name + "Wings_Wings.png"))

    # item icon: a mirrored pair
    half = wing((19, 28), (17, 18), 45, 17, base, accent, angelic, tier)
    icon = Image.new("RGBA", (38, 28), (0, 0, 0, 0))
    icon.alpha_composite(half, (0, 0))
    icon.alpha_composite(half.transpose(Image.FLIP_LEFT_RIGHT), (19, 0))
    double(icon.crop(icon.getbbox())).save(os.path.join(WINGS, name + "Wings.png"))


def make_dust(name, base):
    rng = random.Random(name)
    img = Image.new("RGBA", (13, 11), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    _, shade, mid, light, pale = [c + (255,) for c in ramp(base)]
    d.polygon([(1, 9), (4, 6), (6, 4), (8, 6), (11, 9)], fill=mid)
    d.line([(2, 9), (10, 9)], fill=shade)
    for _ in range(9):
        img.putpixel((rng.randrange(2, 11), rng.randrange(5, 9)), rng.choice([light, pale, shade]))
    for x, y in ((3, 2), (9, 3), (6, 1)):
        img.putpixel((x, y), pale)
    double(outline(img, ramp(base)[0])).save(os.path.join(MATS, name + ".png"))


def make_soul(name, base):
    img = Image.new("RGBA", (13, 15), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    _, shade, mid, light, pale = [c + (255,) for c in ramp(base)]
    d.polygon([(6, 1), (9, 5), (11, 9), (6, 13), (1, 9), (4, 6)], fill=mid)
    d.ellipse([3, 6, 9, 12], fill=light)
    d.ellipse([5, 8, 7, 10], fill=pale)
    double(outline(img, ramp(base)[0])).save(os.path.join(MATS, name + ".png"))


if __name__ == "__main__":
    for i, (name, base, accent, angelic) in enumerate(ORES):
        make_wings(name, base, accent, angelic, i % 5 + 1)
    make_dust("AngelDust", (240, 220, 140))
    make_dust("DustOfDespair", (110, 70, 130))
    make_soul("AngelSoul", (150, 220, 255))
    make_soul("DevilSoul", (220, 40, 50))

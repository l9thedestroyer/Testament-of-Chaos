#!/usr/bin/env python3
"""
Generates Ophanim's sprites, its attacks and its drops.
Run from the mod folder:   python3 tools/make_boss_sprites.py
Any PNG can be replaced by hand: keep the same name and size.
"""
import math, os, random
from PIL import Image, ImageDraw
from make_wing_sprites import wing, double, outline, FW, FH, ROOT_AT, POSES

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def path(*p):
    full = os.path.join(ROOT, "Content", *p)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    return full


DARK = (60, 40, 16, 255)
BRASS = (176, 128, 50, 255)
GOLD = (232, 190, 84, 255)
PALE = (255, 236, 160, 255)
STONE = (236, 230, 214, 255)
SHADE = (176, 166, 150, 255)
WHITE = (255, 255, 255, 255)
TEAR = (130, 210, 255, 255)


def canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def eye(d, x, y, r, tear=True):
    d.ellipse([x - r - 1, y - r * 0.7 - 1, x + r + 1, y + r * 0.7 + 1], fill=DARK)
    d.ellipse([x - r, y - r * 0.7, x + r, y + r * 0.7], fill=PALE)
    p = max(1, r * 0.45)
    d.ellipse([x - p, y - p, x + p, y + p], fill=(255, 140, 30, 255))
    d.point((x, y), fill=DARK)
    if tear and r >= 3:
        d.line([x, y + r * 0.7 + 1, x, y + r * 0.7 + r], fill=TEAR)


def ring(size, band, eyes, chunks=0):
    """A brass hoop with alabaster plates, studded with eyes; chunks of pillar wedged in."""
    img, d = canvas(size, size)
    c, out = size / 2, size / 2 - 7
    d.ellipse([c - out, c - out, c + out, c + out], fill=BRASS)
    for a in range(0, 360, 45):
        d.pieslice([c - out, c - out, c + out, c + out], a, a + 18, fill=STONE)
    d.ellipse([c - out + 2, c - out + 2, c + out - 2, c + out - 2], outline=GOLD)
    d.ellipse([c - out + band, c - out + band, c + out - band, c + out - band], fill=(0, 0, 0, 0))
    mid = out - band / 2
    for i in range(eyes):
        a = math.tau * i / eyes
        eye(d, c + math.cos(a) * mid, c + math.sin(a) * mid, band * 0.34 if i % 2 else band * 0.25)
    for i in range(chunks):
        a = math.tau * (i + 0.4) / chunks
        x, y = c + math.cos(a) * out, c + math.sin(a) * out
        d.rectangle([x - 6, y - 6, x + 6, y + 6], fill=STONE)
        d.line([x - 2, y - 6, x - 2, y + 6], fill=SHADE, width=2)
    return outline(img, DARK[:3])


def core():
    img, d = canvas(38, 38)
    d.ellipse([2, 2, 35, 35], fill=GOLD)
    d.ellipse([5, 5, 32, 32], fill=STONE)
    for i in range(10):
        a = math.tau * i / 10
        eye(d, 18.5 + math.cos(a) * 12, 18.5 + math.sin(a) * 12, 3, False)
    eye(d, 18.5, 18.5, 9)
    return double(outline(img, DARK[:3]))


def pillar():
    img, d = canvas(14, 50)
    d.polygon([(3, 0), (11, 2), (11, 46), (8, 42), (6, 49), (3, 44)], fill=STONE)
    for x in (5, 8):
        d.line([x, 3, x, 42], fill=SHADE)
    d.rectangle([1, 8, 12, 11], fill=GOLD)
    for y in (18, 27, 35):
        eye(d, 7, y, 3, False)
    return double(outline(img, DARK[:3]))


def flame():
    img, d = canvas(14, 14)
    d.polygon([(7, 0), (10, 5), (13, 8), (10, 13), (4, 13), (1, 8), (4, 5)], fill=(255, 176, 40, 255))
    d.ellipse([3, 5, 10, 12], fill=PALE)
    d.ellipse([5, 7, 8, 10], fill=WHITE)
    return double(img)


def bolt(radius):
    size = radius * 2 + 4
    img, d = canvas(size, size)
    eye(d, size / 2 - 0.5, size / 2 - 0.5, radius, False)
    return double(img)


def saw():
    img, d = canvas(36, 36)
    for i in range(10):
        a = math.tau * i / 10
        d.polygon([(18 + math.cos(a) * 17, 18 + math.sin(a) * 17),
                   (18 + math.cos(a + 0.55) * 11, 18 + math.sin(a + 0.55) * 11),
                   (18 + math.cos(a - 0.1) * 11, 18 + math.sin(a - 0.1) * 11)], fill=STONE)
    d.ellipse([5, 5, 31, 31], fill=BRASS)
    d.ellipse([11, 11, 25, 25], fill=(0, 0, 0, 0))
    for i in range(4):
        a = math.tau * i / 4
        eye(d, 18 + math.cos(a) * 10, 18 + math.sin(a) * 10, 3, False)
    return double(outline(img, DARK[:3]))


def glass():
    img, d = canvas(16, 56)
    d.polygon([(8, 0), (12, 22), (15, 55), (1, 55), (4, 28)], fill=(255, 196, 60, 220))
    d.polygon([(8, 2), (8, 55), (4, 55), (6, 26)], fill=(255, 240, 170, 230))
    d.line([(8, 4), (11, 54)], fill=(196, 128, 30, 255))
    return double(outline(img, (140, 90, 20)))


def compass():
    img, d = canvas(17, 17)
    d.ellipse([1, 1, 15, 15], fill=BRASS)
    d.ellipse([3, 3, 13, 13], fill=STONE)
    d.polygon([(8, 1), (10, 8), (8, 15), (6, 8)], fill=GOLD)
    eye(d, 8, 8, 3, False)
    return double(outline(img, DARK[:3]))


def buff():
    img, d = canvas(16, 16)
    d.rectangle([0, 0, 15, 15], fill=(60, 44, 90, 255), outline=(210, 180, 100, 255))
    d.ellipse([2, 2, 13, 13], outline=GOLD)
    eye(d, 7.5, 7.5, 4, False)
    return double(img)


def wheel_icon():
    img, d = canvas(17, 17)
    d.ellipse([1, 1, 15, 15], fill=BRASS)
    d.ellipse([4, 4, 12, 12], fill=(0, 0, 0, 0))
    for i in range(6):
        a = math.tau * i / 6
        d.line([8, 8, 8 + math.cos(a) * 6, 8 + math.sin(a) * 6], fill=GOLD)
    d.polygon([(10, 0), (16, 4), (11, 6)], fill=(0, 0, 0, 0))     # the crack
    eye(d, 8, 8, 3, False)
    return double(outline(img, DARK[:3]))


def chariot_wings():
    base, accent = (222, 184, 92), (255, 255, 255)
    sheet = Image.new("RGBA", (FW, FH * 4), (0, 0, 0, 0))
    for f, (angle, scale) in enumerate(POSES):
        img = wing((FW, FH), ROOT_AT, angle, 23 * scale, base, accent, True, 5)
        d = ImageDraw.Draw(img)
        x, y = ROOT_AT[0] - 3, ROOT_AT[1]
        d.ellipse([x - 7, y - 7, x + 7, y + 7], outline=BRASS, width=2)     # chariot wheel at the joint
        for i in range(4):
            a = math.pi * i / 4 + f * 0.4
            d.line([x - math.cos(a) * 6, y - math.sin(a) * 6, x + math.cos(a) * 6, y + math.sin(a) * 6], fill=GOLD)
        eye(d, x, y, 3, False)
        sheet.paste(img, (0, FH * f))
    double(sheet).save(path("Items", "Boss", "FallenChariotWings_Wings.png"))

    half = wing((24, 34), (22, 23), 45, 22, base, accent, True, 5)
    icon = Image.new("RGBA", (48, 34), (0, 0, 0, 0))
    icon.alpha_composite(half, (0, 0))
    icon.alpha_composite(half.transpose(Image.FLIP_LEFT_RIGHT), (24, 0))
    d = ImageDraw.Draw(icon)
    d.ellipse([18, 17, 29, 28], fill=BRASS)
    eye(d, 23.5, 22.5, 4, False)
    icon.crop(icon.getbbox()).save(path("Items", "Boss", "FallenChariotWings.png"))


if __name__ == "__main__":
    bosses = lambda n: path("NPCs", "Bosses", n)
    shots = lambda n: path("Projectiles", "Bosses", n)

    outer = double(ring(116, 13, 22, 4))
    inner = double(ring(80, 11, 14))
    middle, pil = core(), pillar()
    outer.save(bosses("Ophanim_RingOuter.png"))
    inner.save(bosses("Ophanim_RingInner.png"))
    middle.save(bosses("Ophanim_Core.png"))
    pil.save(bosses("Ophanim_Pillar.png"))

    whole = Image.new("RGBA", outer.size, (0, 0, 0, 0))     # used by the bestiary
    for part in (outer, inner, middle):
        whole.alpha_composite(part, ((outer.width - part.width) // 2, (outer.height - part.height) // 2))
    whole.save(bosses("Ophanim.png"))
    middle.resize((32, 32), Image.NEAREST).save(bosses("Ophanim_Head_Boss.png"))

    flame().save(shots("HolyFireWheel.png"))
    bolt(5).save(shots("WeepingEyeBolt.png"))
    saw().save(shots("BrokenRing.png"))
    glass().save(shots("GoldenGlass.png"))
    bolt(5).save(shots("OrderedEye.png"))
    bolt(3).save(shots("OrderedEyeBolt.png"))
    compass().save(path("Items", "Boss", "CompassOfOrder.png"))
    wheel_icon().save(path("Items", "Boss", "CrackedChariotWheel.png"))
    buff().save(path("Buffs", "OrderedEyesBuff.png"))
    chariot_wings()

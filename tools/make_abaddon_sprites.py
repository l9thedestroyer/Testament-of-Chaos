#!/usr/bin/env python3
"""
Generates Abaddon's sprites, his attacks and his drops.
Run from the mod folder:   python3 tools/make_abaddon_sprites.py
Any PNG can be replaced by hand: keep the same name and size.
"""
import math, random
from PIL import Image
from make_boss_sprites import canvas, path, eye
from make_wing_sprites import double, outline

INK = (14, 8, 12)
BONE = (222, 212, 188, 255)
BONE2 = (158, 144, 124, 255)
ROBE = (54, 26, 34, 255)
ROBE2 = (86, 36, 40, 255)
FIRE = (255, 120, 30, 255)
HOT = (255, 214, 90, 255)
IRON = (96, 88, 100, 255)
IRON2 = (152, 144, 156, 255)
VOID = (44, 10, 64, 255)
VIOLET = (170, 60, 220, 255)


def chain_line(d, a, b, n):
    for i in range(n + 1):
        x, y = a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n
        d.ellipse([x - 1.5, y - 1.5, x + 1.5, y + 1.5], outline=IRON2 if i % 2 else IRON)


def body():
    img, d = canvas(52, 90)
    rng = random.Random(7)
    # tattered robe, burning along the hem
    hem = [(x, 78 + rng.randrange(0, 11)) for x in range(42, 7, -4)]
    d.polygon([(16, 26), (36, 26), (42, 50), (45, 76)] + hem + [(7, 76), (11, 48)], fill=ROBE)
    for x in (16, 24, 33):
        d.line([x, 40, x + rng.randrange(-3, 4), 78], fill=ROBE2, width=2)
    for x, y in hem:
        d.line([x, y, x, y - 4], fill=FIRE, width=2)
        d.point((x, y - 1), fill=HOT)
    # judge's collar and open chest showing ribs
    d.polygon([(21, 27), (31, 27), (26, 46)], fill=INK + (255,))
    for y in (30, 34, 38):
        d.line([23, y, 29, y], fill=BONE2)
    d.polygon([(19, 26), (26, 40), (22, 26)], fill=BONE)
    d.polygon([(33, 26), (26, 40), (30, 26)], fill=BONE)
    # skull under a hood
    d.polygon([(17, 24), (18, 8), (26, 2), (34, 8), (35, 24)], fill=ROBE2)
    d.ellipse([20, 7, 32, 20], fill=BONE)
    d.rectangle([23, 18, 30, 24], fill=BONE)
    for x in (22, 27):
        d.rectangle([x, 12, x + 3, 15], fill=INK + (255,))
        d.point((x + 2, 13), fill=HOT)
    for x in (24, 26, 28):
        d.line([x, 21, x, 23], fill=BONE2)
    # arms and bony hands
    for s, x in ((-1, 16), (1, 36)):
        d.line([x, 29, x + s * 8, 40, x + s * 7, 46], fill=ROBE2, width=5)
        d.ellipse([x + s * 7 - 3, 44, x + s * 7 + 3, 50], fill=BONE)
    # wrapped in iron chains
    chain_line(d, (14, 30), (39, 58), 9)
    chain_line(d, (38, 32), (12, 62), 9)
    chain_line(d, (10, 66), (43, 68), 10)
    return double(outline(img, INK))


def key(w=22, h=64):
    img, d = canvas(w, h)
    c = w // 2
    d.rectangle([c - 2, 12, c + 2, h - 14], fill=IRON)          # shaft
    d.line([c - 1, 12, c - 1, h - 14], fill=IRON2)
    d.line([c, 16, c, h - 18], fill=FIRE)                        # glow
    d.ellipse([c - 7, h - 17, c + 7, h - 3], fill=IRON)          # bow
    d.ellipse([c - 3, h - 13, c + 3, h - 7], fill=(0, 0, 0, 0))
    d.polygon([(c - 3, 12), (c, 1), (c + 3, 12)], fill=IRON2)    # tip
    d.rectangle([c + 3, 6, w - 2, 12], fill=IRON)                # teeth
    d.rectangle([c + 3, 16, w - 4, 20], fill=IRON)
    d.rectangle([c + 3, 24, w - 2, 28], fill=IRON)
    for y in (9, 18, 26):
        d.line([c + 3, y, w - 5, y], fill=HOT)
    d.rectangle([c - 6, h - 22, c + 6, h - 19], fill=IRON2)
    return outline(img, INK)


def censer():
    img, d = canvas(16, 22)
    chain_line(d, (8, 0), (8, 8), 3)
    d.pieslice([2, 6, 14, 20], 0, 180, fill=IRON)
    d.pieslice([3, 8, 13, 18], 180, 360, fill=IRON2)
    for x in (5, 8, 11):
        d.point((x, 11), fill=HOT)
    d.line([3, 13, 13, 13], fill=FIRE)
    d.rectangle([6, 19, 10, 21], fill=IRON)
    return double(outline(img, INK))


def link():
    img, d = canvas(6, 9)
    d.ellipse([1, 0, 4, 8], outline=(230, 222, 232, 255))        # pale, so it can be tinted
    return double(outline(img, INK))


def locust():
    img, d = canvas(14, 10)
    d.ellipse([2, 4, 10, 7], fill=VOID)
    d.ellipse([9, 3, 12, 6], fill=VIOLET)
    d.polygon([(6, 4), (1, 0), (9, 3)], fill=VIOLET)
    d.line([4, 7, 2, 9], fill=VOID)
    d.line([8, 7, 9, 9], fill=VOID)
    d.point((11, 4), fill=HOT)
    return double(outline(img, INK))


def rift():
    img, d = canvas(18, 46)
    d.polygon([(9, 0), (14, 16), (12, 24), (16, 30), (9, 45), (4, 28), (6, 22), (2, 14)], fill=VIOLET)
    d.polygon([(9, 5), (11, 18), (10, 24), (12, 30), (9, 39), (7, 28), (8, 22), (6, 15)], fill=INK + (255,))
    return double(outline(img, VOID[:3]))


def shackles():
    img, d = canvas(17, 17)
    for x in (1, 9):
        d.ellipse([x, 7, x + 7, 15], outline=IRON2, width=2)
        d.point((x + 3, 7), fill=HOT)
    chain_line(d, (4, 6), (8, 2), 2)
    chain_line(d, (8, 2), (12, 6), 2)
    return double(outline(img, INK))


def seal():
    img, d = canvas(17, 17)
    d.ellipse([1, 1, 15, 15], fill=(120, 60, 40, 255))
    d.ellipse([3, 3, 13, 13], outline=(176, 96, 52, 255))
    d.ellipse([6, 4, 10, 8], fill=INK + (255,))
    d.polygon([(7, 7), (9, 7), (10, 13), (6, 13)], fill=INK + (255,))
    d.point((8, 6), fill=HOT)
    return double(outline(img, INK))


if __name__ == "__main__":
    boss = lambda n: path("NPCs", "Bosses", n)
    shot = lambda n: path("Projectiles", "Bosses", n)
    item = lambda n: path("Items", "Boss", n)

    figure = body()
    figure.save(boss("Abaddon.png"))
    figure.crop((26, 0, 78, 52)).resize((32, 32), Image.NEAREST).save(boss("Abaddon_Head_Boss.png"))
    big = double(key())
    big.save(boss("Abaddon_Key.png"))
    censer().save(boss("Abaddon_Censer.png"))
    link().save(boss("Abaddon_Chain.png"))

    locust().save(shot("ShadowLocust.png"))
    rift().save(shot("AbyssRift.png"))
    flail = double(key(22, 40))
    flail.save(shot("PitKeyFlail.png"))

    # held like a sword: grip bottom-left, teeth top-right
    sword = key(22, 44).rotate(-45, resample=Image.NEAREST, expand=True)
    sword = double(sword.crop(sword.getbbox()))
    sword.save(item("KeyToThePit.png"))
    shackles().save(item("ShacklesOfTheAbyss.png"))
    seal().save(item("RustedPitSeal.png"))

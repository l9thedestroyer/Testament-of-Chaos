#!/usr/bin/env python3
"""
Generates every sprite for the ore gear (tools, weapons, armor, bolts).

Run from the mod folder:   python3 tools/make_gear_sprites.py
Needs Pillow. The armor sheets are recolours of tModLoader's ExampleMod armor templates (so the pose
frames line up with the player); put the four template PNGs in tools/templates/ (the script says which).

Every sprite can be replaced by hand later: just overwrite the PNG with one of the same name and size.
"""
import math, os, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GEAR = os.path.join(ROOT, "Content", "Items", "Gear")
PROJ = os.path.join(ROOT, "Content", "Projectiles")
TPL = os.path.join(ROOT, "tools", "templates")
os.makedirs(GEAR, exist_ok=True)
os.makedirs(PROJ, exist_ok=True)

# name, base colour (matches the ore's map colour), accent (gem / glow), angelic?
ORES = [
    ("Fulmenite", (255, 226, 58),  (255, 252, 210), True),
    ("Aquavite",  (42, 154, 232),  (150, 244, 255), True),
    ("Agapite",   (240, 80, 154),  (255, 205, 228), True),
    ("Sophite",   (138, 80, 224),  (224, 196, 255), True),
    ("Elpidite",  (52, 200, 112),  (205, 255, 215), True),
    ("Irite",     (255, 42, 26),   (255, 170, 70),  False),
    ("Cindrite",  (255, 138, 16),  (255, 236, 130), False),
    ("Malicite",  (154, 208, 32),  (232, 255, 120), False),
    ("Delirite",  (224, 32, 208),  (255, 170, 250), False),
    ("Gloomite",  (74, 104, 200),  (170, 190, 255), False),
]


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def ramp(base):
    """outline, shade, mid, light, pale"""
    black = (12, 8, 14)
    white = (255, 255, 255)
    return [mix(base, black, 0.82), mix(base, black, 0.52), mix(base, black, 0.14),
            mix(base, white, 0.32), mix(base, white, 0.62)]


GOLD = [(70, 50, 18), (130, 96, 34), (196, 158, 60), (236, 206, 110), (255, 240, 170)]
IRON = [(18, 12, 20), (44, 34, 46), (74, 58, 72), (110, 90, 104), (150, 128, 142)]


# ---------------------------------------------------------------- rendering helpers
class Canvas:
    def __init__(self, size=40):
        self.size = size
        self.px = {}

    def set(self, x, y, c):
        if 0 <= x < self.size and 0 <= y < self.size:
            self.px[(x, y)] = c

    def image(self, outline):
        im = Image.new("RGBA", (self.size, self.size), (0, 0, 0, 0))
        for (x, y), c in self.px.items():
            im.putpixel((x, y), c + (255,))
        # 4-neighbour outline
        out = []
        for x in range(self.size):
            for y in range(self.size):
                if (x, y) in self.px:
                    continue
                if any((x + dx, y + dy) in self.px for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    out.append((x, y))
        for x, y in out:
            im.putpixel((x, y), outline + (255,))
        return im


def diag(size, fn):
    """Draw fn(u, v) over a diagonal item: u runs up-right from the bottom-left, v is across the item."""
    c = Canvas(size)
    ox, oy = 2.0, size - 3.0
    s = math.sqrt(0.5)
    for x in range(size):
        for y in range(size):
            px, py = x + 0.5 - ox, y + 0.5 - oy
            u = (px - py) * s
            v = (px + py) * s
            col = fn(u, v)
            if col is not None:
                c.set(x, y, col)
    return c


# ---------------------------------------------------------------- items
def sword(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    bw = 2.1 + 0.28 * t
    start = 11.5
    L = 24 + 3.2 * t
    gw = 5.0 + 0.8 * t

    def fn(u, v):
        # pommel gem
        if (u - 1.6) ** 2 + v * v <= 2.6:
            return acc
        if 2.6 <= u < 9.5 and abs(v) <= 1.25:
            return H[1] if int(u) % 2 else H[2]
        # cross guard: wings sweep up for Heaven, horns droop for Hell
        curve = (0.07 if ang else -0.07) * v * v
        if abs(v) <= gw and abs(u - (10.4 + curve)) <= 1.2:
            return H[3] if v < 0 else H[2]
        if start <= u <= start + L:
            k = (u - start) / L
            w = bw if k < 0.72 else bw * (1 - (k - 0.72) / 0.28)
            if not ang and v > 0:
                w += 0.9 if math.sin(u * 1.35) > 0.35 else 0
            if abs(v) <= w:
                if abs(v) < 0.7:
                    return R[4]          # fuller / ridge
                return R[3] if v < 0 else R[1]
        return None
    return diag(size, fn).image(R[0])


def axe(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    ext = 8 + 0.9 * t

    def fn(u, v):
        if 0 <= u <= 36 and abs(v) <= 1.2:
            return (H[2] if int(u) % 3 else H[1]) if u < 22 else H[3]
        if 22 <= u <= 38:
            k = (u - 30) / 8.0
            if abs(k) <= 1:
                e = ext * math.sqrt(max(0.0, 1 - k * k))
                if 1.2 < v <= 1.2 + e:
                    edge = v > 1.2 + e - 1.6
                    return R[4] if edge else (R[2] if v < 1.2 + e * 0.5 else R[3])
            if not ang and 24 <= u <= 36 and -6.5 <= v < -1.2 and (u - 24) < 12 - 1.6 * abs(v + 1.2):
                return R[1] if v > -3.5 else R[2]            # back spike for Hell
            if ang and 25 <= u <= 33 and -3.4 <= v < -1.2 and abs(u - 29) < 3 - (abs(v) - 1.2):
                return acc                                    # small gem on the back for Heaven
        return None
    return diag(size, fn).image(R[0])


def pickaxe(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    half = 11 + 0.9 * t

    def fn(u, v):
        if 0 <= u <= 37 and abs(v) <= 1.2:
            return (H[2] if int(u) % 3 else H[1])
        if abs(v) <= half:
            bend = (0.05 if ang else 0.028) * v * v
            centre = 36.5 - bend
            thick = 3.2 * (1 - 0.72 * (abs(v) / half) ** 1.6)
            if not ang and v > 0:
                thick *= 1.0 + 0.2 * (abs(v) / half)
            if abs(u - centre) <= thick:
                if abs(v) < 2.0:
                    return acc if ang else R[3]
                return R[4] if u - centre > thick * 0.45 else (R[3] if u > centre else R[2])
        return None
    return diag(size, fn).image(R[0])


def hammer(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    hw = 7 + 0.5 * t

    def fn(u, v):
        if 0 <= u <= 33 and abs(v) <= 1.2:
            return (H[2] if int(u) % 3 else H[1])
        if 26 <= u <= 37.5 and abs(v) <= hw:
            if abs(v) > hw - 1.4 and (u < 27.4 or u > 36.1):
                return None
            if abs(v) >= hw - 1.8:
                return H[3] if ang else IRON[3]       # end caps / bands
            return R[4] if u > 35 else (R[3] if v < 0 else R[2])
        if not ang and 28 <= u <= 36 and hw < abs(v) <= hw + 3.2 and abs(u - 32) < 3.2 - (abs(v) - hw):
            return R[1]                                # spikes on the Hell head
        if ang and 29 <= u <= 34.5 and abs(v) < 2.2:
            return acc                                  # gem in the Heaven head
        return None
    return diag(size, fn).image(R[0])


def bow(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    c = Canvas(size)
    top, bot = 3, 36
    mid = (top + bot) / 2.0
    half = (bot - top) / 2.0
    belly = 27 + (t - 3) * 0.6
    for y in range(top, bot + 1):
        k = (y - mid) / half
        x = belly - 17 * k * k
        th = 1.9 - 0.9 * abs(k) ** 2
        for xx in range(int(x - th), int(x + th) + 1):
            col = R[3] if xx <= x - th * 0.2 else R[2]
            if abs(k) < 0.12:
                col = H[2]                         # grip
            c.set(xx, y, col)
    # string
    xs = int(belly - 17) + 1
    for y in range(top + 1, bot):
        c.set(xs + 1, y, (225, 225, 230) if y % 2 else (190, 190, 200))
    # tips: little feathers (Heaven) or hooked horns (Hell)
    for sgn, y0 in ((-1, top), (1, bot)):
        for d in range(1, 4 + (t > 3)):
            if ang:
                c.set(xs - 1 - d // 2, y0 - sgn * d // 2 * 0 + (-sgn if d > 1 else 0) * (d - 1) // 2, R[4] if d > 1 else acc)
                c.set(xs + 1 + d, y0 + (-sgn if d > 2 else 0), R[4])
            else:
                c.set(xs + 1 + d, y0 - sgn * (d // 2), R[1])
                c.set(xs - 1, y0 + sgn * -(d // 2), R[1])
        c.set(xs + 1, y0, acc)
    # gem at the belly
    c.set(int(belly), int(mid) - 3, acc)
    c.set(int(belly), int(mid) + 3, acc)
    return c.image(R[0])


def staff(i, size=40):
    name, base, acc, ang = ORES[i]
    t = i % 5 + 1
    R = ramp(base)
    H = GOLD if ang else IRON
    orb = 3.4 + 0.25 * t

    def fn(u, v):
        if 0 <= u <= 33 and abs(v) <= 1.2:
            return (H[2] if int(u) % 4 else H[3])
        if 0 <= u <= 2 and abs(v) <= 1.7:
            return H[3]
        d2 = (u - 38) ** 2 + v * v
        if d2 <= orb * orb:
            if d2 <= (orb * 0.45) ** 2:
                return acc
            return R[4] if (v < -0.2 and u > 38) else (R[3] if d2 < (orb * 0.8) ** 2 else R[2])
        if ang:
            # halo ring and two little wings under the orb
            ring = abs(math.sqrt(d2) - (orb + 2.6))
            if ring <= 0.55 and u > 35.6:
                return H[3]
            if 30 <= u <= 35 and 1.2 < abs(v) <= 1.2 + (35 - u) * 0.75 and abs(v) < 6.5:
                return H[3] if abs(v) > 3 else R[3]
        else:
            # two horns curling up around the orb
            for sg in (-1, 1):
                horn_v = sg * (orb + 1.3 + 0.12 * (u - 31) ** 2 * 0.2)
                if 31 <= u <= 43 and abs(v - horn_v) <= 1.0 - 0.05 * (u - 31) and sg * v > 1.4:
                    return R[1]
        return None
    return diag(size, fn).image(R[0])


def bolt(i, size=16):
    name, base, acc, ang = ORES[i]
    R = ramp(base)
    c = Canvas(size)
    cx = cy = (size - 1) / 2.0
    for x in range(size):
        for y in range(size):
            d = math.hypot(x - cx, y - cy)
            if d <= 2.4:
                c.set(x, y, acc)
            elif d <= 4.2:
                c.set(x, y, R[4])
            elif d <= 5.6:
                c.set(x, y, R[3])
            elif d <= 6.8:
                c.set(x, y, R[2])
    # spikes: cross for Heaven, diagonal prongs for Hell
    for d in range(5, 8):
        for dx, dy in (((1, 0), (-1, 0), (0, 1), (0, -1)) if ang else ((1, 1), (-1, 1), (1, -1), (-1, -1))):
            c.set(int(cx + 0.5 + dx * d * (1 if ang else 0.8)), int(cy + 0.5 + dy * d * (1 if ang else 0.8)), R[3])
    return c.image(R[0])


# ---------------------------------------------------------------- armor (recoloured templates)
def load_tpl(name):
    p = os.path.join(TPL, name)
    if not os.path.exists(p):
        sys.exit("Missing template %s - download it from tModLoader's ExampleMod (Content/Items/Armor)." % p)
    return Image.open(p).convert("RGBA")


def lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def recolour(tpl, base, acc, ang):
    R = ramp(base)
    H = GOLD if ang else IRON
    cols = sorted({tpl.getpixel((x, y))[:3] for x in range(tpl.width) for y in range(tpl.height) if tpl.getpixel((x, y))[3] > 0}, key=lum)
    # distribute template colours over: outline, shade, mid, light, pale, accent
    slots = [R[0], R[1], R[2], R[3], R[4], acc]
    n = len(cols)
    mapping = {}
    for k, col in enumerate(cols):
        idx = round(k * (len(slots) - 1) / max(1, n - 1))
        mapping[col] = slots[idx]
    out = tpl.copy()
    for x in range(out.width):
        for y in range(out.height):
            p = out.getpixel((x, y))
            if p[3] > 0:
                out.putpixel((x, y), mapping[p[:3]] + (p[3],))
    return out


def armor(i):
    name, base, acc, ang = ORES[i]
    R = ramp(base)
    # worn sheets
    for tpl, out in (("ExampleHelmet_Head.png", name + "Helmet_Head.png"),
                     ("ExampleBreastplate_Body.png", name + "Breastplate_Body.png"),
                     ("ExampleLeggings_Legs.png", name + "Leggings_Legs.png")):
        recolour(load_tpl(tpl), base, acc, ang).save(os.path.join(GEAR, out))
    # inventory icons
    for tpl, out in (("ExampleHelmet.png", name + "Helmet.png"),
                     ("ExampleBreastplate.png", name + "Breastplate.png"),
                     ("ExampleLeggings.png", name + "Leggings.png")):
        im = recolour(load_tpl(tpl), base, acc, ang)
        im.save(os.path.join(GEAR, out))


def main():
    for i, (name, *_rest) in enumerate(ORES):
        sword(i).save(os.path.join(GEAR, name + "Sword.png"))
        axe(i).save(os.path.join(GEAR, name + "Axe.png"))
        pickaxe(i).save(os.path.join(GEAR, name + "Pickaxe.png"))
        hammer(i).save(os.path.join(GEAR, name + "Hammer.png"))
        bow(i).save(os.path.join(GEAR, name + "Bow.png"))
        staff(i).save(os.path.join(GEAR, name + "Staff.png"))
        bolt(i).save(os.path.join(PROJ, name + "Bolt.png"))
        armor(i)
    print("done")


if __name__ == "__main__":
    main()

"""Draws the printed sides of the file objects (paper, photos, labels) as PNG files. Everything is drawn here."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H = 840, 1080


def fibers(img, amount=5, seed=0):
    r = np.random.default_rng(seed)
    a = np.asarray(img.convert("RGB")).astype(np.float32)
    h, w = a.shape[:2]
    n = np.asarray(Image.fromarray((r.random((h // 6, w // 6)) * 255).astype(np.uint8)).resize((w, h), 3)).astype(np.float32) / 255 - .5
    f = r.normal(0, .35, (h, w))
    return Image.fromarray(np.clip(a + ((n * 1.6 + f) * amount)[..., None], 0, 255).astype(np.uint8))


def lines(d, x0, y0, x1, n, step, col, r, thick=9, para=5):
    y = y0
    for i in range(n):
        end = x1 if (i + 1) % para else x0 + (x1 - x0) * r.uniform(.35, .75)
        x = x0
        while x < end - 14:                      # words of uneven length, so it reads as print and not as bars
            wd = r.uniform(26, 105)
            d.rounded_rectangle([x, y, min(x + wd, end), y + thick], 3, fill=col)
            x += wd + 13
        y += step + (step * .7 if (i + 1) % para == 0 else 0)
    return y


def sheet(bg, seed):
    im = Image.new("RGB", (W, H), bg)
    return im, ImageDraw.Draw(im), np.random.default_rng(seed)


def letter(path, bg, ink, head, seed):
    im, d, r = sheet(bg, seed)
    d.rounded_rectangle([90, 110, 470, 146], 5, fill=head)
    d.rounded_rectangle([90, 168, 330, 184], 4, fill=ink)
    lines(d, 90, 260, 750, 21, 31, ink, r)
    fibers(im, 5, seed).save(path)


def report(path, seed):
    im, d, r = sheet((243, 240, 231), seed)
    ink = (112, 116, 122)
    d.rounded_rectangle([90, 110, 560, 146], 5, fill=(52, 74, 96))
    lines(d, 90, 200, 750, 5, 31, ink, r)
    base = 720
    for i, v in enumerate([.35, .5, .42, .68, .6, .9]):
        x = 110 + i * 107
        d.rectangle([x, base - v * 300, x + 66, base], fill=(74, 122, 142) if i % 2 else (52, 74, 96))
    d.line([90, base, 750, base], fill=(70, 74, 80), width=5)
    lines(d, 90, 790, 750, 6, 31, ink, r)
    fibers(im, 5, seed).save(path)


def ledger(path, seed):
    im, d, r = sheet((238, 238, 224), seed)
    for y in range(180, 1010, 46):
        d.line([60, y, 780, y], fill=(150, 176, 186), width=3)
    for x in (60, 330, 480, 630, 780):
        d.line([x, 120, x, 1008], fill=(120, 140, 160), width=4)
    d.rectangle([60, 120, 780, 178], fill=(92, 116, 140))
    for j, y in enumerate(range(196, 1000, 46)):
        d.rounded_rectangle([76, y, 76 + r.uniform(90, 230), y + 13], 3, fill=(92, 96, 104))
        for x in (465, 615, 765):
            if r.random() < .85:
                d.rounded_rectangle([x - r.uniform(40, 105), y, x, y + 13], 3, fill=(92, 96, 104))
    fibers(im, 5, seed).save(path)


def blueprint(path, seed):
    im, d, r = sheet((34, 74, 122), seed)
    for i in range(0, W, 42):
        d.line([i, 0, i, H], fill=(48, 90, 138), width=2)
    for i in range(0, H, 42):
        d.line([0, i, W, i], fill=(48, 90, 138), width=2)
    c = (214, 228, 238)
    d.rectangle([50, 50, W - 50, H - 50], outline=c, width=4)
    d.rectangle([150, 330, 690, 800], outline=c, width=8)          # a garden shed, front view
    d.line([110, 340, 420, 130, 730, 340], fill=c, width=8, joint="curve")
    d.rectangle([330, 500, 510, 800], outline=c, width=6)
    d.line([330, 500, 510, 800], fill=c, width=3); d.line([510, 500, 330, 800], fill=c, width=3)
    d.ellipse([375, 235, 465, 325], outline=c, width=6)
    d.line([150, 870, 690, 870], fill=c, width=3)
    for x in (150, 690):
        d.line([x, 850, x, 890], fill=c, width=3)
    d.rectangle([530, 930, 790, 1030], outline=c, width=4)
    fibers(im, 7, seed).save(path)


def sky(w, h, top, bot):
    t = np.linspace(0, 1, h)[:, None, None]
    return np.repeat(np.array(top) * (1 - t) + np.array(bot) * t, w, 1).astype(np.float32)


def ridge(w, r, base, amp, rough):
    x = np.arange(w); y = np.zeros(w)
    for k in range(1, 9):
        y += np.sin(x / w * math.tau * k * rough + r.uniform(0, 9)) * amp / k ** 1.25
    return base + y


def photo(path, kind, seed):
    w, h = 1000, 720
    r = np.random.default_rng(seed)
    yy = np.arange(h)[:, None]
    if kind == "lake":
        a = sky(w, h, (96, 150, 196), (232, 222, 200))
        for i, (b, amp, c) in enumerate([(300, 70, (138, 156, 176)), (360, 50, (92, 116, 134)), (420, 22, (48, 74, 66))]):
            m = yy > ridge(w, r, b, amp, 1 + i)[None]
            a[m] = c
        a[450:] = a[450:0:-1][:h - 450] * .72 + np.array((20, 40, 54)) * .28
        a[450:] += r.normal(0, 1, (h - 450, 1, 1)) * 5
    elif kind == "beach":
        a = sky(w, h, (70, 142, 190), (206, 226, 228))
        a[330:470] = np.linspace((36, 112, 138), (112, 184, 180), 140)[:, None]
        edge = 470 + 18 * np.sin(np.arange(w) / 150) + 8 * np.sin(np.arange(w) / 47)
        a[yy > edge[None]] = (222, 200, 158)
        f = np.abs(yy - edge[None]) < 7
        a[f] = (246, 246, 240)
        a[470:] += r.normal(0, 4, (h - 470, w, 1))
    elif kind == "hills":
        a = sky(w, h, (214, 170, 120), (246, 226, 180))
        for i, (b, amp, c) in enumerate([(330, 40, (190, 160, 128)), (410, 46, (150, 146, 92)), (500, 40, (112, 124, 60)), (600, 34, (74, 92, 44))]):
            a[yy > ridge(w, r, b, amp, 1 + i * .4)[None]] = c
        a[330:] += r.normal(0, 3, (h - 330, w, 1))
    else:                                                          # night sky with a moon
        a = sky(w, h, (16, 24, 52), (92, 84, 124))
        for _ in range(260):
            x, y = r.integers(0, w), r.integers(0, 480); a[y:y + 2, x:x + 2] = 235
        X, Y = np.meshgrid(np.arange(w), np.arange(h))
        a[(X - 700) ** 2 + (Y - 190) ** 2 < 62 ** 2] = (240, 234, 212)
        a[yy > ridge(w, r, 520, 46, 1)[None]] = (24, 28, 44)
        a[yy > ridge(w, r, 610, 20, 3)[None]] = (10, 14, 20)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    out = Image.new("RGB", (w + 100, h + 100), (244, 242, 236)); out.paste(im, (50, 50))
    fibers(out, 2, seed).save(path)


def motif(path, kind, w, h, seed):
    """Photos drawn at double size and scaled down."""
    r = np.random.default_rng(seed); W2, H2 = w * 2, h * 2
    grad = lambda a, b: Image.fromarray(np.clip(sky(W2, H2, a, b), 0, 255).astype(np.uint8))
    if kind == "flower":                                           # a sunflower from close up
        im = grad((94, 140, 84), (52, 92, 50)); d = ImageDraw.Draw(im); cx, cy = W2 * .5, H2 * .48
        for _ in range(60):
            x, y, q = r.uniform(0, W2), r.uniform(0, H2), r.uniform(30, 120); g = r.uniform(.7, 1.3)
            d.ellipse([x - q, y - q, x + q, y + q], fill=(int(74 * g), int(118 * g), int(64 * g)))
        im = im.filter(ImageFilter.GaussianBlur(38)); d = ImageDraw.Draw(im)
        for ring, (l, c) in enumerate(((.42, (214, 150, 28)), (.36, (238, 184, 44)))):
            for k in range(21):
                a = math.tau * (k + ring * .5) / 21 + r.normal(0, .04); L = W2 * l * r.uniform(.92, 1.06); q = W2 * .042; g = r.uniform(.9, 1.06)
                pts = [(cx + L * u * math.cos(a) - q * v * math.sin(a), cy + L * u * math.sin(a) + q * v * math.cos(a)) for u, v in ((.2, -.7), (.5, -1.15), (.8, -.75), (1, 0), (.8, .75), (.5, 1.15), (.2, .7))]
                d.polygon(pts, fill=tuple(int(x * g) for x in c)); d.line([pts[0], pts[3]], fill=tuple(int(x * .86) for x in c), width=4)
        d.ellipse([cx - W2 * .15, cy - W2 * .15, cx + W2 * .15, cy + W2 * .15], fill=(66, 40, 22))
        for k in range(420):                                       # seeds in the sunflower's own spiral
            q = W2 * .145 * math.sqrt(k / 420); a = k * 2.39996; g = 44 + k // 9
            x, y = cx + q * math.cos(a), cy + q * math.sin(a); d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(g + 40, g + 8, g - 20))
    elif kind == "tree":                                           # one tree in autumn on a hill
        im = grad((150, 186, 206), (232, 226, 206)); d = ImageDraw.Draw(im)
        d.ellipse([-W2 * .6, H2 * .74, W2 * 1.5, H2 * 1.7], fill=(136, 140, 74)); x = W2 * .5
        d.polygon([(x - 26, H2 * .80), (x - 12, H2 * .5), (x + 12, H2 * .5), (x + 28, H2 * .80)], fill=(70, 50, 36))
        for k in range(5200):
            a, q = r.uniform(0, math.tau), math.sqrt(r.random()); px, py = x + q * W2 * .33 * math.cos(a), H2 * .40 + q * H2 * .245 * math.sin(a) * (1 - .15 * math.cos(a * 3))
            g = r.uniform(.72, 1.05) + .22 * (H2 * .40 - py) / (H2 * .25); s = r.uniform(6, 15); d.ellipse([px - s, py - s * .7, px + s, py + s * .7], fill=tuple(int(min(255, v * g)) for v in (196, 142, 48)))
        for k in range(500):
            px, py = x + r.normal(0, W2 * .17), H2 * r.uniform(.79, .93); d.ellipse([px - 8, py - 4, px + 8, py + 4], fill=(184, 138, 52))
    elif kind == "balloon":
        im = grad((92, 152, 200), (226, 226, 212)); d = ImageDraw.Draw(im); R0 = W2 * .27; cx, cy = W2 * .54, H2 * .36
        d.polygon([(0, H2 * .86), (W2 * .3, H2 * .80), (W2 * .62, H2 * .87), (W2, H2 * .81), (W2, H2), (0, H2)], fill=(84, 112, 92))
        prof = lambda t: math.sin(math.pi * min(t, .62) / 1.24) if t < .62 else 1 - ((t - .62) / .38) ** 1.7 * .80
        for i in range(260):
            t0 = i / 260; y = cy - R0 + t0 * R0 * 2.45; ww = R0 * prof(t0)
            for k in range(8):
                a0, a1 = -math.pi / 2 + math.pi * k / 8, -math.pi / 2 + math.pi * (k + 1) / 8; c = (238, 222, 178) if k % 2 else (44, 104, 128); g = .78 + .26 * math.cos((a0 + a1) / 2 + .6)
                d.rectangle([cx + ww * math.sin(a0), y, cx + ww * math.sin(a1), y + R0 * 2.45 / 260 + 1], fill=tuple(int(min(255, v * g)) for v in c))
        y = cy - R0 + R0 * 2.45; b = R0 * .15
        for sx in (-1, 1):
            d.line([cx + sx * R0 * .19, y, cx + sx * b, y + R0 * .28], fill=(70, 56, 44), width=4)
        d.rounded_rectangle([cx - b, y + R0 * .28, cx + b, y + R0 * .52], 8, fill=(126, 88, 52))
    elif kind == "boat":
        im = grad((172, 204, 218), (236, 230, 210)); d = ImageDraw.Draw(im); hz = H2 * .55
        d.polygon([(0, hz), (0, hz - 50), (W2 * .2, hz - 96), (W2 * .42, hz - 30), (W2 * .6, hz)], fill=(130, 152, 160)); d.rectangle([0, hz, W2, H2], fill=(52, 112, 136))
        for k in range(700):
            y = hz + (H2 - hz) * r.random() ** 1.4; q = 10 + (y - hz) * .12; x = r.uniform(0, W2); g = r.uniform(.8, 1.4); d.line([x - q, y, x + q, y], fill=tuple(int(v * g) for v in (58, 120, 142)), width=int(2 + (y - hz) / 90))
        x, y = W2 * .60, H2 * .70
        d.polygon([(x + 8, y - H2 * .55), (x + 8, y - 26), (x + W2 * .15, y - 26)], fill=(246, 242, 230)); d.polygon([(x - 8, y - H2 * .48), (x - 8, y - 26), (x - W2 * .11, y - 26)], fill=(222, 214, 194))
        d.rectangle([x - 5, y - H2 * .57, x + 5, y], fill=(96, 70, 48)); d.polygon([(x - W2 * .13, y - 14), (x + W2 * .17, y - 14), (x + W2 * .12, y + 44), (x - W2 * .09, y + 44)], fill=(34, 54, 78))
    else:                                                          # city by the river, blue hour
        im = grad((54, 78, 128), (226, 178, 136)); d = ImageDraw.Draw(im); hz = int(H2 * .70)
        for layer, c in enumerate(((116, 110, 136), (62, 66, 96), (30, 36, 58))):
            x = -20
            while x < W2:
                b = r.uniform(60, 150); t = hz - H2 * r.uniform(.12, .46 - layer * .08); d.rectangle([x, t, x + b, hz], fill=c)
                if layer:
                    for yy in range(int(t) + 16, hz - 12, 26):
                        for xx in range(int(x) + 12, int(x + b) - 14, 22):
                            if r.random() < .38:
                                d.rectangle([xx, yy, xx + 9, yy + 12], fill=(246, 208, 132))
                x += b + r.uniform(-4, 22)
        ref = im.crop((0, 2 * hz - H2, W2, hz)).transpose(Image.Transpose.FLIP_TOP_BOTTOM).filter(ImageFilter.GaussianBlur(9)); im.paste(Image.blend(ref, Image.new("RGB", ref.size, (30, 42, 72)), .35), (0, hz))
    im = im.resize((w, h), 1).filter(ImageFilter.GaussianBlur(.6)); m = round(min(w, h) * .065)
    out = Image.new("RGB", (w + 2 * m, h + 2 * m), (244, 242, 236)); out.paste(im, (m, m)); fibers(out, 3, seed).save(path)


def sleeve(path, a, b, c, seed):
    im = Image.new("RGB", (900, 900), a); d = ImageDraw.Draw(im)
    for i in range(7):
        d.ellipse([120 + i * 48, 210 + i * 48, 780 - i * 48, 870 - i * 48], fill=b if i % 2 == 0 else a)
    d.rectangle([0, 0, 900, 128], fill=c)
    im = fibers(im, 6, seed); im.save(path)


def label(path):
    im = Image.new("RGB", (512, 512), (214, 200, 160)); d = ImageDraw.Draw(im)
    d.pieslice([0, 0, 512, 512], 180, 360, fill=(46, 104, 120))
    d.ellipse([30, 30, 482, 482], outline=(236, 228, 204), width=6)
    for i, w in enumerate((190, 240, 150)):
        d.rounded_rectangle([256 - w / 2, 330 + i * 32, 256 + w / 2, 342 + i * 32], 4, fill=(80, 80, 76))
    fibers(im, 5, 3).save(path)


def main(out):
    os.makedirs(out, exist_ok=True)
    p = lambda n: os.path.join(out, n + ".png")
    letter(p("letter"), (245, 243, 236), (118, 120, 124), (66, 70, 78), 1)
    letter(p("letter2"), (240, 236, 222), (104, 110, 124), (54, 84, 112), 2)
    letter(p("runaway"), (206, 44, 0), (250, 196, 146), (255, 240, 222), 4)
    report(p("report"), 5); ledger(p("ledger"), 6); blueprint(p("blueprint"), 7)
    photo(p("lake"), "lake", 11); photo(p("beach"), "beach", 12); photo(p("hills"), "hills", 14); photo(p("night"), "night", 13)
    for k, w, h in (("flower", 800, 800), ("tree", 700, 960), ("balloon", 700, 950), ("boat", 1000, 690), ("city", 1040, 670)):
        motif(p(k), k, w, h, 30 + w % 7)
    sleeve(p("sleeve1"), (36, 92, 104), (226, 206, 158), (24, 62, 74), 1)
    sleeve(p("sleeve2"), (222, 212, 188), (74, 82, 112), (74, 82, 112), 2)
    label(p("label"))


if __name__ == "__main__":
    main(sys.argv[1])

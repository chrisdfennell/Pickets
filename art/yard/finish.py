"""finish.py <work folder> <site/yard folder> [picture ...]: turns the rendered PNG files into the WebP files of the website."""
import io, os, sys
import numpy as np
from PIL import Image, ImageFilter

work, site, only = sys.argv[1], sys.argv[2], sys.argv[3:]


def calm(im):
    """Takes the last bit of sharpness out of the double-size grass: a third fewer bytes, no difference on a screen."""
    return Image.blend(im, im.filter(ImageFilter.GaussianBlur(1.0)), .6)


def both(im, name, big, small):
    """name-2880 for sharp screens and name-1440 at half the size."""
    save(calm(im), name + "-2880", big); save(im.resize((im.width // 2, im.height // 2), 1), name + "-1440", small)


def save(im, name, limit, top=88, low=34):
    def pack(q, m):
        b = io.BytesIO(); im.save(b, "WEBP", quality=q, method=m, alpha_quality=80); return b
    a, z = low, top                                         # best quality that stays under the limit (kB)
    while a < z:
        q = (a + z + 1) // 2; a, z = (q, z) if pack(q, 4).tell() <= limit * 1000 else (a, q - 1)
    q = a; b = pack(q, 6)
    os.makedirs(site, exist_ok=True); open(os.path.join(site, name + ".webp"), "wb").write(b.getvalue())
    print(f"{name}.webp {im.width}x{im.height} q{q} {b.tell() / 1000:.0f} kB")


def clumps(w, h, seed=1):
    """Noise as fine as tufts of grass, -1..1, so that a fade looks like blades and not like fog."""
    r = np.random.default_rng(seed); up = lambda k: np.asarray(Image.fromarray(r.random((h // k + 2, w // k + 2)).astype(np.float32)).resize((w, h), 3))
    return (up(9) * .6 + up(28) * .4) * 2 - 1


def soft(v):
    v = np.clip(v, 0, 1); return v * v * (3 - 2 * v)


def fade(im, bottom=0, left=0, right=0):
    w, h = im.size; X, Y = np.meshgrid(np.arange(w), np.arange(h)); a = np.ones((h, w))
    for size, d in ((bottom, h - 1 - Y), (left, X), (right, w - 1 - X)):
        if size:
            a = a * soft(d / size * 1.5 - .25 + clumps(w, h) * .22 * np.clip(d / size * 4, 0, 1))
    out = im.convert("RGBA"); out.putalpha(Image.fromarray((a * 255).astype(np.uint8))); return out


def track(im, kind):
    """Keeps the track and a hand's width of grass beside it."""
    s = im.width; X, Y = np.meshgrid(np.arange(s) - s / 2 + .5, np.arange(s) - s / 2 + .5); h = s / 2
    d = np.abs(X)
    if kind in ("left", "right"):
        d = np.abs(np.hypot(X - (h if kind == "right" else -h), Y + h) - h)
    if kind == "start":
        d = np.where(Y < -8, np.hypot(X, Y + 8), d)
    if kind == "end":
        d = np.where(Y > 8, np.hypot(X, Y - 8), d)
    half = .105 * s / 640 * 391; n = clumps(s, s) * 7; a = soft((half * 1.5 - d + n) / (half * .85)) * .86
    low = np.asarray(Image.fromarray(d.astype(np.float32)))                   # the bed lies lower: darker, darkest under the edge on the sunny (left) side
    gy, gx = np.gradient(d); side = np.where(np.abs(gx) + np.abs(gy) > 0, -gx * .9 - gy * -.35, 0)
    bed = soft((half + n * .6 - low) / (half * .35)); rim = np.exp(-((low + n * .5 - half * .86) / (half * .24)) ** 2)
    k = 1 - .13 * bed - .24 * rim * np.clip(side, 0, 1) + .16 * rim * np.clip(-side, 0, 1)
    out = Image.fromarray(np.clip(np.asarray(im.convert("RGB")) * k[..., None], 0, 255).astype(np.uint8)).convert("RGBA")
    out.putalpha(Image.fromarray((a * 255).astype(np.uint8))); return out


def shadow(im, r=1.2):
    """Loose pieces: the shadow a little lighter, and its faint outer haze gone before the edge of the picture."""
    px = np.array(im); w, h = im.size; X, Y = np.meshgrid(np.arange(w), np.arange(h)); d = np.minimum(np.minimum(X, w - 1 - X), np.minimum(Y, h - 1 - Y)); a = px[..., 3].astype(float)
    dark = np.clip(1 - (px[..., :3].max(2).astype(float) - 6) / 10, 0, 1); k = .88 * soft(d / (min(w, h) * .13)) * np.clip((a - 3) / 12, 0, 1)
    low = lambda v: np.asarray(Image.fromarray(v.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(float)
    a = np.where(dark > .5, low(a * dark) * 255 / np.maximum(low(dark * 255), 12), a)          # smooth shadows: a noisy one costs more bytes than the fence
    px[..., 3] = (np.round(a * (1 - dark + dark * k) / 3) * 3).clip(0, 255).astype(np.uint8); px[dark > .5, :3] = 0; return Image.fromarray(px)


def src(n):
    p = os.path.join(work, n + ".png")
    return Image.open(p) if os.path.exists(p) and (not only or any(n.startswith(o) for o in only)) else None


for t in ("day", "dusk"):
    if im := src("hero-" + t):
        im = im.convert("RGB").resize((5120, 1920), 1); hero = im.crop((1120, 0, 4000, 1500)); mid = im.crop((1120, 1500, 4000, 1920))
        both(hero, f"hero-{t}", 600, 220)
        both(fade(mid, bottom=380), f"hero-foot-{t}", 260, 95)                                      # goes right below the hero
        for name, box in (("left", (0, 0, 1120, 1920)), ("right", (4000, 0, 5120, 1920))):      # beside hero and foot
            save(calm(fade(im.crop(box), bottom=380, **{name: 620})), f"hero-{name}-{t}", 420)
    if im := src("ground-" + t):
        m = (im.width - 2048) // 2; both(im.convert("RGB").crop((m, m, m + 2048, m + 2048)), "ground-" + t, 640, 280)
    for k in ("straight", "left", "right", "start", "end"):
        if im := src(f"track-{k}-{t}"):
            save(track(im, k), f"track-{k}-{t}", 60)
    if im := src("clapboard-" + t):
        save(im.convert("RGB"), "clapboard-" + t, 260)
    if im := src("grass-edge-" + t):
        save(im, "grass-edge-" + t, 130)
    if im := src("hero-phone-" + t):
        save(im.resize((1000, 1100), 1), "hero-phone-" + t, 260)
    if im := src("wallpaper-" + t):
        save(im.resize((2560, 1440), 1), "wallpaper-" + t, 900)
    if im := src("fence-run-" + t):
        save(im, "fence-run-" + t, 190)
    for n, lim in (("pen-music", 200), ("pen-parcels", 200), ("pen-notes", 200), ("pen-photos", 200), ("pen-long", 420), ("pen-long-front", 190), ("fence-corner", 170), ("gate-open", 150), ("loose-paper", 45), ("loose-folder", 45), ("hose", 90), ("gloves", 60), ("clothesline", 260)):
        if im := src(f"{n}-{t}"):
            im = shadow(im, 1.2 if t == "day" else 5)
            a = np.asarray(im.getchannel("A")); e = max(a[0].max(), a[-1].max(), a[:, 0].max(), a[:, -1].max())
            print("   edge alpha", e, "MUST BE 0" if e > 9 else ""); save(im, f"{n}-{t}", lim)
for i in range(1, 5):
    for t in ("day", "dusk"):
        if im := src(f"runaway-{i}-{t}"):
            im = shadow(im, 1.2 if t == "day" else 5); a = np.asarray(im.getchannel("A")); e = max(a[0].max(), a[-1].max(), a[:, 0].max(), a[:, -1].max()); assert e < 10, f"runaway-{i} is cut off"
            save(im, f"runaway-{i}" + ("" if t == "day" else "-dusk"), 170, 90)

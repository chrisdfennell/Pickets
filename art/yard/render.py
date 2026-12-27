"""blender -b --factory-startup --python render.py -- <shot> <day|dusk> <percent> <samples> <out.png> <textures folder>"""
import functools
import bpy, json, math, os, sys, time
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yard as Y
from yard import T, lay

print = functools.partial(print, flush=True)
shot, when, pct, spp, out, Y.TEX = sys.argv[sys.argv.index("--") + 1:][:6]
pct, spp = int(pct), int(spp); t0 = time.time()
Y.RUN_GLOW = 0 if when == "day" else .52 if shot.startswith("runaway") else .40
Y.RUN_BLUE = .042 if shot in ("runaway-1", "runaway-3", "runaway-4") else .0      # upright or in warm light: less of the sky's blue reaches those
Y.reset(); sc = bpy.context.scene; DAY = when == "day"; signs = []; marks = {}; size = (1000, 1000); r = np.random.default_rng(11)


# The endless ground: parallel view, as steep and as large as the hero's lawn is just below its bottom edge.
PPM, STEEP, FOOT = 391., 65, 420                               # pixels per meter (hero at 2880 px), camera pitch, extra hero rows
GPX, PAD = 2048, 32; GW = GPX / PPM; GH = GPX / (PPM * math.sin(math.radians(STEEP)))
TILT = math.degrees(math.atan(GW / 3 / GH))                    # three pairs of stripes across, one pair sideways per height: repeats both ways
GX, GY = -.02, -3.04                                           # what the tile's top centre shows: the hero's point at row 1750


def fill(e, rows, x0, y0, dx, dy, flat):
    """Neat rows of files inside a pen; rows[0] is the back row."""
    for j, row in enumerate(rows):
        for i, k in enumerate(row):
            if k:
                flat.append(lay(k, x0 + i * dx + r.normal(0, .006), y0 - j * dy + r.normal(0, .006), r.normal(0, 1.1), r=r, base=e.matrix_world))


def hero():
    global size
    size = (2880, 1500); flat, edges = [], []
    a, s, g = Y.pen(-.12, .50, 1.98, 1.96, 1.6, (1.36, 1.98), 26, .70, 1.02); signs.append(s); edges += g
    fill(a, [["letter", "report", "ledger", "letter2"], ["blueprint", "letter2", "letter", "report"], ["ledger", "letter", "notebook", "letter2"]], .29, 1.64, .465, .53, flat)
    b, s, g = Y.pen(2.20, .58, 1.98, 1.96, -1.6, (0, .62), 0, 1.30, 1.02); signs.append(s); edges += g
    fill(b, [["lake", "balloon", "hills"], ["city", "beach", "flower"], ["tree", "night", "boat"]], .42, 1.64, .575, .53, flat)
    c, s, g = Y.pen(1.22, -2.06, 2.10, 1.62, -1.0, (1.48, 2.10), 0, .75, 1.04); signs.append(s); edges += g
    fill(c, [["manila", "slate", "manila"], ["sage", "kraft", "teal"]], .40, 1.27, .65, .56, flat)
    for k, x, y, rz, tl in (("letter", -.62, -.58, 28, (2, -3)), ("manila", .30, -.36, -17, (0, 2)), ("beach", .50, -1.34, 34, (-2, 0)),
                            ("runaway", -1.45, -1.36, -24, (3, 2)), ("disc", -.42, -1.72, 0, (3, -2)), ("letter2", 1.02, .10, -38, (0, 3)), ("parcel", 2.56, .17, 20, (0, 0)),
                            ("night", 3.12, .13, -14, (2, 0)), ("ledger", -2.55, -1.92, 47, (-2, 2))):
        flat.append(lay(k, x, y, rz, tilt=tl, r=r))
    Y.lantern(1.99, .34, .82, not DAY, 190)
    Y.lawn((-9.6, 9.6, -4.4, 5.4), flat=flat, edges=edges, calm=lambda P: np.clip((-P[:, 0] - .2) / .8, 0, 1), stripe=GW / 6 * math.cos(math.radians(TILT)), stripe_dir=-TILT)
    Y.light(when, el=33); c = Y.camera((-.02, .16, 0), 53, 8.75).data
    # The same camera, but with 1120 px more on each side and FOOT px more below; finish.py cuts the 2880 x 1500 hero out of it.
    size = (5120, 1500 + FOOT); c.sensor_width = 36 * 5120 / 2880; c.shift_y = -FOOT / 2 / 5120


def phone():
    global size
    size = (1000, 1100); flat, edges = [], []
    a, s, g = Y.pen(-1.12, -1.16, 2.10, 1.50, 1.4, (1.48, 2.10), 0, .75, 1.04, lamp=(None if DAY else 110), lamp_at=1); signs.append(s); edges += g
    fill(a, [["letter", "report", "letter2", "ledger"], ["blueprint", "letter2", "report", "letter"]], .31, 1.16, .495, .54, flat)
    for k, x, y, rz in (("runaway", -.86, -1.50, -58), ("beach", -.02, -1.50, 9), ("manila", .84, -1.51, -13)):
        flat.append(lay(k, x, y, rz, tilt=(2, 2), r=r))
    Y.lawn((-3, 3, -3.2, 5.2), flat=flat, edges=edges, calm=lambda P: np.clip((P[:, 1] - .5) / .5, 0, 1), stripe=.8, stripe_dir=-14)
    Y.light(when, el=33); Y.camera((0, .10, 0), 53, 3.45, 58)


def wallpaper():
    global size
    size = (2560, 1440)
    Y.lawn((-3.2, 3.2, -2.2, 2.8), density=950, height=.036, flowers=0, stripe=1.05, stripe_dir=-14, stripe_depth=.5, calm=lambda P: np.full(len(P), .35))
    if DAY:
        Y.world((.50, .58, .72), (.85, .85, .80), 1.9); Y.sun(205, 55, 2.6, (1, .88, .70), 25)      # thin high cloud: hardly any shadow
    else:
        Y.world((.10, .15, .36), (.30, .33, .50), 1.6); Y.sun(140, 60, .3, (.5, .62, 1), 40)
    Y.camera((0, 0, 0), 66, 4.6)


def island(cx, cy, rx, ry, seed=1):
    def k(P):
        a = np.arctan2((P[:, 1] - cy) / ry, (P[:, 0] - cx) / rx); q = np.hypot((P[:, 0] - cx) / rx, (P[:, 1] - cy) / ry)
        return q < 1 + .10 * np.sin(a * 3 + seed) + .07 * np.sin(a * 7 + seed * 2) + np.random.default_rng(seed).normal(0, .06, len(P))
    return k


def flat_camera(cx, cy, w, h):
    """Parallel view of the lawn, w x h pixels around cx, cy."""
    global size
    size = (w, h); Y.camera((cx, cy, 0), STEEP, 8, ortho=max(w, h) / PPM)


def near_camera(cx, cy, w, h, dist=6.5, pitch=58, zoom=1):
    """The hero's kind of view for one piece: real perspective, but the scale in its middle is that of the ground."""
    global size
    size = (w, h); wide = max(w, h) / PPM / zoom; Y.camera((cx, cy, 0), pitch, wide, dist * 36 / wide)
    if h > w:
        sc.camera.data.sensor_fit = "VERTICAL"; sc.camera.data.sensor_height = 36


def ground():
    Y.LOOP, Y.LOOP_Y = GW, GH
    Y.lawn((GX - GW / 2, GX + GW / 2, GY - GH, GY), density=960, stripe=GW / 6 * math.cos(math.radians(TILT)), stripe_dir=-TILT, flowers=0, period=GW)
    Y.light(when, el=33); flat_camera(GX, GY - GH / 2, GPX + 2 * PAD, GPX + 2 * PAD)


def track(kind):
    """640 x 640 px of lawn with a dragged track. It enters at the top centre; the bends leave at the left or right centre.
    finish.py cuts the lawn around it away. half = half the width of the track in meters."""
    S = 640; h = S / PPM / 2; sy = math.sin(math.radians(STEEP)); half = .105; rr = np.random.default_rng(4)
    def path(P):
        x, y = P[:, 0], P[:, 1] * sy; w = Y.vnoise(P, 9, 31) * .03 - .015
        if kind in ("left", "right"):
            q = -1 if kind == "left" else 1; dx, dy = x - q * h, y - h; d = np.abs(np.hypot(dx, dy) - h); ang = np.arctan2(dy, dx) + (math.pi / 2 if q > 0 else -math.pi / 2)
        else:
            d = np.abs(x); ang = np.full(len(P), -math.pi / 2)
            if kind == "start":
                d = np.where(y > .02, np.hypot(x, y - .02), d)
            if kind == "end":
                d = np.where(y < -.02, np.hypot(x, y + .02), d)
        return np.clip((half - d + w) / .035, 0, 1), ang
    Y.EVEN = True
    Y.lawn((-1.6, 1.6, -1.8, 1.8), density=900, stripe=0, flowers=0, track=path)
    Y.light(when, el=33); flat_camera(0, 0, S, S)


def clapboard():
    """White board wall, straight from the front: 16 courses, repeats in both directions."""
    global size
    Y.TWIN = True; ex, n, w = .13, 16, 2.56; size = (2048, 1664)
    for j in range(n):
        cuts = sorted(r.uniform(0, w, 2)) if j % 3 else [r.uniform(0, w)]
        if len(cuts) == 2 and cuts[1] - cuts[0] < .7:
            cuts = cuts[:1]
        for i, a in enumerate(cuts):
            b = cuts[i + 1] if i + 1 < len(cuts) else cuts[0] + w; k = r.random(); dz = r.normal(0, .0006); me = Y.board(.150, .012, b - a - .0011, .0022)
            for u in (-1, 0, 1):
                for v in (-n, 0, n):
                    if -2 < j + v < n + 2:
                        o = Y.obj("clap", me, Y.paint(True), T(u * w - w / 2 + a, 0, 2 + (j + v) * ex + dz, rx=-5.2) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
                        o.color = (k, k, k, 1)
    if DAY:
        Y.world((.42, .55, .80), (.85, .86, .84), .95); Y.sun(238, 40, 2.5, (1, .88, .70), 8)
    else:
        Y.world((.16, .22, .46), (.38, .42, .62), 1.25); Y.sun(238, 28, .55, (1, .62, .32), 20)
    Y.camera((0, 0, 2 + (n * ex) / 2 - .065), 0, 8, ortho=w)


def along(P, p, q):
    """Distance of the points from the line p - q."""
    p = np.array(p[:2]); d = np.array(q[:2]) - p; t = np.clip(((P[:, :2] - p) @ d) / (d @ d), 0, 1); return np.linalg.norm(P[:, :2] - (p + t[:, None] * d), axis=1)


# Small pens with different contents: gate, how far the gate is open, rows from back to front, x and y of the first one, steps
PENS = {
    "pen-music": ((1.40, 2.04), 0, [["record1", "reel", "record2"], ["reel", "disc", "disc"]], .38, 1.20, .645, .56),
    "pen-parcels": ((0, .64), 24, [["parcel", "parcel", "parcel"], ["parcel", "parcel", "parcel"]], .38, 1.18, .64, .54),
    "pen-notes": ((.70, 1.34), 0, [["notebook", "blueprint", "notebook", "blueprint"], ["ledger", "notebook", "report", "notebook"]], .31, 1.20, .475, .56),
    "pen-photos": ((1.40, 2.04), -38, [["flower", "boat", "balloon"], ["city", "tree", "beach"]], .40, 1.20, .62, .56),
}


def loose(what):
    """One piece of the yard on a transparent background, with its shadow; same view and scale as the ground."""
    sc.render.film_transparent = True; flat, edges, near = [], [], None; box = 1.5; post_r = np.random.default_rng(3)
    if what in ("pen-long", "pen-long-front"):
        w, d = 5.6, 3.3; e = bpy.data.objects.new("pen", None); Y.COL.objects.link(e)
        if what == "pen-long":
            e, s, edges = Y.pen(-w / 2, -d / 2, w, d, 0, (w - .72, w), 0, r=post_r)
            for x in (w / 3, 2 * w / 3):
                Y.post(x - w / 2, d / 2, r=post_r)
        else:                                               # only the front side: lies over a window, so that the window is inside the pen
            Y.pen(-w / 2, -d / 2, w, d, 0, (w - .72, w), 0, r=post_r, front_only=True); edges = [((-w / 2, -d / 2), (w / 2, -d / 2))]
        near_camera(.30, .14, 2960, 1680, 9.5)
        marks.update(INNER_BACK_LEFT=(-w / 2 + .06, d / 2 - .05, 0), INNER_BACK_RIGHT=(w / 2 - .06, d / 2 - .05, 0), INNER_FRONT_LEFT=(-w / 2 + .06, -d / 2 + .05, 0), INNER_FRONT_RIGHT=(w / 2 - .06, -d / 2 + .05, 0))
    if what == "runaway-1":                                  # peeking through the gap that a loose picket leaves
        Y.post(-.44, 0, r=post_r); Y.post(.44, 0, r=post_r); edges = [((-.47, 0), (.47, 0)), ((-.20, .03), (.13, .03))]
        for z in (.135, .375):
            Y.rail((-.40, 0), (.40, 0), z)
        for i, x in enumerate((-.345, -.232, -.119, .150, .238, .346)):
            M = T(x, -.013 - Y.PT / 2 - (.006 if i == 3 else 0), .375, 0, 15 if i == 3 else r.normal(0, .7), 0) @ T(z=-.347)      # it hangs on its upper nails
            Y.obj("picket", Y.picket(r), Y.paint(), M); Y.nails(M, (.107, .347), None)
        lay("runaway", 0, 0, 0, 0, r=r, base=T(-.045, .185, .200) @ T(rx=54) @ T(rz=-5)); near_camera(.37, .06, 1600, 900, 5, 46, 2)
    if what == "runaway-2":
        flat.append(lay("runaway", 0, 0, -16, tilt=(3, -3), r=r)); near_camera(.04, 0, 600, 640, 5, 58, 2)
    if what == "runaway-3":                                  # leaning on a post
        Y.post(.06, .0, .60, r=post_r); edges = [((.0, 0), (.12, 0)), ((-.20, -.215), (.13, -.255))]
        lay("runaway", 0, 0, 0, 0, r=r, base=T(-.035, -.150, .222) @ T(rz=-7) @ T(rx=67) @ T(rz=5)); near_camera(.26, .0, 1120, 860, 5, 46, 2)
    if what == "runaway-4":                                  # home again, gate closed
        e, _, edges = Y.pen(-.46, -.42, .92, .84, -4, (0, .60), 0, None, r=post_r); flat.append(lay("runaway", .03, .05, -5, r=r)); near_camera(.35, .10, 1740, 1140, 5, 58, 2)
    if what in PENS:
        e, _, edges = Y.pen(-1.02, -.80, 2.04, 1.56, 0, PENS[what][0], PENS[what][1], r=post_r); fill(e, *PENS[what][2:], flat); near_camera(.30, .10, 1340, 920)
    if what == "fence-corner":
        Y.post(0, 0, r=post_r); Y.post(-1.25, 0, r=post_r); Y.post(0, 1.05, r=post_r)
        Y.run((-1.21, 0), (-.04, 0), r=post_r, front=True); Y.run((0, .04), (0, 1.01), r=post_r); edges = [((-1.25, 0), (0, 0)), ((0, 0), (0, 1.05))]; near_camera(-.24, .58, 1220, 900)
    if what == "gate-open":
        for x in (-.86, -.36, .36, .86):
            Y.post(x, 0, r=post_r)
        for a, b in ((-.82, -.40), (.40, .82)):
            Y.run((a, 0), (b, 0), r=post_r, front=True)
        Y.gate((-.319, 0), (.319, 0), 68, None, post_r); edges = [((-.9, 0), (-.34, 0)), ((.34, 0), (.9, 0))]; near_camera(.34, .06, 1320, 800)
    if what in ("loose-paper", "loose-folder"):
        flat.append(lay("letter" if what == "loose-paper" else "manila", 0, 0, 17 if what == "loose-paper" else -12, tilt=(2, -2), r=r)); flat_camera(0, 0, 420, 420)
    if what == "hose":
        Y.hose(); near = lambda P: np.zeros(len(P), bool); flat_camera(-.06, -.16, 700, 820)
    if what == "gloves":
        Y.glove(T(-.060, .012, .020, 0, 2, 38), 1, 2); Y.glove(T(.052, -.018, .045, 4, -7, -21), -1, 5); near = lambda P: np.zeros(len(P), bool); flat_camera(0, 0, 420, 400)
        sc.camera.data.ortho_scale = 420 / PPM / 1.35; print("SCALE 1.35")           # gloves a little larger than life, like the files
    X = 3.6
    if flat:                                                # blades that lean over the edges of what lies there
        def edge(P, M, hx, hy):
            L = (np.column_stack([P[:, :2], np.zeros(len(P)), np.ones(len(P))]) @ np.array(M.inverted()).T)[:, :2]; q = np.maximum(np.abs(L[:, 0]) - hx, np.abs(L[:, 1]) - hy)
            return (q > -.02) & (q < .012)
        def near(P):
            m = np.any([edge(P, *f) for f in flat], axis=0)
            for p, q in edges:
                m |= along(P, p, q) < .045
            return m
        X = 1.5
    elif near is None:
        def near(P):
            m = np.zeros(len(P), bool)
            for p, q in edges:
                m |= along(P, p, q) < .045
            return m
    if what not in ("hose", "gloves"):
        Y.lawn((-X, X, -min(X, 2.4), min(X, 2.4)), density=900, stripe=0, flowers=0, flat=flat, edges=edges, keep=near, soil_plane=False)
    me = bpy.data.meshes.new("catch"); me.from_pydata([(-9, -9, .012), (9, -9, .012), (9, 9, .012), (-9, 9, .012)], [], [(0, 1, 2, 3)]); o = Y.obj("catch", me, Y.plain((.1, .15, .03), 1.)); o.is_shadow_catcher = True
    Y.light(when, el=33)
    if not DAY and what.startswith(("pen", "fence", "gate", "runaway-1", "runaway-3", "runaway-4")):
        Y.sun(238, 9, .55, (1, .55, .22), 5)                # the last warm light from the porch on the pickets


def clothesline():
    """A white bed sheet pegged to a line, straight from the front. Its flat middle is 16:9."""
    global size
    sc.render.film_transparent = True; size = (2720, 1500); PX = 560.; W2, H2 = 1.70, 2.02; top = 2.26; px = 1.93
    for x in (-px, px):
        Y.post(x, 0, 2.42, .085, r=r)
    bulbs = lambda x: 2.40 - .11 * (1 - (x / px) ** 2) + .045                       # a string of garden lights above the sheet
    Y.tube([(x, .0, bulbs(x)) for x in np.linspace(-px, px, 40)], .0035, Y.plain((.03, .035, .03), .6))
    for x in np.linspace(-px, px, 12)[1:-1]:
        Y.obj("socket", Y.prism(Y.circle(.011, 16), .030, .002), Y.plain((.03, .035, .03), .5), T(x, 0, bulbs(x) - .030)); bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=.021, location=(x, 0, bulbs(x) - .047))
        b = bpy.context.object; b.scale.z = 1.18; b.data.shade_smooth(); b.data.materials.append(Y.pane(not DAY, 3.2))
    sag = lambda x: top + .075 * (abs(x) / px) ** 2 - .012
    Y.tube([(x, 0, sag(x) + .010) for x in np.linspace(-px, px, 40)], .0042, Y.plain((.72, .69, .60), .9))
    nx, ny = 420, 240; pegs = np.linspace(-W2, W2, 8) * .985; gap = pegs[1] - pegs[0]
    def cloth(u, v):
        """The hanging sheet: swags between the pegs, creases that run down from each peg, soft folds, rolled sides."""
        x = -W2 + 2 * W2 * u; q = (x - pegs[0]) / gap; near = abs(q - round(q)) * 2; side = max(0, (abs(u - .5) * 2 - .86) / .14)
        drop = .034 * near ** 1.7 * (1 - v) ** 3; f = .020 * (1 - v) ** 3.2 * math.cos(q * math.tau) + .007 * (1 - v) ** 2 * math.sin(q * math.tau * 3 + v * 6)
        f += .013 * math.sin(u * 21 + v * 2.2 + .8 * math.sin(v * 3)) * (.35 + .65 * v) + .005 * math.sin(u * 53 - v * 3.5) * (.3 + v) + .030 * side * math.sin(u * 95 + v * 2.5)
        hem = .020 * v * math.sin(u * 5.1 + .6) + .007 * v ** 4 * math.sin(u * 40)
        return x * (1 - .012 * math.sin(v * math.pi)) + .008 * math.sin(v * 5 + 1) * (u - .5), f - .012, sag(x) + .008 - drop - v * (H2 + hem)
    V = [cloth(i / nx, j / ny) for j in range(ny + 1) for i in range(nx + 1)]
    F = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]
    me = bpy.data.meshes.new("sheet"); me.from_pydata(V, [], F); me.shade_smooth(); Y.obj("sheet", me, Y.linen())
    row = lambda v, d: [tuple(np.array(cloth(u, v)) + (0, d, 0)) for u in np.linspace(.004, .996, 200)]
    col = lambda u, d: [tuple(np.array(cloth(u, v)) + (0, d, 0)) for v in np.linspace(.004, .996, 160)]
    thread = Y.plain((.60, .60, .58), .9)
    for v, w in ((.022, .0010), (.966, .0010)):             # stitched hems all around, the edge itself a little thicker
        Y.tube(row(v, -.0006), w, thread)
    for v in (.003, .998):
        Y.tube(row(v, 0), .0032, Y.linen())
    for u, c in ((.008, .0010), (.992, .0010)):
        Y.tube(col(u, -.0006), c, thread)
    for x in pegs:
        for s in (-1, 1):
            Y.obj("peg", Y.board(.013, .008, .085, .002), Y.cedar((.62, .45, .28), (.46, .31, .18)), T(x, -.010 * s - .010, sag(x) - .045, rx=5 * s, ry=r.normal(0, 2.5)))
        Y.tube([(x - .008, -.022, sag(x) + .012), (x, -.026, sag(x) + .012), (x + .008, -.022, sag(x) + .012)], .0018, Y.plain((.5, .5, .5), .3, 1.))
    Y.lawn((-2.35, 2.35, -.4, .4), density=1100, height=.06, stripe=0, flowers=1.2, soil_plane=False, stripe_depth=0, edges=[((-px, 0), (-px + .02, 0)), ((px, 0), (px + .02, 0))], keep=island(0, 0, 1.95, .24, 2))
    if DAY:
        Y.light(when, az=225, el=33)
    else:
        Y.world((.050, .105, .34), (.20, .25, .50), 1.15)                          # the yard's evening, and a projector somewhere behind the viewer
        L = bpy.data.lights.new("projector", "SPOT"); L.energy = 1500; L.color = (1, .80, .54); L.spot_size = math.radians(39); L.spot_blend = .35; L.shadow_soft_size = .06
        o = bpy.data.objects.new("projector", L); Y.COL.objects.link(o); o.location = (2.6, -6.2, 1.0); o.rotation_euler = (Vector((0, 0, 1.24)) - o.location).to_track_quat('-Z', 'Y').to_euler()
    Y.camera((0, 0, 1.22), 5, 8, ortho=size[0] / PX); fw = 2 * W2 * .90; fh = fw * 9 / 16; cz = top - .10 - fh / 2 - .04
    print("FLAT 16:9 percent left top width height", round(50 - fw / 2 * PX / 27.2, 2), round(50 - (cz + fh / 2 - 1.22) * PX / 15, 2), round(fw * PX / 27.2, 2), round(fh * PX / 15, 2))


def grass_edge():
    """A strip of longer grass that hides the line where a wall or window meets the lawn; repeats sideways."""
    global size
    sc.render.film_transparent = True; w = GPX / PPM; size = (GPX, 220); Y.LOOP = w
    Y.lawn((-w / 2, w / 2, -.10, .02), density=1500, height=.085, stripe=0, soil_plane=False, flowers=0, period=w, lean=.2, stripe_depth=0)
    Y.light(when, el=33); Y.camera((0, -.04, .19), 28, 8, ortho=w)


def fence_run():
    """One period of a straight fence. Everything is repeated on both sides, so the picture tiles."""
    global size
    n = 18; per = n * Y.PITCH; ppm = 1000; size = (round(per * ppm / 4) * 4, 640); sc.render.film_transparent = True
    edges = [((-9, 0), (9, 0))]; q = [(r.normal(0, .0016), r.normal(0, .003), r.normal(0, .55), Y.picket(r)) for _ in range(n)]
    for k in (-1, 0, 1):
        for i, (dx, dz, ry, me) in enumerate(q):
            M = T(k * per - per / 2 + (i + .5) * Y.PITCH + dx, -.013 - Y.PT / 2, .028 + dz, 0, ry, 0)
            Y.obj("picket", me, Y.paint(), M); Y.nails(M, (.107, .347), None)
        for z in (.135, .375):                      # rails butt together where the picture repeats
            Y.rail((k * per - per / 2 + .0006, 0), (k * per + per / 2 - .0006, 0), z)
    Y.LOOP = per
    Y.lawn((-per / 2, per / 2, -.16, .22), edges=edges, stripe=0, soil_plane=False, density=1000, flowers=0, period=per)
    Y.light(when, az=222, el=38); Y.camera((0, 0, .262), 7, 6, ortho=per)
    if not DAY:
        L = bpy.data.lights.new("porch", "AREA"); L.energy = 26; L.color = (1, .55, .22); L.shape = "RECTANGLE"; L.size = per * 9; L.size_y = .3
        o = bpy.data.objects.new("porch", L); Y.COL.objects.link(o); o.location = (0, -1.8, 1.1); o.rotation_euler = (math.radians(62), 0, 0)


t = {"hero": hero, "hero-phone": phone, "wallpaper": wallpaper, "fence-run": fence_run, "ground": ground, "clapboard": clapboard, "grass-edge": grass_edge, "clothesline": clothesline,
     **{k: functools.partial(loose, k) for k in (*PENS, "pen-long", "pen-long-front", "fence-corner", "gate-open", "loose-paper", "loose-folder", "hose", "gloves")}}
track(shot[6:]) if shot.startswith("track") else loose(shot) if shot.startswith("runaway") else t[shot]()

# ---------- render settings ----------
sc.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences
for kind in ("OPTIX", "CUDA", "HIP", "ONEAPI"):
    try:
        p.compute_device_type = kind; p.get_devices()
        if any(d.type == kind for d in p.devices):
            pick = max((d for d in p.devices if d.type == kind), key=lambda d: (" RX " in d.name or "RTX" in d.name, d.name))
            for d in p.devices:
                d.use = d == pick                          # the graphics card only, not the small one inside the processor
            sc.cycles.device = "GPU"; print("DEVICE", kind, pick.name); break
    except TypeError:
        pass
sc.cycles.samples = spp; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .012; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 7; sc.cycles.transmission_bounces = 4; sc.cycles.sample_clamp_indirect = 6; sc.cycles.pixel_filter_type = "BLACKMAN_HARRIS"; sc.cycles.filter_width = 1.35
sc.render.resolution_x, sc.render.resolution_y = size; sc.render.resolution_percentage = pct
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = .42 if DAY else 1.0
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA" if sc.render.film_transparent else "RGB"; sc.render.filepath = out
bpy.context.view_layer.update()
from bpy_extras.object_utils import world_to_camera_view as wc
for s in signs:
    c = list(s["corners"]); q = [wc(sc, sc.camera, s.matrix_world @ Vector(c[i:i + 3])) for i in range(0, 12, 3)]
    print("SIGN", json.dumps([[round(v.x * 100, 2), round((1 - v.y) * 100, 2)] for v in q]))
for n, c in marks.items():
    v = wc(sc, sc.camera, Vector(c)); print("MARK", n, round(v.x * 100, 2), round((1 - v.y) * 100, 2))
print("BUILT", round(time.time() - t0, 1)); bpy.ops.render.render(write_still=True); print("DONE", round(time.time() - t0, 1))

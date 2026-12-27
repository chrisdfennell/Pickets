"""Building blocks of the yard: lawn, painted picket fences, file objects, light. Runs inside Blender."""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Matrix, Vector, Euler

TEX = ""          # folder with the PNG files of textures.py, set by render.py
R = np.random.default_rng(7)
COL = None
LOOP = 0          # > 0: everything repeats after this many meters in x
LOOP_Y = 0        # the same for y
EVEN = False      # True: grass without yellower and greener areas
TWIN = False      # True: copies of a board share their grain (object color instead of the object's own random number)


RUN_GLOW = 0      # dusk only: keeps the runaway file its own red-orange in blue light
RUN_BLUE = 0


# ---------- small helpers ----------
def reset():
    global COL
    bpy.ops.wm.read_factory_settings(use_empty=True)
    COL = bpy.context.scene.collection


def obj(name, mesh, mat=None, M=None, parent=None):
    o = bpy.data.objects.new(name, mesh); COL.objects.link(o)
    if mat and not mesh.materials:
        mesh.materials.append(mat)
    if parent:
        o.parent = parent
    if M is not None:
        o.matrix_local = M
    return o


def T(x=0, y=0, z=0, rx=0, ry=0, rz=0):
    return Matrix.Translation((x, y, z)) @ Euler((math.radians(rx), math.radians(ry), math.radians(rz))).to_matrix().to_4x4()


def prism(outline, thick, bevel=0.0, seg=2, uvsize=None, name="prism"):
    """Outline (x, y) pulled up by thick in z, edges rounded. UV from x, y."""
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in outline])
    f.normal_update()
    if f.normal.z > 0:
        f.normal_flip()
    ex = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(0, 0, thick), verts=[v for v in ex["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > .3], offset=bevel, segments=seg, profile=.6, affect='EDGES')
    xs = [p[0] for p in outline]; ys = [p[1] for p in outline]
    x0, y0 = min(xs), min(ys); sx, sy = uvsize or (max(xs) - x0, max(ys) - y0)
    uv = bm.loops.layers.uv.new("uv")
    for fc in bm.faces:
        for l in fc.loops:
            l[uv].uv = ((l.vert.co.x - x0) / sx, (l.vert.co.y - y0) / sy)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    me.shade_auto_smooth() if hasattr(me, "shade_auto_smooth") else None
    return me


def rrect(w, h, r=.01, n=5):
    p = []
    for cx, cy, a in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        for i in range(n + 1):
            t = math.radians(a + 90 * i / n); p.append((cx + r * math.cos(t), cy + r * math.sin(t)))
    return p


def circle(r, n=64, cx=0, cy=0):
    return [(cx + r * math.cos(math.tau * i / n), cy + r * math.sin(math.tau * i / n)) for i in range(n)]


class G:
    """Tiny shader-graph writer."""
    def __init__(s, name):
        s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.t.nodes.clear()
        s.out = s.t.nodes.new("ShaderNodeOutputMaterial")

    def n(s, kind, props=None, **ins):
        x = s.t.nodes.new("ShaderNode" + kind)
        for k, v in (props or {}).items():
            setattr(x, k, v)
        for k, v in ins.items():
            s.set(x, k, v)
        return x

    def set(s, x, k, v):
        sock = x.inputs[int(k[1:])] if k[0] == "i" and k[1:].isdigit() else x.inputs[k.replace("_", " ")]
        if isinstance(v, bpy.types.NodeSocket):
            s.t.links.new(v, sock)
        elif isinstance(v, tuple) and len(v) == 3 and sock.type == "RGBA":
            sock.default_value = (*v, 1)
        else:
            sock.default_value = v

    def math(s, op, a, b=0.0, c=None, clamp=False):
        x = s.n("Math", {"operation": op, "use_clamp": clamp}, i0=a, i1=b)
        if c is not None:
            s.set(x, "i2", c)
        return x.outputs[0]

    def mix(s, f, a, b, mode="MIX"):
        x = s.n("Mix", {"data_type": "RGBA", "blend_type": mode})
        s.set(x, "i0", f); s.set(x, "i6", a); s.set(x, "i7", b)
        return x.outputs[2]

    def noise(s, vec, scale, detail=4, rough=.55):
        return s.n("TexNoise", Vector=vec, Scale=scale, Detail=float(detail), Roughness=rough).outputs[0]

    def ramp(s, v, lo, hi, a=0.0, b=1.0):
        return s.n("MapRange", {"clamp": True, "interpolation_type": "SMOOTHSTEP"}, Value=v, i1=lo, i2=hi, i3=a, i4=b).outputs[0]

    def scale(s, vec, v):
        return s.n("VectorMath", {"operation": "MULTIPLY"}, i0=vec, i1=v).outputs[0]

    def bump(s, h, dist, strength=1.0, normal=None):
        x = s.n("Bump", Height=h, Distance=dist, Strength=strength)
        if normal:
            s.set(x, "Normal", normal)
        return x.outputs[0]

    def end(s, sh):
        s.t.links.new(sh, s.out.inputs[0]); return s.m


MATS = {}


def mat(fn):
    def w(*a):
        k = (fn.__name__, a)
        if k not in MATS:
            MATS[k] = fn(*a)
        return MATS[k]
    return w


# ---------- materials ----------
def board_coords(g):
    tc = g.n("TexCoord").outputs["Object"]; oi = g.n("ObjectInfo"); rnd = g.n("SeparateColor", Color=oi.outputs["Color"]).outputs[0] if TWIN else oi.outputs["Random"]
    off = g.n("CombineXYZ", X=g.math("MULTIPLY", rnd, 37.), Y=g.math("MULTIPLY", rnd, 91.), Z=g.math("MULTIPLY", rnd, 53.)).outputs[0]
    return g.n("VectorMath", {"operation": "ADD"}, i0=tc, i1=off).outputs[0], rnd


@mat
def paint(clean=False):
    """White oil paint on softwood: brush grain, worn edges, a few flakes, dirt near the ground. Boards run along local z."""
    g = G("paint"); v, rnd = board_coords(g)
    grain = g.noise(g.scale(v, (95, 95, 3.2)), 1, 5, .62)
    fine = g.noise(g.scale(v, (260, 260, 14)), 1, 3)
    blot = g.noise(v, 7, 4)
    geo = g.n("NewGeometry"); bev = g.n("Bevel", {"samples": 4}, Radius=.006).outputs[0]
    dot = g.n("VectorMath", {"operation": "DOT_PRODUCT"}, i0=bev, i1=geo.outputs["Normal"]).outputs[1]
    edge = g.ramp(dot, .995, .87)
    wear_edge = g.math("MULTIPLY", edge, g.ramp(g.noise(g.scale(v, (30, 30, 9)), 1, 5, .7), .44, .54))
    flake = g.ramp(g.math("ADD", grain, g.math("MULTIPLY", blot, .55)), .90, .945)
    wear = g.math("MAXIMUM", wear_edge, flake)
    paintc = g.mix(g.ramp(blot, .3, .7), (.82, .81, .765), (.72, .705, .65))
    if clean:                      # a wall that text stands on: hardly any wear
        wear = g.math("MULTIPLY", g.ramp(g.math("ADD", grain, g.math("MULTIPLY", blot, .55)), .99, 1.04), .5)
    paintc = g.mix(g.math("MULTIPLY", g.ramp(grain, .58, .38), .16 if clean else .5), paintc, (.55, .52, .46))
    wood = g.mix(grain, (.30, .235, .175), (.46, .38, .29))
    z = g.n("SeparateXYZ", Vector=geo.outputs["Position"]).outputs[2]
    dirt = g.math("MULTIPLY", g.ramp(z, .24, .02), g.ramp(g.noise(g.scale(v, (22, 22, 6)), 1, 5), .30, .66))
    c = g.mix(wear, paintc, wood)
    c = g.mix(g.math("MULTIPLY", dirt, .62), c, (.20, .20, .10))
    h = g.math("ADD", g.math("MULTIPLY", grain, .55), g.math("MULTIPLY", fine, .2))
    h = g.math("SUBTRACT", h, g.math("MULTIPLY", wear, .55))
    b = g.n("BsdfPrincipled", Base_Color=c, Roughness=g.ramp(wear, 0, 1, .42, .8), Normal=g.bump(h, .0022, .8))
    return g.end(b.outputs[0])


@mat
def cedar(a, bcol, rough=.62):
    """Bare oiled wood with long rings. Boards run along local z."""
    g = G("cedar"); v, rnd = board_coords(g)
    warp = g.noise(g.scale(v, (5, 5, 1.1)), 1, 3)
    ring = g.n("TexWave", {"wave_type": "BANDS", "bands_direction": "X"}, Vector=g.scale(v, (1, 1, .06)), Scale=13., Distortion=7., Detail=3., Detail_Scale=1.2).outputs[1]
    fib = g.noise(g.scale(v, (240, 240, 5)), 1, 4, .6)
    f = g.math("ADD", g.math("MULTIPLY", ring, .45), g.math("MULTIPLY", fib, .55))
    c = g.mix(f, a, bcol); c = g.mix(g.math("MULTIPLY", warp, .35), c, bcol)
    b = g.n("BsdfPrincipled", Base_Color=c, Roughness=rough, Normal=g.bump(f, .0012, .6))
    return g.end(b.outputs[0])


@mat
def plain(col, rough=.6, metal=0.0, grain=.0, coat=0.0):
    g = G("plain"); v = g.n("TexCoord").outputs["Object"]
    n1 = g.noise(v, 160, 4, .7); n2 = g.noise(v, 9, 4)
    dark = tuple(x * .72 for x in col)
    c = g.mix(g.math("MULTIPLY", g.ramp(n2, .35, .75), .45), col, dark)
    c = g.mix(g.math("MULTIPLY", g.ramp(n1, .55, .75), grain), c, dark)
    b = g.n("BsdfPrincipled", Base_Color=c, Roughness=rough, Metallic=metal, Coat_Weight=coat, Normal=g.bump(n1, .0006, .5))
    return g.end(b.outputs[0])


@mat
def printed(name, rough=.62, coat=0.0, sheen=.0):
    g = G("print_" + name); im = bpy.data.images.load(os.path.join(TEX, name + ".png"), check_existing=True)
    t = g.n("TexImage", {"image": im, "interpolation": "Cubic", "extension": "EXTEND"}, Vector=g.n("UVMap").outputs[0]).outputs[0]
    v = g.n("TexCoord").outputs["Object"]; run = RUN_GLOW if name == "runaway" else 0
    b = g.n("BsdfPrincipled", Emission_Color=g.mix(1.0, g.mix(1.0, t, (1, 1.7, .3), "MULTIPLY"), (0, 0, RUN_BLUE), "ADD"), Emission_Strength=float(run), Base_Color=t, Roughness=rough, Coat_Weight=coat, Coat_Roughness=.12, Normal=g.bump(g.noise(v, 14, 3), .004, .35))
    return g.end(b.outputs[0])


@mat
def vinyl():
    g = G("vinyl"); v = g.n("TexCoord").outputs["Object"]
    r = g.n("VectorMath", {"operation": "LENGTH"}, i0=g.scale(v, (1, 1, 0))).outputs[1]
    s = g.math("SINE", g.math("MULTIPLY", r, 2600.)); band = g.ramp(g.noise(g.n("CombineXYZ", X=r).outputs[0], 60, 2), .45, .6)
    an = g.n("BsdfPrincipled", Base_Color=(.012, .012, .014), Roughness=g.ramp(band, 0, 1, .22, .34), Normal=g.bump(s, .0004, .6))
    return g.end(an.outputs[0])


@mat
def blade():
    """Grass: point color attribute gv = (random per blade, position along the blade, straw)."""
    g = G("blade"); a = g.n("Attribute", {"attribute_name": "gv"}).outputs[0]
    s = g.n("SeparateColor", Color=a); rnd, t, straw = s.outputs[0], s.outputs[1], s.outputs[2]
    pos = g.n("NewGeometry").outputs["Position"]; oi = g.n("ObjectInfo").outputs["Random"]
    if LOOP:                       # the color noise runs around circles, so it meets itself at the edges
        s2 = g.n("SeparateXYZ", Vector=pos); ring = lambda o, l: [g.math("MULTIPLY", g.math(f, g.math("MULTIPLY", o, math.tau / l)), l / math.tau) for f in ("COSINE", "SINE")]
        cx, sx = ring(s2.outputs[0], LOOP); cy, sy = ring(s2.outputs[1], LOOP_Y) if LOOP_Y else (s2.outputs[1], 0.0)
        v4 = g.n("CombineXYZ", X=cx, Y=sx, Z=cy).outputs[0]
        n4 = lambda q: g.n("TexNoise", {"noise_dimensions": "4D"}, Vector=v4, W=sy, Scale=q, Detail=4., Roughness=.6).outputs[0]
        big, mid = n4(.75), n4(4.5)
        if LOOP_Y:
            big = g.math("ADD", g.math("MULTIPLY", big, .45), .27)      # calmer, so that nobody spots the repeat
    else:
        big = g.noise(g.scale(pos, (1, 1, 0)), .75, 4, .6); mid = g.noise(g.scale(pos, (1, 1, 0)), 4.5, 4, .6)
    if EVEN:
        big = mid = .47
    tone = g.math("ADD", g.math("MULTIPLY", rnd, .55), g.math("ADD", g.math("MULTIPLY", oi, .2), g.math("MULTIPLY", g.ramp(mid, .3, .7), .35)))
    c = g.mix(g.ramp(tone, .1, .95), (.085, .175, .028), (.290, .430, .085))
    c = g.mix(g.math("MULTIPLY", g.ramp(big, .42, .72), .45), c, (.370, .430, .110))     # drier, yellower areas
    c = g.mix(g.ramp(t, .38, .0), c, (.150, .150, .055))                                  # pale sheath at the foot
    c = g.mix(g.ramp(t, .93, 1.0, 0, .45), c, (.30, .27, .12))                            # mower-cut tip
    c = g.mix(straw, c, (.40, .33, .16))
    p = g.n("BsdfPrincipled", Base_Color=c, Roughness=.46, Specular_IOR_Level=.35)
    tr = g.n("BsdfTranslucent", Color=g.mix(1.0, c, (1.25, 1.15, .55), "MULTIPLY"))
    return g.end(g.n("MixShader", i0=.36, i1=p.outputs[0], i2=tr.outputs[0]).outputs[0])


@mat
def clover():
    g = G("clover"); a = g.n("Attribute", {"attribute_name": "gv"}).outputs[0]; s = g.n("SeparateColor", Color=a)
    c = g.mix(s.outputs[0], (.040, .120, .026), (.085, .200, .045))
    c = g.mix(s.outputs[1], c, (.21, .33, .15))
    p = g.n("BsdfPrincipled", Base_Color=c, Roughness=.55); tr = g.n("BsdfTranslucent", Color=c)
    return g.end(g.n("MixShader", i0=.3, i1=p.outputs[0], i2=tr.outputs[0]).outputs[0])


@mat
def soil():
    g = G("soil"); v = g.n("NewGeometry").outputs["Position"]
    c = g.mix(g.noise(v, 60, 6, .7), (.018, .026, .008), (.060, .075, .022))
    b = g.n("BsdfPrincipled", Base_Color=c, Roughness=1.)
    return g.end(b.outputs[0])


# ---------- lawn ----------
def leaf_mesh(name, V, F, C, m):
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F)
    a = me.color_attributes.new("gv", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.asarray(C, np.float32).ravel())
    me.materials.append(m); me.shade_smooth(); return me


def tuft(name, n, rad, h0, r, cut=.75, straw=.05, lean=.38):
    V, F, C = [], [], []
    for _ in range(n):
        q = rad * math.sqrt(r.random()); a = r.uniform(0, math.tau); x, y = q * math.cos(a), q * math.sin(a)
        h = h0 * r.uniform(.62, 1.18); w = r.uniform(.0016, .0034); az = r.normal(math.pi / 2, 1.05)
        l0 = max(.02, r.normal(lean, .22)); bend = r.uniform(.25, 1.15); st = 1.0 if r.random() < straw else 0.0
        if st:
            az = r.uniform(0, math.tau); l0 = r.uniform(.6, 1.35); h *= .8
        rv = r.random(); tw = r.uniform(0, math.pi); dx, dy = math.cos(az), math.sin(az)
        # width runs across the lean, with a twist so that blades catch the sun differently
        sx, sy = math.cos(az + math.pi / 2 + (tw - math.pi / 2) * .55), math.sin(az + math.pi / 2 + (tw - math.pi / 2) * .55)
        c = r.random() < cut; px, py, pz = x, y, 0.0; k = 4; b = len(V)
        for i in range(k + 1):
            t = i / k; ww = w * ((1 - t * .28) if c else (1 - t ** 1.7 * .96))
            V += [(px - sx * ww, py - sy * ww, pz), (px + sx * ww, py + sy * ww, pz)]
            C += [(rv, t if c else t * .9, st, 1)] * 2
            an = l0 + bend * t; px += dx * math.sin(an) * h / k; py += dy * math.sin(an) * h / k; pz += math.cos(an) * h / k
        F += [(b + 2 * i, b + 2 * i + 1, b + 2 * i + 3, b + 2 * i + 2) for i in range(k)]
    return leaf_mesh(name, V, F, C, blade())


def clover_plant(name, r, flower=False):
    V, F, C = [], [], []
    for _ in range(r.integers(4, 8)):
        x, y = r.normal(0, .02, 2); z = r.uniform(.028, .05); rot = r.uniform(0, math.tau); s = r.uniform(.008, .0135); rv = r.random()
        tilt = r.normal(0, .25, 2)
        for j in range(3):
            a = rot + j * math.tau / 3; pts = [(0, 0), (.55, .5), (1.05, .62), (1.32, .34), (1.22, 0), (1.32, -.34), (1.05, -.62), (.55, -.5)]
            b = len(V)
            for i, (u, v) in enumerate(pts):
                X = s * (u * math.cos(a) - v * math.sin(a)); Y = s * (u * math.sin(a) + v * math.cos(a))
                V.append((x + X, y + Y, z + X * tilt[0] + Y * tilt[1] + abs(v) * s * .35)); C.append((rv, .9 if i in (1, 7) else .1, 0, 1))
            F += [(b, b + i, b + i + 1) for i in range(1, 7)]
    return leaf_mesh(name, V, F, C, clover())


def daisy(name, r):
    V, F, C = [], [], []; me = bpy.data.meshes.new(name); mats = []
    z = .045; n = 15
    for j in range(n):
        a = math.tau * j / n + r.normal(0, .05); l = r.uniform(.010, .0125); w = .0021; b = len(V)
        for u, ww in ((.003, .5), (.55 * l, 1), (l, .55)):
            for sgn in (-1, 1):
                V.append((u * math.cos(a) - sgn * w * ww * math.sin(a), u * math.sin(a) + sgn * w * ww * math.cos(a), z - u * .12))
        F += [(b, b + 1, b + 3, b + 2), (b + 2, b + 3, b + 5, b + 4)]; mats += [0, 0]
    b = len(V); V.append((0, 0, z + .0035))
    for i in range(12):
        V.append((.0042 * math.cos(math.tau * i / 12), .0042 * math.sin(math.tau * i / 12), z + .0008))
    F += [(b, b + 1 + i, b + 1 + (i + 1) % 12) for i in range(12)]; mats += [1] * 12
    me.from_pydata(V, [], F); me.materials.append(plain((.86, .86, .82), .6)); me.materials.append(plain((.78, .50, .05), .7))
    me.polygons.foreach_set("material_index", mats); return me


def scatter(name, meshes, P, rot, scl, idx):
    """Instances of meshes on points through geometry nodes."""
    c = bpy.data.collections.new(name + "_src")
    for i, m in enumerate(meshes):
        c.objects.link(bpy.data.objects.new(f"{name}_{i:03d}", m))
    me = bpy.data.meshes.new(name); me.vertices.add(len(P)); me.vertices.foreach_set("co", np.asarray(P, np.float32).ravel())
    for nm, ty, key, d in (("rot", "FLOAT_VECTOR", "vector", rot), ("scl", "FLOAT_VECTOR", "vector", scl), ("idx", "INT", "value", idx)):
        me.attributes.new(nm, ty, "POINT").data.foreach_set(key, np.asarray(d, np.int32 if ty == "INT" else np.float32).ravel())
    o = obj(name, me); ng = bpy.data.node_groups.new(name, "GeometryNodeTree")
    ng.interface.new_socket("Geometry", in_out="INPUT", socket_type="NodeSocketGeometry")
    ng.interface.new_socket("Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
    N, L = ng.nodes, ng.links; gi, go = N.new("NodeGroupInput"), N.new("NodeGroupOutput")
    ci = N.new("GeometryNodeCollectionInfo"); ci.inputs[0].default_value = c; ci.inputs[1].default_value = True; ci.inputs[2].default_value = True
    io = N.new("GeometryNodeInstanceOnPoints"); io.inputs["Pick Instance"].default_value = True
    L.new(gi.outputs[0], io.inputs["Points"]); L.new(ci.outputs[0], io.inputs["Instance"]); L.new(io.outputs[0], go.inputs[0])
    for nm, ty, sock in (("rot", "FLOAT_VECTOR", "Rotation"), ("scl", "FLOAT_VECTOR", "Scale"), ("idx", "INT", "Instance Index")):
        a = N.new("GeometryNodeInputNamedAttribute"); a.data_type = ty; a.inputs[0].default_value = nm
        L.new(a.outputs[0], io.inputs[sock])
    o.modifiers.new("scatter", "NODES").node_group = ng
    return o


def vnoise(P, scale, seed):
    """Smooth value noise 0..1 on x, y."""
    r = np.random.default_rng(seed); g = r.random((64, 64)); q = P[:, :2] * scale + 1000.; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f)
    a = lambda dx, dy: g[(i[:, 0] + dx) % 64, (i[:, 1] + dy) % 64]
    return (a(0, 0) * (1 - f[:, 0]) + a(1, 0) * f[:, 0]) * (1 - f[:, 1]) + (a(0, 1) * (1 - f[:, 0]) + a(1, 1) * f[:, 0]) * f[:, 1]


def lawn(area, density=760, height=.042, stripe=.95, stripe_dir=0.0, flat=(), edges=(), flowers=1.0, calm=None, keep=None, seed=3, lean=.38, stripe_depth=1.0, soil_plane=True, period=None, track=None):
    """area (x0, x1, y0, y1). flat: matrices + half sizes of objects lying on it. edges: segments with longer, untrimmed grass.
    calm: function P -> 0..1, 1 = no clover or flowers. keep: function P -> bool."""
    r = np.random.default_rng(seed); x0, x1, y0, y1 = area; n = int((x1 - x0) * (y1 - y0) * density)
    P = np.column_stack([r.uniform(x0, x1, n), r.uniform(y0, y1, n), np.zeros(n)])
    if keep is not None:
        P = P[keep(P)]; n = len(P)
    a = math.radians(stripe_dir); u = P[:, 0] * math.cos(a) + P[:, 1] * math.sin(a) + (vnoise(P, .7, 5) - .5) * (0 if period else .06)
    away = (np.floor(u / stripe) % 2 == 0) if stripe else np.ones(n, bool)
    yaw = np.where(away, a, a + math.pi) + r.normal(0, .55 + (1 - stripe_depth) * 1.5, n); rx = r.normal(0, .07, n); trod = np.ones(n)
    if track is not None:                                          # grass dragged down along a path: track(P) -> 0..1 and the direction
        f, ang = track(P); yaw = np.where(f > .3, ang - math.pi / 2 + r.normal(0, .22, n), yaw); rx = rx - f * .85; trod = 1 - .30 * f
    sz = r.uniform(.86, 1.14, n) * (.90 + .24 * (vnoise(P, 1.6, 9) if not period else .5)); sxy = r.uniform(.9, 1.15, n)
    for p, q in edges:
        p = np.array(p[:2]); d = np.array(q[:2]) - p; t = np.clip(((P[:, :2] - p) @ d) / (d @ d), 0, 1)
        dist = np.linalg.norm(P[:, :2] - (p + t[:, None] * d), axis=1)
        sz *= 1 + .75 * np.clip(1 - dist / .065, 0, 1) * r.uniform(.2, 1.3, n)
    press = np.ones(n)
    for M, hx, hy in flat:
        L = (np.column_stack([P[:, :2], np.zeros(n), np.ones(n)]) @ np.array(M.inverted()).T)[:, :2]
        ins = np.maximum(np.abs(L[:, 0]) - hx, np.abs(L[:, 1]) - hy)
        press = np.minimum(press, np.clip(.30 + (ins + .012) / .03 * .7, .30, 1))
    rot = np.column_stack([rx, r.normal(0, .07, n), yaw]); scl = np.column_stack([sxy, sxy, sz * press * trod])
    tufts = [tuft(f"tuft{i}", 46, .058, height, r, lean=lean) for i in range(14)]
    pick = r.integers(0, 14, n)
    if period:
        off = [(i * period, j * LOOP_Y, 0) for i in (-1, 0, 1) for j in ((-1, 0, 1) if LOOP_Y else (0,))]; k = len(off); Q = np.concatenate([P + o for o in off])
        near = (Q[:, 0] > x0 - .5) & (Q[:, 0] < x1 + .5) & (Q[:, 1] > y0 - .5) & (Q[:, 1] < y1 + .5)
        scatter("lawn", tufts, Q[near], np.tile(rot, (k, 1))[near], np.tile(scl, (k, 1))[near], np.tile(pick, k)[near])
        if soil_plane:
            me = bpy.data.meshes.new("soil"); me.from_pydata([(x0 - 2, y0 - 2, 0), (x1 + 2, y0 - 2, 0), (x1 + 2, y1 + 2, 0), (x0 - 2, y1 + 2, 0)], [], [(0, 1, 2, 3)]); obj("soil", me, plain((.050, .075, .018), 1.))
        return P
    scatter("lawn", tufts, P, rot, scl, pick)
    m = vnoise(P, 1.3, 21) * .6 + vnoise(P, 4.1, 22) * .4; lim = np.full(n, .69)
    if calm is not None:
        m = m - calm(P) * .3
    pick = (m > lim) & (r.random(n) < .30 * flowers) & (press > .95)
    Q = P[pick]
    if len(Q):
        k = len(Q); s = r.uniform(.8, 1.25, k)
        scatter("clover", [clover_plant(f"cl{i}", r) for i in range(8)], Q, np.column_stack([np.zeros((k, 2)), r.uniform(0, 6.3, k)]), np.column_stack([s, s, s]), r.integers(0, 8, k))
    pick = (m > .60) & (r.random(n) < .006 * flowers) & (press > .95)
    Q = P[pick]
    if len(Q):
        k = len(Q); s = r.uniform(.8, 1.15, k)
        scatter("daisy", [daisy(f"da{i}", r) for i in range(4)], Q, np.column_stack([r.normal(0, .22, (k, 2)), r.uniform(0, 6.3, k)]), np.column_stack([s, s, s]), r.integers(0, 4, k))
    if soil_plane:
        me = bpy.data.meshes.new("soil"); e = 3; me.from_pydata([(x0 - e, y0 - e, 0), (x1 + e, y0 - e, 0), (x1 + e, y1 + e, 0), (x0 - e, y1 + e, 0)], [], [(0, 1, 2, 3)])
        obj("soil", me, soil())
    return P


# ---------- fence ----------
PW, PT, PH, PITCH = .070, .017, .50, .112
_pickets = []


def picket(r):
    if not _pickets:
        for i in range(8):
            w = PW / 2 * r.uniform(.97, 1.03); h = PH * r.uniform(.992, 1.008); tip = r.uniform(-.0015, .0015); s = .048
            me = prism([(-w, 0), (w, 0), (w, h - s), (tip + .004, h), (tip - .004, h), (-w, h - s)], PT, .0028, 2, name=f"picket{i}")
            me.transform(Matrix.Translation((0, PT / 2, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); _pickets.append(me)
    return _pickets[r.integers(0, 8)]


def board(w, t, l, bevel=.003):
    """A board along z, from z=0 to z=l."""
    return prism([(-w / 2, -t / 2), (w / 2, -t / 2), (w / 2, t / 2), (-w / 2, t / 2)], l, bevel, 2, name="board")


def rail(p, q, z, w=.052, t=.026, parent=None, m=None, off=0):
    d = Vector((q[0] - p[0], q[1] - p[1], 0)); l = d.length; a = math.atan2(d.y, d.x)
    M = Matrix.Translation((p[0], p[1], z)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((0, off, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y') @ Matrix.Rotation(math.pi / 2, 4, 'Z')
    # after the turn the board's t-side faces the pickets
    return obj("rail", board(t, w, l), m or paint(), M, parent)


def post(x, y, h=.60, s=.082, parent=None, r=R, cap=True):
    M = T(x, y, 0, r.normal(0, .5), r.normal(0, .5), r.normal(0, 1.2))
    obj("post", board(s, s, h, .004), paint(), M, parent)
    if cap:
        obj("cap", board(s + .026, s + .026, .015, .004), paint(), M @ T(z=h), parent)
        bm = bmesh.new(); k = s / 2 + .004
        vs = [bm.verts.new(c) for c in ((-k, -k, 0), (k, -k, 0), (k, k, 0), (-k, k, 0))]; top = bm.verts.new((0, 0, .034))
        for i in range(4):
            bm.faces.new((vs[i], vs[(i + 1) % 4], top))
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.0025, segments=2, affect='EDGES')
        me = bpy.data.meshes.new("cap"); bm.to_mesh(me); bm.free(); obj("cap2", me, paint(), M @ T(z=h + .0145), parent)


def nails(M, zs, parent):
    if "nail" not in bpy.data.meshes:
        me = prism(circle(.0042, 12), .0018, .0007, 1, name="nail"); me.materials.append(plain((.34, .27, .21), .6, .5))
    for z in zs:
        for dx in (-.017, .017):
            obj("nail", bpy.data.meshes["nail"], None, M @ T(dx, -PT / 2 + .0008, z, rx=90), parent)


def run(p, q, parent=None, r=R, z0=.028, start=None, gap=None, front=False):
    """Pickets from p to q; their faces look to the right-hand side of the direction p -> q (outward for a counter-clockwise pen)."""
    d = Vector((q[0] - p[0], q[1] - p[1])); l = d.length; a = math.atan2(d.y, d.x)
    B = Matrix.Translation((p[0], p[1], 0)) @ Matrix.Rotation(a, 4, 'Z')
    for z in (.135, .375):
        rail(p, q, z, parent=parent)
    n = max(1, round((l - .08) / PITCH) - 0); s = (l - .06) / n
    for i in range(n):
        M = B @ T(.03 + s * (i + .5) + r.normal(0, .0016), -.013 - PT / 2, z0 + r.normal(0, .0028), r.normal(0, .35), r.normal(0, .55), r.normal(0, .8))
        obj("picket", picket(r), paint(), M, parent)
        if front:
            nails(M, (.135 - z0, .375 - z0), parent)
    return B


def gate(p, q, ajar, parent, r=R):
    """Gate hung on p."""
    d = Vector((q[0] - p[0], q[1] - p[1])); l = d.length; a = math.atan2(d.y, d.x)
    e = bpy.data.objects.new("gate", None); COL.objects.link(e); e.parent = parent
    e.matrix_local = Matrix.Translation((p[0], p[1], 0)) @ Matrix.Rotation(a - math.radians(ajar), 4, 'Z')
    run((.018, 0), (l - .018, 0), e, r, z0=.045, front=True)
    dz = .24; L = math.hypot(l - .11, dz); ang = math.atan2(dz, l - .11)
    obj("brace", board(.024, .046, L), paint(), T(.055, .002, .135) @ Matrix.Rotation(-ang, 4, 'Y') @ Matrix.Rotation(math.pi / 2, 4, 'Y') @ Matrix.Rotation(math.pi / 2, 4, 'Z'), e)
    iron = plain((.022, .022, .024), .5, .75)
    for z in (.135, .375):
        me = prism([(-.05, -.011), (.02, -.013), (.155, -.004), (.155, .004), (.02, .013), (-.05, .011)], .004, .0012, 1, name="hinge")
        obj("hinge", me, iron, T(.05, -.013 - PT, z, rx=90), e)
    obj("latch", prism(rrect(.075, .024, .006), .006, .0015, 1, name="latch"), iron, T(l - .055, -.013 - PT, .385, rx=90), e)
    return e


def sign(x, w=.95, h=.265, parent=None, r=R, z=.27, tilt=24, y=-.075):
    """Blank wooden sign of two boards, hung on the front fence. Returns an empty at its face with the four corners as custom data."""
    e = bpy.data.objects.new("sign", None); COL.objects.link(e); e.parent = parent
    e.matrix_local = T(x, y, z, rx=-tilt, ry=r.normal(0, .7))
    m = cedar((.60, .425, .255), (.44, .285, .155))
    for i in range(2):
        hh = h / 2 - .0012
        obj("signboard", board(hh, .018, w, .0035), m, T(-w / 2, 0, (i - .5) * h / 2) @ Matrix.Rotation(math.pi / 2, 4, 'Y'), e)
    for sx in (-1, 1):
        for zz in (-.25, .25):
            obj("bolt", prism(circle(.0085, 16), .005, .002, 2, name="bolt"), plain((.05, .045, .04), .45, .8), T(sx * (w / 2 - .035), -.009, zz * h, rx=90), e)
    e["corners"] = [-w / 2, -.01, h / 2, w / 2, -.01, h / 2, w / 2, -.01, -h / 2, -w / 2, -.01, -h / 2]
    return e


def pen(x, y, w, d, rz=0, gate_at=None, ajar=0, sign_at=None, sign_w=.95, r=R, lamp=False, lamp_at=0, front_only=False):
    """Fenced pen with its front left corner at x, y. gate_at = (from, to) on the front side."""
    e = bpy.data.objects.new("pen", None); COL.objects.link(e); e.matrix_world = T(x, y, 0, rz=rz)
    for i, c in enumerate(((0, 0), (w, 0), (w, d), (0, d))):
        if front_only and i > 1:
            continue
        if lamp is False or i != lamp_at:
            post(*c, parent=e, r=r)
        else:                                      # this corner post is taller and carries the lantern; lamp = watts, None = off
            q = e.matrix_world @ Vector((*c, 0)); lantern(q.x, q.y, .86, lamp is not None, lamp or 0)
    k = .041
    if gate_at:
        a, b = gate_at
        if a > .1:
            run((k, 0), (a - k, 0), e, r, front=True); post(a, 0, parent=e, r=r)
        if b < w - .1:
            post(b, 0, parent=e, r=r); run((b + k, 0), (w - k, 0), e, r, front=True)
        gate((a + k, 0), (b - k, 0), ajar, e, r)
    else:
        run((k, 0), (w - k, 0), e, r, front=True)
    if not front_only:
        run((w, k), (w, d - k), e, r); run((w - k, d), (k, d), e, r); run((0, d - k), (0, k), e, r)
    s = sign(sign_at, sign_w, parent=e, r=r) if sign_at is not None else None
    bpy.context.view_layer.update()
    W = lambda a, b: tuple(e.matrix_world @ Vector((a, b, 0)))
    return e, s, [(W(0, 0), W(w, 0)), (W(w, 0), W(w, d)), (W(w, d), W(0, d)), (W(0, d), W(0, 0))]


@mat
def pane(on, power=9.):
    """Milk glass; at dusk it glows from the bulb behind it."""
    g = G("pane"); b = g.n("BsdfPrincipled", Base_Color=(.86, .80, .64), Roughness=.25, Coat_Weight=.6, Emission_Color=(1, .52, .17), Emission_Strength=power if on else .22)
    return g.end(b.outputs[0])


def lantern(x, y, h=1.25, on=True, power=60):
    """Lantern with a copper roof and milk glass on a white post."""
    post(x, y, h, .078, cap=True)
    iron = plain((.05, .045, .04), .45, .7); copper = plain((.50, .235, .115), .42, .85, .4); z = h + .045; s = .145; H = .235
    o = lambda m, k, M: obj("lantern", m, k, M)
    o(board(.04, .04, .05), iron, T(x, y, z - .005)); z += .042
    o(board(s + .03, s + .03, .014), copper, T(x, y, z))
    for a in (-1, 1):
        for b in (-1, 1):
            o(board(.013, .013, H, .002), iron, T(x + a * s / 2, y + b * s / 2, z + .01))
        q = o(board(s - .012, .004, H - .012, .001), pane(on), T(x, y + a * s / 2, z + .014)); q.visible_shadow = False
        q = o(board(.004, s - .012, H - .012, .001), pane(on), T(x + a * s / 2, y, z + .014)); q.visible_shadow = False
        o(board(s, .008, .008, .001), iron, T(x, y + a * (s / 2 + .002), z + .01 + H * .55)); o(board(.008, s, .008, .001), iron, T(x + a * (s / 2 + .002), y, z + .01 + H * .55))
    o(board(s + .035, s + .035, .010), copper, T(x, y, z + H + .008))
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=.126, radius2=.028, depth=.062)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.003, segments=2, affect='EDGES'); me = bpy.data.meshes.new("roof"); bm.to_mesh(me); bm.free()
    o(me, copper, T(x, y, z + H + .049, rz=45)); o(prism(circle(.014, 20), .022, .005, 3), copper, T(x, y, z + H + .078))
    if on:
        L = bpy.data.lights.new("lamp", "POINT"); L.energy = power; L.color = (1, .50, .17); L.shadow_soft_size = .035
        l = bpy.data.objects.new("lamp", L); COL.objects.link(l); l.location = (x, y, z + .13)


# ---------- file objects (lying in x, y; centre at the origin; top edge towards +y) ----------
FW, FH = .34, .44


def holder(M):
    e = bpy.data.objects.new("file", None); COL.objects.link(e); e.matrix_world = M; return e


def bent_sheet(tex, back, w=FW, h=FH, fold=.0, thick=.0035, curl=(.0, .0), rough=.62, coat=0.0, seed=0):
    """Thick sheet with a gentle curl and, if fold > 0, the top right corner folded over."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("uv"); nx, ny = 16, 20
    bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=.5)
    for v in bm.verts:
        v.co.x *= w; v.co.y *= h
    if fold:
        n = Vector((1, 1, 0)).normalized(); c = Vector((w / 2 - fold, h / 2, 0)); rad = .013
        for k in range(0, 9):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=c + n * (rad * math.pi * k / 8), plane_no=n)
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = (l.vert.co.x / w + .5, l.vert.co.y / h + .5)
    for v in bm.verts:
        z = curl[0] * (v.co.x / w * 2) ** 2 + curl[1] * (v.co.y / h * 2) ** 2 + .0035 * math.sin(v.co.x * 11 + seed) * math.sin(v.co.y * 9 + seed * 2)
        if fold:
            d = (v.co - c).dot(n)
            if d > 0:
                a = min(d / rad, math.pi * .93); rest = max(0, d - rad * math.pi * .93); base = v.co - n * d
                v.co = base + n * (math.sin(a) * rad + math.cos(a) * rest); z += rad * (1 - math.cos(a)) + math.sin(a) * rest
        v.co.z = z
    me = bpy.data.meshes.new("sheet"); bm.to_mesh(me); bm.free(); me.shade_smooth()
    me.materials.append(printed(tex, rough, coat)); me.materials.append(back)
    return me, thick


def put_sheet(e, me_t, M=None):
    me, t = me_t; o = obj("sheet", me, None, M or Matrix(), e)
    s = o.modifiers.new("s", "SOLIDIFY"); s.thickness = t; s.offset = -1; s.material_offset = 1; s.material_offset_rim = 1; s.use_even_offset = True
    b = o.modifiers.new("b", "BEVEL"); b.width = .0008; b.segments = 1; b.limit_method = "ANGLE"
    return o


PAPER = (.80, .785, .74)


def f_doc(M, tex="letter", fold=.085, r=R, curl=None, stack=2, back=None):
    e = holder(M); bk = plain(back or PAPER, .75)
    for i in range(stack):
        w, h = FW, FH; k = .1 + fold; o = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2 - k), (w / 2 - k, h / 2), (-w / 2, h / 2)]
        obj("under", prism(o, .0045, .001, 1), bk, T(r.normal(0, .0035), r.normal(0, .0035), i * .0052, rz=r.normal(0, 1.1)), e)
    c = curl or (r.uniform(.002, .009), r.uniform(.001, .010))
    put_sheet(e, bent_sheet(tex, bk, fold=fold, curl=c, seed=r.uniform(0, 6)), T(z=stack * .0052 + .0055))
    return e, FW / 2, FH / 2


def f_runaway(M, r=R, curl=(.006, .012), stack=2):
    return f_doc(M, "runaway", .115, r, curl, stack, (.90, .36, .10))


PRINTS = {"flower": (.33, .33), "tree": (.29, .39), "balloon": (.30, .40), "boat": (.42, .30), "city": (.45, .30), "night": (.40, .30)}


def f_photo(M, tex="lake", r=R):
    e = holder(M); w, h = PRINTS.get(tex, (.44, .33)); bk = plain(PAPER, .6)
    obj("under", prism(rrect(w, h, .004), .004, .001, 1), plain((.83, .82, .79), .5), T(.008, -.007, 0, rz=r.normal(4, 2)), e)
    put_sheet(e, bent_sheet(tex, bk, w, h, thick=.003, curl=(r.uniform(.004, .013), .001), rough=.3, coat=.55, seed=r.uniform(0, 6)), T(z=.009))
    return e, w / 2, h / 2


CARDS = {"manila": (.58, .37, .15), "slate": (.135, .215, .305), "sage": (.30, .345, .245), "kraft": (.42, .285, .165), "teal": (.09, .235, .235)}


def f_folder(M, color="manila", r=R):
    e = holder(M); m = plain(CARDS[color], .74, 0.0, .5); w, h = .46, .345
    b = rrect(w, h, .014); b = [p for p in b]
    tab = [(-w / 2 + .20, h / 2), (-w / 2 + .185, h / 2 + .034), (-w / 2 + .175, h / 2 + .038), (-w / 2 + .030, h / 2 + .038), (-w / 2 + .020, h / 2 + .034), (-w / 2 + .006, h / 2 - .004)]
    k = 6; out = b[:k] + tab + b[k + 5:]
    obj("back", prism(out, .005, .0015, 2), m, T(), e)
    for i in range(3):
        obj("sheet", prism(rrect(w - .035, h - .01, .003), .0042, .0008, 1), plain((.80, .79, .75), .8), T(r.normal(.004, .004), .012 + r.normal(0, .003), .0065 + i * .0052, rx=.35 * i, rz=r.normal(0, .8)), e)
    obj("front", prism(rrect(w, h - .035, .014), .005, .0015, 2), m, T(0, -.0175, .021) @ T(0, -h / 2, 0) @ T(rx=3.0) @ T(0, h / 2, 0), e)
    obj("spine", prism(rrect(w - .01, .02, .008), .021, .006, 2), m, T(0, -h / 2 + .006, .0015), e)
    return e, w / 2, h / 2 + .015


def f_record(M, tex="sleeve1", r=R):
    e = holder(M); s = .36
    obj("sleeve", prism(rrect(s, s, .004), .010, .002, 2), printed(tex, .5, .15), T(-.045, 0, 0), e)
    d = T(.085, 0, .004)
    obj("disc", prism(circle(.166, 96), .0045, .0012, 2), vinyl(), d, e)
    obj("label", prism(circle(.056, 64), .0012, .0003, 1), printed("label"), d @ T(z=.0042, rz=r.uniform(-40, 40)), e)
    obj("hole", prism(circle(.0045, 16), .0006), plain((.01, .01, .01)), d @ T(z=.0052), e)
    return e, .245, s / 2


def f_disc(M, r=R):
    """A record on its own."""
    e = holder(M)
    obj("disc", prism(circle(.185, 128), .006, .0016, 2), vinyl(), T(), e)
    obj("label", prism(circle(.062, 64), .0014, .0003, 1), printed("label"), T(z=.0056, rz=r.uniform(-40, 40)), e)
    obj("hole", prism(circle(.005, 16), .0006), plain((.01, .01, .01)), T(z=.0068), e)
    return e, .13, .13


def f_parcel(M, r=R):
    e = holder(M); w, d, h = .36, .30, .15; m = plain((.44, .295, .17), .8, 0.0, .6)
    obj("box", prism(rrect(w, d, .006), h, .004, 2), m, T(), e)
    obj("tape", prism(rrect(w + .003, .055, .001), .001), plain((.56, .43, .27), .4), T(0, 0, h - .0002), e)
    for sx in (-1, 1):
        obj("tape", prism(rrect(.055, .06, .001), .001), plain((.56, .43, .27), .4), T(sx * (w / 2 + .0008), 0, h - .03, ry=90), e)
    tw = plain((.74, .66, .50), .9)
    for l, a in ((w, 0), (d, 90)):
        pts = [(-l / 2, 0), (-l / 2, h), (l / 2, h), (l / 2, 0)]
        cu = bpy.data.curves.new("twine", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = .0034; sp = cu.splines.new("POLY"); sp.points.add(3)
        for p, (x, z) in zip(sp.points, pts):
            g = .003; p.co = (x + math.copysign(g, x), 0, z + (g if z else 0), 1)
        o = bpy.data.objects.new("twine", cu); COL.objects.link(o); o.parent = e; o.matrix_local = T(.03 if a else 0, 0 if a else .045, 0, rz=a); cu.materials.append(tw)
    for sg in (-1, 1):
        cu = bpy.data.curves.new("bow", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = .0032; sp = cu.splines.new("BEZIER"); sp.bezier_points.add(2)
        for p, c in zip(sp.bezier_points, ((0, 0, .004), (sg * .062, .022, .018), (sg * .006, .003, .008))):
            p.co = c; p.handle_left_type = p.handle_right_type = "AUTO"
        o = bpy.data.objects.new("bow", cu); COL.objects.link(o); o.parent = e; o.matrix_local = T(.03, .045, h + .003, rz=18); cu.materials.append(tw)
    return e, w / 2, d / 2


def f_reel(M, r=R):
    """Film reel: two pressed metal plates with windows and the film wound between them."""
    e = holder(M); m = plain((.50, .51, .53), .34, .9); R0 = .185
    bm = bmesh.new(); N = 100
    def plate(z):
        me = prism(circle(R0, N), .005, .0015, 2, name="plate"); o = obj("plate", me, m, T(z=z), e)
        for k in range(5):
            a = math.tau * k / 5 + .3; c = obj("cut", prism(circle(.043, 40), .05, name="cut"), None, T(.105 * math.cos(a), .105 * math.sin(a), z - .02), e)
            c.hide_render = True; b = o.modifiers.new("c", "BOOLEAN"); b.operation = "DIFFERENCE"; b.object = c; b.solver = "EXACT"
    plate(0); plate(.036)
    g = plain((.055, .032, .022), .28, 0.0, 0.0, .6)
    obj("film", prism(circle(.160, N), .031, .001, 1), g, T(z=.005), e)
    obj("hub", prism(circle(.034, 40), .007, .002, 2), m, T(z=.041), e); obj("hole", prism(rrect(.018, .018, .002), .001), plain((.01, .01, .01)), T(z=.0478), e)
    bm.free(); return e, .135, .135


def f_notebook(M, r=R):
    e = holder(M); w, h = .31, .42
    obj("back", prism(rrect(w, h, .014), .004, .0012, 2), plain((.09, .13, .20), .55), T(), e)
    obj("pages", prism(rrect(w - .012, h - .012, .010), .021, .001, 1), plain((.80, .78, .71), .85), T(z=.004), e)
    obj("cover", prism(rrect(w, h, .014), .004, .0014, 2), plain((.10, .165, .255), .5, 0.0, .5), T(0, 0, .025, ry=-.6), e)
    obj("patch", prism(rrect(.16, .075, .006), .001), plain((.80, .77, .68), .7), T(.012, .09, .0290, ry=-.6), e)
    st = plain((.55, .55, .56), .3, 1.0)
    for i in range(17):
        bm = bmesh.new(); me = bpy.data.meshes.new("ring")
        bm.free(); cu = bpy.data.curves.new("ring", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = .0016; sp = cu.splines.new("NURBS"); sp.points.add(11); sp.use_cyclic_u = True
        for k, p in enumerate(sp.points):
            a = math.tau * k / 12; p.co = (.017 * math.cos(a), .0, .017 * math.sin(a), 1)
        o = bpy.data.objects.new("ring", cu); COL.objects.link(o); o.parent = e; o.matrix_local = T(-w / 2 + .004, -h / 2 + .034 + i * .022, .0150, rz=5); cu.materials.append(st)
    return e, w / 2, h / 2


def tube(pts, rad, m, e=None, cyclic=False, res=6):
    cu = bpy.data.curves.new("tube", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = rad; cu.bevel_resolution = 5; cu.resolution_u = res; cu.use_fill_caps = True
    sp = cu.splines.new("NURBS"); sp.points.add(len(pts) - 1); sp.order_u = 4; sp.use_endpoint_u = True; sp.use_cyclic_u = cyclic
    for p, c in zip(sp.points, pts):
        p.co = (*c, 1)
    o = bpy.data.objects.new("tube", cu); COL.objects.link(o); o.parent = e; cu.materials.append(m); return o


def hose(r=R):
    """Garden hose thrown down in loose rings, with brass ends."""
    e = holder(Matrix()); rad = .0145; pts = []; N = 170
    for i in range(N):
        t = i / (N - 1); a = -1.2 + t * math.tau * 3.55; q = .335 - .055 * t + .016 * math.sin(a * 1.31 + 1) + .010 * math.sin(a * 2.7)
        cx, cy = .020 * math.sin(t * 7), .018 * math.cos(t * 9)
        pts.append((cx + q * math.cos(a), cy + q * math.sin(a), .030 + .021 * (t * 3.55) * (.62 + .38 * math.sin(a * .5 + .8) ** 2)))
    x, y_, z = pts[0]; lead = [(x - .10 * k * .9, y_ - .055 * k - .012 * k * k, .030) for k in range(6, 0, -1)]
    x, y_, z = pts[-1]; dx, dy = pts[-1][0] - pts[-2][0], pts[-1][1] - pts[-2][1]; l = math.hypot(dx, dy); dx, dy = dx / l, dy / l
    tail = [(x + dx * .07 * k + .012 * k * k, y_ + dy * .07 * k - .010 * k * k, max(.034, z - .016 * k)) for k in range(1, 6)]
    P = lead + pts + tail; tube(P, rad, plain((.46, .27, .025), .42, 0.0, .15, .15), e)
    for off, c in ((.0, (.12, .20, .13)),):                                            # the darker stripe along the top
        tube([(a, b, c2 + rad * .72) for a, b, c2 in P], rad * .42, plain(c, .45, 0.0, .1, .1), e)
    brass = plain((.62, .43, .17), .30, .95, .2)
    for a, b in ((P[1], P[0]), (P[-2], P[-1])):
        d = (Vector(b) - Vector(a)).normalized(); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        for z0, R1, L in ((-.004, .0195, .030), (.026, .0235, .012), (.038, .0165, .030)):
            obj("brass", prism(circle(R1, 32), L, .002, 2), brass, Matrix.Translation(Vector(b) + d * z0) @ q, e)
    return e


@mat
def glove_cloth():
    """Golden cowhide with a stiff dark blue canvas gauntlet."""
    g = G("glove"); v = g.n("TexCoord").outputs["Object"]; y = g.n("SeparateXYZ", Vector=v).outputs[1]
    n1 = g.noise(v, 30, 5, .65); n2 = g.noise(v, 420, 3)
    hide = g.mix(g.ramp(n1, .32, .72), (.56, .315, .030), (.36, .185, .020)); hide = g.mix(g.math("MULTIPLY", g.ramp(g.noise(v, 14, 4), .52, .68), .55), hide, (.16, .10, .035))
    weave = g.n("TexWave", {"wave_type": "BANDS", "bands_direction": "DIAGONAL"}, Vector=v, Scale=150.).outputs[1]
    canvas = g.mix(weave, (.035, .070, .125), (.060, .110, .185)); cuff = g.ramp(y, -.0815, -.0830); c = g.mix(cuff, hide, canvas)
    for y0, col in ((-.0825, (.50, .47, .38)), (-.1560, (.50, .47, .38)), (.030, (.20, .105, .015))):       # bound edges and the seam over the knuckles
        c = g.mix(g.math("MULTIPLY", g.ramp(y, y0 - .0022, y0 - .0014), g.ramp(y, y0 + .0022, y0 + .0014)), c, col)
    h = g.math("ADD", g.math("MULTIPLY", n1, .5), g.math("ADD", g.math("MULTIPLY", n2, .10), g.math("MULTIPLY", g.math("MULTIPLY", weave, cuff), .10)))
    return g.end(g.n("BsdfPrincipled", Base_Color=c, Roughness=.74, Normal=g.bump(h, .003, .8)).outputs[0])


def glove(M, side=1, seed=1):
    """Leather work glove, lying slack: broad, blunt fingers and a wide gauntlet. Built from soft balls that are melted into one skin."""
    r = np.random.default_rng(seed); bm = bmesh.new()
    def ball(x, y, z, a, b, c):
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1, matrix=Matrix.Translation((x * side, y, z)) @ Matrix.Diagonal((a, b, c, 1)))
    for i in range(9):
        t = i / 8; ball(0, -.055 + t * .098, .018, .055 + .005 * t, .026, .017 + .002 * math.sin(t * 3))
    for i in range(12):
        t = i / 11; ball(0, -.168 + t * .092, .017 + .003 * (1 - t), .072 - .014 * t, .010, .016 + .006 * (1 - t))
    for x, y0, L, a, w in ((-.0455, .040, .064, .10, .0160), (-.0155, .050, .076, .02, .0170), (.0155, .048, .072, -.03, .0170), (.0455, .038, .056, -.10, .0160), (.046, -.036, .072, -.62, .0185)):
        cu = r.uniform(-.05, .16)
        for i in range(14):
            t = i / 13; an = a + cu * t * (.6 if y0 > 0 else -1.2); d = L * t
            ball(x - math.sin(an) * d, y0 + math.cos(an) * d, .018 + .010 * math.sin(t * 2.4) * r.uniform(.9, 1.1), w * (1 - .07 * t), w * .9, w * .80)
    me = bpy.data.meshes.new("glove"); bm.to_mesh(me); bm.free(); o = obj("glove", me, glove_cloth(), M)
    m = o.modifiers.new("r", "REMESH"); m.mode = "VOXEL"; m.voxel_size = .0020; m.use_smooth_shade = True
    s = o.modifiers.new("s", "SMOOTH"); s.factor = .5; s.iterations = 5
    tx = bpy.data.textures.new("crease", "CLOUDS"); tx.noise_scale = .030; tx.noise_depth = 2
    d = o.modifiers.new("d", "DISPLACE"); d.texture = tx; d.strength = .007; d.mid_level = .5; d.texture_coords = "LOCAL"
    return o


@mat
def linen():
    g = G("linen"); v = g.n("TexCoord").outputs["Object"]; n = g.noise(g.scale(v, (420, 420, 420)), 1, 2); b = g.noise(v, 3, 3)
    c = g.mix(b, (.82, .82, .80), (.76, .76, .745)); p = g.n("BsdfPrincipled", Base_Color=c, Roughness=.85, Normal=g.bump(n, .0008, .4)); t = g.n("BsdfTranslucent", Color=c)
    return g.end(g.n("MixShader", i0=.28, i1=p.outputs[0], i2=t.outputs[0]).outputs[0])


KINDS = {
    "letter": lambda M, r: f_doc(M, "letter", r=r), "letter2": lambda M, r: f_doc(M, "letter2", r=r), "report": lambda M, r: f_doc(M, "report", .07, r),
    "ledger": lambda M, r: f_doc(M, "ledger", .06, r), "blueprint": lambda M, r: f_doc(M, "blueprint", .06, r, back=(.30, .42, .56)),
    "lake": lambda M, r: f_photo(M, "lake", r), "beach": lambda M, r: f_photo(M, "beach", r), "night": lambda M, r: f_photo(M, "night", r),
    "hills": lambda M, r: f_photo(M, "hills", r),
    "manila": lambda M, r: f_folder(M, "manila", r), "slate": lambda M, r: f_folder(M, "slate", r), "sage": lambda M, r: f_folder(M, "sage", r), "kraft": lambda M, r: f_folder(M, "kraft", r),
    "teal": lambda M, r: f_folder(M, "teal", r), **{k: (lambda M, r, k=k: f_photo(M, k, r)) for k in PRINTS},
    "record1": lambda M, r: f_record(M, "sleeve1", r), "record2": lambda M, r: f_record(M, "sleeve2", r), "disc": lambda M, r: f_disc(M, r),
    "parcel": lambda M, r: f_parcel(M, r), "reel": lambda M, r: f_reel(M, r), "notebook": lambda M, r: f_notebook(M, r), "runaway": lambda M, r: f_runaway(M, r),
}


def lay(kind, x, y, rz=0, z=.024, tilt=(0, 0), r=R, base=None):
    """Puts a file on the lawn; returns what lawn(flat=...) needs to press the grass under it."""
    M = (base or Matrix()) @ T(x, y, z, tilt[0], tilt[1], rz); e, hx, hy = KINDS[kind](M, r)
    return M, hx, hy


# ---------- light and camera ----------
def world(top, horizon, strength):
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; t = w.node_tree; t.nodes.clear()
    o = t.nodes.new("ShaderNodeOutputWorld"); b = t.nodes.new("ShaderNodeBackground"); b.inputs[1].default_value = strength
    c = t.nodes.new("ShaderNodeTexCoord"); s = t.nodes.new("ShaderNodeSeparateXYZ"); r = t.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].color = (*horizon, 1); r.color_ramp.elements[1].color = (*top, 1); r.color_ramp.elements[1].position = .7
    t.links.new(c.outputs["Generated"], s.inputs[0]); t.links.new(s.outputs[2], r.inputs[0]); t.links.new(r.outputs[0], b.inputs[0]); t.links.new(b.outputs[0], o.inputs[0])


def sun(az, el, power, color, angle):
    """az: where the sun stands, degrees counter-clockwise from +x."""
    L = bpy.data.lights.new("sun", "SUN"); L.energy = power; L.color = color; L.angle = math.radians(angle)
    o = bpy.data.objects.new("sun", L); COL.objects.link(o); a, e = math.radians(az), math.radians(el)
    o.rotation_euler = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))).to_track_quat('Z', 'Y').to_euler()


def light(time, az=205, el=36, day=1.0):
    sc = bpy.context.scene
    if time == "day":
        world((.16, .32, .72), (.62, .70, .78), .95 * day); sun(az, el, 5.6 * day, (1, .83, .60), 1.6)
    else:
        world((.050, .105, .34), (.20, .25, .50), 1.15); sun(140, 38, .42, (.42, .58, 1), 12)


def tree_shade(spots, dist=7.5, az=205, el=33, seed=5):
    """Leaves of a tree outside the picture; only their shade is seen. spots: (x, y, radius) on the lawn."""
    r = np.random.default_rng(seed); a, e = math.radians(az), math.radians(el); d = np.array([math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)])
    V, F = [], []
    for x, y, rad in spots:
        for _ in range(int(60 * rad * rad)):                       # twigs, each with a bunch of leaves
            q = rad * math.sqrt(r.random()); t = r.uniform(0, math.tau); c = np.array([x + q * math.cos(t), y + q * math.sin(t), 0]) + d * (dist + r.normal(0, .5))
            for _ in range(16):
                p = c + r.normal(0, .13, 3); u = r.normal(0, 1, 3); u /= np.linalg.norm(u); v = np.cross(u, r.normal(0, 1, 3)); v /= np.linalg.norm(v); b = len(V)
                V += [tuple(p - u * .06), tuple(p + v * .032), tuple(p + u * .06), tuple(p - v * .032)]; F.append((b, b + 1, b + 2, b + 3))
    me = bpy.data.meshes.new("leaves"); me.from_pydata(V, [], F); o = obj("leaves", me, plain((.05, .12, .02), .6)); o.visible_camera = False; o.visible_glossy = False


def camera(target, pitch, width, lens=50, yaw=0, ortho=None):
    c = bpy.data.cameras.new("cam"); o = bpy.data.objects.new("cam", c); COL.objects.link(o); bpy.context.scene.camera = o
    c.lens = lens; c.sensor_width = 36; c.sensor_fit = "HORIZONTAL"; d = width * lens / 36
    p, y = math.radians(pitch), math.radians(yaw); v = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    o.location = Vector(target) + v * d; o.rotation_euler = v.to_track_quat('Z', 'Y').to_euler()
    if ortho:
        c.type = "ORTHO"; c.ortho_scale = ortho
    return o

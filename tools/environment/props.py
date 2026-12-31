"""Harbor props: barrels, crates, lanterns, the market stall, Nell's radio, fishing boat, fences, instruments."""

import math

import bpy  # noqa: F401
from mathutils import Matrix, Vector

from envkit import Asset, bmesh, box, hexc, lathe, leaf, mix, n3, shade, tube
from terrain import BRASS, CRYSTAL, DARK, IRON, TIMBER, _gem

ROPE = hexc("c9ad78")
CANVAS, RED, TEAL = hexc("efe3c8"), hexc("c4493c"), hexc("3f8f8b")
WICKER = hexc("b88a4e")


def _wood(tone, rng):
    t = shade(tone, rng.uniform(0.86, 1.08))
    return lambda p, n: shade(t, 0.9 + 0.12 * n3((p.x * 0.4, p.y * 3, p.z * 0.4), 4, 3))


def barrel(aid, height=1.0, radius=0.38, staves=14):
    a = Asset(aid)
    r = a.rng
    bulge = radius * 1.12
    prof = [(radius, 0.0), (radius * 1.07, height * 0.2), (bulge, height * 0.5), (radius * 1.07, height * 0.8), (radius, height)]
    for i in range(staves):
        a0 = 2 * math.pi * i / staves + 0.01
        a1 = 2 * math.pi * (i + 1) / staves - 0.01
        a.add(lathe(prof, 2, a0, a1), "Timber", _wood(mix(TIMBER, hexc("9a6a40"), r.random()), r))
    a.add(lathe([(0, height - 0.05), (radius * 0.96, height - 0.05)], staves), "DarkWood", shade(DARK, 1.1))
    for y in (0.12, 0.3, 0.7, 0.88):
        rr = radius + (bulge - radius) * math.sin(math.pi * y) + 0.012
        a.add(lathe([(rr, (y - 0.03) * height), (rr + 0.008, y * height), (rr, (y + 0.03) * height)], staves), "Iron", IRON)
    return a


def crate(aid, size=(0.8, 0.8, 0.8)):
    a = Asset(aid)
    r = a.rng
    w, h, d = size
    t = 0.035
    planks = 3
    for face in range(4):
        yaw = face * math.pi / 2
        span = w if face % 2 == 0 else d
        depth = d if face % 2 == 0 else w
        m = Matrix.Rotation(yaw, 4, "Y") @ Matrix.Translation((0, 0, -depth / 2 + t / 2))
        for k in range(planks):
            ph = h / planks
            a.add(box((span - 0.1, ph - 0.02, t), (0, ph * (k + 0.5), 0), bevel=0.01, segments=1), "Timber",
                  _wood(TIMBER, r), matrix=m)
        for sx in (-1, 1):
            a.add(box((0.08, h, t + 0.02), (sx * (span / 2 - 0.04), h / 2, -0.012), bevel=0.012, segments=1), "DarkWood",
                  _wood(DARK, r), matrix=m)
            for y in (0.08, h - 0.08):
                a.add(box((0.025, 0.025, 0.02), (sx * (span / 2 - 0.04), y, -0.035)), "Iron", IRON, matrix=m)
        brace = math.atan2(h - 0.2, span - 0.2)
        a.add(box((math.hypot(span - 0.2, h - 0.2), 0.07, t), bevel=0.01, segments=1), "DarkWood", _wood(DARK, r),
              matrix=m @ Matrix.Translation((0, h / 2, -0.03)) @ Matrix.Rotation(brace, 4, "Z"))
    for k in range(4):
        a.add(box((w - 0.04, t, d / 4 - 0.02), (0, h - t / 2, -d / 2 + d / 8 + k * d / 4), bevel=0.01, segments=1), "Timber",
              _wood(TIMBER, r))
    return a


def _lantern_head(a, at, scale=1.0):
    s = scale
    x, y, z = at
    a.add(lathe([(0.1 * s, 0), (0.13 * s, 0.03 * s), (0.11 * s, 0.05 * s), (0, 0.06 * s)], 8, center=(x, y, z)), "Iron", IRON)
    for k in range(4):
        ang = math.pi / 4 + k * math.pi / 2
        px, pz = math.cos(ang) * 0.12 * s, math.sin(ang) * 0.12 * s
        a.add(box((0.022 * s, 0.32 * s, 0.022 * s), (x + px, y + 0.21 * s, z + pz)), "Iron", IRON)
    a.add(lathe([(0.115 * s, 0.05 * s), (0.115 * s, 0.37 * s)], 4, a0=math.pi / 4, a1=math.pi / 4 + 2 * math.pi,
                center=(x, y, z)), "Glass", hexc("f6d39a"))
    a.add(lathe([(0, 0.08 * s), (0.05 * s, 0.14 * s), (0.04 * s, 0.26 * s), (0, 0.32 * s)], 8, center=(x, y, z)), "Lamp",
          hexc("ffc070"))
    a.add(lathe([(0.17 * s, 0.37 * s), (0.18 * s, 0.4 * s), (0.08 * s, 0.52 * s), (0.04 * s, 0.56 * s), (0.05 * s, 0.6 * s),
                 (0, 0.66 * s)], 8, center=(x, y, z)), "Iron", IRON)
    a.add(lathe([(0.025 * s, 0.64 * s), (0.04 * s, 0.68 * s), (0, 0.73 * s)], 8, center=(x, y, z)), "Brass", BRASS)


def lamp_post(aid):
    a = Asset(aid)
    a.add(lathe([(0.26, 0), (0.26, 0.08), (0.2, 0.14), (0.16, 0.3), (0.11, 0.38), (0.08, 0.44)], 8), "Iron", IRON)
    a.add(lathe([(0.075, 0.44), (0.06, 1.6), (0.05, 2.45)], 8), "Iron", IRON, smooth=False)
    for y in (0.9, 2.3):
        a.add(lathe([(0.06, y - 0.03), (0.09, y), (0.06, y + 0.03)], 8), "Brass", BRASS)
    # Scrolled arm curling out to hold the lantern.
    pts = [Vector((0, 2.45, 0))]
    for k in range(1, 12):
        t = k / 11
        pts.append(Vector((math.sin(t * math.pi * 0.9) * 0.45, 2.45 + t * 0.35 - (t ** 3) * 0.1, 0)))
    a.add(tube(pts, 0.03, sides=6), "Iron", IRON)
    curl = [Vector((0.1 + math.cos(t) * 0.09, 2.38 + math.sin(t) * 0.09, 0)) for t in [i * 0.5 for i in range(12)]]
    a.add(tube(curl, 0.018, sides=5), "Iron", IRON)
    a.add(tube([Vector((0.45, 2.68, 0)), Vector((0.45, 2.55, 0))], 0.012, sides=4), "Iron", IRON)
    _lantern_head(a, (0.45, 1.88, 0), scale=1.05)
    return a


def wall_lantern(aid):
    a = Asset(aid)
    a.add(box((0.16, 0.26, 0.04), (0, 0, 0.02), bevel=0.012, segments=1), "Iron", IRON)
    pts = [Vector((0, 0.06, 0)), Vector((0, 0.1, -0.2)), Vector((0, 0.06, -0.36)), Vector((0, -0.02, -0.38))]
    a.add(tube(pts, 0.02, sides=5), "Iron", IRON)
    _lantern_head(a, (0, -0.5, -0.38), scale=0.7)
    return a


def market_stall(aid, width=3.8, depth=1.6):
    """Timber frame, plank counter, sagging striped canopy with scalloped valance, baskets of produce, bunting."""
    a = Asset(aid)
    r = a.rng
    hw = width / 2
    for x in (-hw, hw):
        for z, top in ((-depth / 2, 2.75), (depth / 2, 2.35)):
            a.add(box((0.12, top, 0.12), (x, top / 2, z), bevel=0.02, segments=2), "DarkWood", _wood(DARK, r))
    a.add(box((width - 0.2, 1.0, 0.05), (0, 0.5, -0.62), bevel=0.01, segments=1), "Timber", _wood(TIMBER, r))
    for k in range(9):
        x = -hw + 0.2 + k * (width - 0.4) / 8
        a.add(box((0.05, 1.02, 0.03), (x, 0.51, -0.66), bevel=0.008, segments=1), "DarkWood", _wood(DARK, r))
    a.add(box((width + 0.1, 0.07, 1.4), (0, 1.06, -0.05), bevel=0.02, segments=2), "Timber", _wood(mix(TIMBER, CANVAS, 0.15), r))
    a.add(box((width - 0.2, 1.0, 1.2), (0, 0.5, 0.0)), "DarkWood", shade(DARK, 0.6))

    # Canopy: a cloth grid sagging between the frame rails, striped per column.
    cols, rows = 16, 6
    bm = bmesh.new()
    grid = []
    for j in range(rows + 1):
        v = j / rows
        row = []
        for i in range(cols + 1):
            u = i / cols
            x = -hw - 0.1 + (width + 0.2) * u
            z = -depth / 2 - 0.25 + (depth + 0.3) * v
            y = 2.8 - 0.45 * v - 0.12 * math.sin(math.pi * u) * math.sin(math.pi * v) - 0.03 * math.sin(u * math.pi * 8)
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(cols):
            f = bm.faces.new([grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]])
            f.material_index = i % 2
    stripes = lambda p, n: RED if int((p.x + hw + 0.1) / ((width + 0.2) / cols)) % 2 == 0 else CANVAS  # noqa: E731
    a.add(bm, "Fabric", stripes)
    # Scalloped valance flaps along the front edge.
    for i in range(cols):
        x0 = -hw - 0.1 + (width + 0.2) * i / cols
        x1 = x0 + (width + 0.2) / cols
        fb = bmesh.new()
        top_l, top_r = fb.verts.new((x0, 2.8, -depth / 2 - 0.26)), fb.verts.new((x1, 2.8, -depth / 2 - 0.26))
        arc = [fb.verts.new((x0 + (x1 - x0) * t, 2.56 - 0.07 * math.sin(math.pi * t), -depth / 2 - 0.27)) for t in (1.0, 0.75, 0.5, 0.25, 0.0)]
        fb.faces.new([top_l, top_r] + arc)
        a.add(fb, "Fabric", RED if i % 2 == 0 else CANVAS)
    # Bunting along a catenary under the canopy front.
    pts = [Vector((-hw + width * t, 2.42 - 0.18 * math.sin(math.pi * t), -depth / 2 - 0.05)) for t in [k / 12 for k in range(13)]]
    a.add(tube(pts, 0.008, sides=4, cap=False), "Rope", ROPE)
    for k in range(12):
        p = pts[k].lerp(pts[k + 1], 0.5)
        fb = bmesh.new()
        fb.faces.new([fb.verts.new(p + Vector((-0.08, 0, 0))), fb.verts.new(p + Vector((0.08, 0, 0))), fb.verts.new(p + Vector((0, -0.18, 0)))])
        a.add(fb, "Fabric", (TEAL, hexc("e8b84a"), RED)[k % 3])

    produce = [("Produce", hexc("c8322c")), ("Produce", hexc("e88a2a")), ("Foliage", hexc("7fb04a")), ("Produce", hexc("e6c24a"))]
    for i in range(5):
        bx = -hw + 0.55 + i * (width - 1.1) / 4
        a.add(lathe([(0.0, 1.1), (0.2, 1.1), (0.26, 1.18), (0.25, 1.2), (0.27, 1.26), (0.25, 1.28), (0.27, 1.32)], 14,
                    center=(bx, 0, -0.1)), "Wicker", lambda p, n: shade(WICKER, 0.85 + 0.2 * (math.sin(p.y * 120) > 0)))
        mat, tone = produce[i % len(produce)]
        for k in range(7):
            ang, rad = r.uniform(0, math.tau), r.uniform(0, 0.15)
            c = (bx + math.cos(ang) * rad, 1.32 + r.uniform(0, 0.05) + (0.06 if k == 6 else 0), -0.1 + math.sin(ang) * rad)
            fr = lathe([(0, -0.07), (0.05, -0.06), (0.075, -0.01), (0.07, 0.03), (0.04, 0.06), (0.012, 0.05), (0, 0.055)], 8, center=c)
            a.add(fr, mat, shade(tone, r.uniform(0.85, 1.1)))
    # A brass scale on the counter.
    a.add(lathe([(0.12, 1.1), (0.1, 1.13), (0.03, 1.15), (0.02, 1.45)], 10, center=(hw - 0.35, 0, -0.35)), "Brass", BRASS)
    for sx in (-1, 1):
        a.add(lathe([(0, 1.32), (0.09, 1.33), (0.1, 1.36)], 10, center=(hw - 0.35 + sx * 0.18, 0, -0.35)), "Brass", BRASS)
    a.add(box((0.42, 0.02, 0.02), (hw - 0.35, 1.45, -0.35)), "Brass", BRASS)
    # Hanging garlic/herb bundles from the back rail.
    for k in range(5):
        x = -hw + 0.4 + k * 0.7
        a.add(tube([Vector((x, 2.4, 0.5)), Vector((x, 2.15, 0.5))], 0.008, sides=4), "Rope", ROPE)
        a.add(lathe([(0, 1.95), (0.07, 2.02), (0.05, 2.12), (0, 2.16)], 6, center=(x, 0, 0.5)),
              "Foliage" if k % 2 else "Produce", hexc("6f9a44") if k % 2 else hexc("efe6d0"))
    return a


def sack(aid):
    a = Asset(aid)
    a.add(lathe([(0, 0), (0.24, 0.02), (0.3, 0.22), (0.27, 0.45), (0.13, 0.58), (0.08, 0.62), (0.13, 0.7), (0, 0.66)], 10),
          "Fabric", lambda p, n: shade(hexc("c8a97a"), 0.88 + 0.1 * n3(p, 6, 3)))
    a.add(lathe([(0.085, 0.58), (0.095, 0.6), (0.085, 0.62)], 10), "Rope", ROPE)
    return a


def radio(aid):
    """Nell's field radio: wooden case with brass guards, speaker rings, crystal indicators, dials,
    knurled knobs, telescopic antenna with a crystal tip and a crystal power cell on a cable."""
    a = Asset(aid)
    w, h, d = 1.0, 0.6, 0.55
    a.add(box((w, h, d), (0, h / 2, 0), bevel=0.06, segments=3), "DarkWood", lambda p, n: shade(DARK, 0.85 + 0.1 * n3(p, 4, 2)))
    for sx in (-1, 1):
        for sy in (0.04, h - 0.04):
            a.add(box((0.12, 0.08, d + 0.03), (sx * (w / 2 - 0.04), sy, 0), bevel=0.02), "Brass", BRASS)
    a.add(box((w - 0.14, h - 0.14, 0.03), (0, h / 2, -d / 2 - 0.005), bevel=0.012, segments=1), "Brass", shade(BRASS, 0.75))
    m = Matrix.Translation((-0.22, h / 2, -d / 2 - 0.02)) @ Matrix.Rotation(-math.pi / 2, 4, "X")
    for k, rad in enumerate((0.16, 0.12, 0.08)):
        a.add(lathe([(rad, 0), (rad + 0.012, 0.012), (rad + 0.024, 0)], 18), "Brass", BRASS, matrix=m)
    a.add(lathe([(0, -0.01), (0.04, 0)], 12), "Iron", IRON, matrix=m)
    for k, (dx, dy) in enumerate(((0.18, 0.36), (0.36, 0.36))):
        dm = Matrix.Translation((dx, dy, -d / 2 - 0.02)) @ Matrix.Rotation(-math.pi / 2, 4, "X")
        a.add(lathe([(0.075, 0), (0.08, 0.02), (0.06, 0.03)], 14), "Brass", BRASS, matrix=dm)
        a.add(lathe([(0, 0.022), (0.06, 0.022)], 14), "Glass", hexc("f4e3b8"), matrix=dm)
        a.add(box((0.006, 0.05, 0.006), (dx + 0.01, dy + 0.02, -d / 2 - 0.05)), "Iron", IRON)
    for k in range(3):
        km = Matrix.Translation((0.08 + k * 0.14, 0.14, -d / 2 - 0.02)) @ Matrix.Rotation(-math.pi / 2, 4, "X")
        prof = [(0.035, 0), (0.035, 0.05), (0.028, 0.06), (0, 0.062)]
        a.add(lathe(prof, 12), "Iron", lambda p, n: shade(IRON, 1.4 if n3(p, 60, 1) > 0 else 1.0), matrix=km, smooth=False)
    for k in range(3):
        a.add(_gem(0.022, 0.02), "Crystal", CRYSTAL, matrix=Matrix.Translation((-0.38 + k * 0.08, 0.52, -d / 2 - 0.03)))
    handle = [Vector((-0.3 + 0.6 * t, h + 0.04 + math.sin(math.pi * t) * 0.14, 0)) for t in [k / 8 for k in range(9)]]
    a.add(tube(handle, 0.022, sides=6), "Leather", hexc("6b4128"))
    segs = [(0.022, 0.0, 0.25), (0.016, 0.25, 0.5), (0.011, 0.5, 0.8)]
    for rad, y0, y1 in segs:
        a.add(lathe([(rad, y0), (rad, y1), (rad * 1.5, y1), (rad * 1.5, y1 + 0.02)], 6, center=(0.4, h, 0.18)), "Brass", BRASS)
    for k in range(3):
        ang = k * 2 * math.pi / 3
        a.add(tube([Vector((0.4, h + 0.82, 0.18)), Vector((0.4 + math.cos(ang) * 0.04, h + 0.9, 0.18 + math.sin(ang) * 0.04))],
                   0.006, sides=4), "Brass", BRASS)
    a.add(lathe([(0, 0), (0.035, 0.03), (0.03, 0.1), (0, 0.15)], 6, center=(0.4, h + 0.84, 0.18)), "Crystal", CRYSTAL, smooth=False)
    # Ancient crystal power cell on the ground, joined by a cable.
    cell = (0.85, 0.0, 0.1)
    a.add(lathe([(0.14, 0), (0.15, 0.04), (0.13, 0.06), (0.13, 0.32), (0.15, 0.34), (0.15, 0.38), (0.06, 0.42), (0, 0.43)], 12,
                center=cell), "Brass", BRASS)
    for k in range(4):
        ang = k * math.pi / 2 + math.pi / 4
        a.add(box((0.05, 0.18, 0.02), (cell[0] + math.cos(ang) * 0.13, 0.2, cell[2] + math.sin(ang) * 0.13), bevel=0.008, segments=1),
              "Crystal", CRYSTAL, matrix=None)
    cable = [Vector((0.5, 0.12, 0.1)), Vector((0.6, 0.02, 0.05)), Vector((0.7, -0.6, 0.0)), Vector((0.75, -0.62, 0.1)),
             Vector((0.82, -0.6, 0.12))]
    cable = [Vector((p.x, max(p.y, 0.02) if i < 2 else 0.03, p.z)) for i, p in enumerate(cable)]
    a.add(tube(cable, 0.018, sides=6), "Leather", hexc("2c2a30"))
    return a


def boat(aid, length=4.4, beam=1.6):
    """Lofted plank-built hull with painted strakes, thwarts, stem post, mast, bellied sail, rigging and gear."""
    a = Asset(aid)
    r = a.rng
    stations, around = 14, 6
    half = length / 2
    outer, inner = [], []
    bm = bmesh.new()
    for s in range(stations + 1):
        t = s / stations
        z = -half + length * t
        k = math.sin(math.pi * t) ** (0.6 if t > 0.5 else 0.8)
        hw = beam / 2 * max(k, 0.02)
        sheer = 0.62 + 0.22 * (2 * t - 1) ** 4
        keel = -0.15 + 0.12 * (2 * t - 1) ** 2
        ring_o, ring_i = [], []
        for j in range(around + 1):
            u = j / around  # 0 = keel, 1 = gunwale
            ang = u * math.pi / 2
            x = hw * math.sin(ang)
            y = keel + (sheer - keel) * (1 - math.cos(ang)) ** 1.1
            ring_o.append((x, y, z))
            ring_i.append((max(x - 0.04, 0.0) if x > 0.05 else x * 0.4, y + (0.04 if j == 0 else 0.0), z))
        outer.append(ring_o)
        inner.append(ring_i)
    for side in (1, -1):
        ov = [[bm.verts.new((side * x, y, z)) for x, y, z in ring] for ring in outer]
        iv = [[bm.verts.new((side * x, y, z)) for x, y, z in ring] for ring in inner]
        for s in range(stations):
            for j in range(around):
                fo = [ov[s][j], ov[s + 1][j], ov[s + 1][j + 1], ov[s][j + 1]]
                fi = [iv[s][j + 1], iv[s + 1][j + 1], iv[s + 1][j], iv[s][j]]
                if side < 0:
                    fo.reverse()
                    fi.reverse()
                bm.faces.new(fo).material_index = j
                bm.faces.new(fi)
            top = [ov[s][around], ov[s + 1][around], iv[s + 1][around], iv[s][around]]
            bm.faces.new(top if side < 0 else list(reversed(top)))
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

    sheer_paint, strake_paint = hexc("2f7f86"), hexc("e2d4b4")
    boot, antifoul, bare = hexc("f2ece0"), hexc("7a3428"), hexc("8a6248")

    def hull_col(p, n):
        y = p.y
        wear = n3(p, 7, 13)
        if y < 0.03:
            # Antifouling below the waterline, with a darker weed shadow toward the keel.
            return mix(antifoul, hexc("3e3a2a"), max(0.0, min(1.0, (0.0 - y) / 0.15)) * 0.6)
        if y < 0.09:
            return boot
        if y > 0.5:
            c = sheer_paint
            # Rubbing wear along the gunwale where lines and fenders chafe.
            if y > 0.62 and wear > 0.1:
                c = mix(c, bare, 0.6)
        else:
            band = int((y + 0.2) / 0.11) % 2
            c = shade(strake_paint, 0.9 if band else 1.0)
            if wear > 0.35:
                c = mix(c, bare, 0.45)
        # Faint rust-and-salt streaking runs down from the sheer.
        return shade(c, 0.93 + 0.07 * n3((p.x * 0.5, p.y * 6, p.z * 0.5), 1, 21))

    a.add(bm, "Paint", hull_col)
    a.add(box((0.08, 0.08, length * 0.96), (0, -0.16, 0), bevel=0.02), "DarkWood", DARK)
    stem = [Vector((0, -0.05 + 0.9 * math.sin(t * math.pi / 2) ** 2, half - 0.05 + 0.18 * math.sin(t * math.pi / 2))) for t in
            [k / 6 for k in range(7)]]
    a.add(tube(stem, 0.05, sides=6), "DarkWood", DARK)
    for z, w in ((-0.9, 1.3), (0.5, 1.35)):
        a.add(box((w, 0.05, 0.24), (0, 0.45, z), bevel=0.015, segments=1), "Timber", _wood(TIMBER, r))
    a.add(box((beam * 0.86, 0.04, length * 0.8), (0, 0.06, 0)), "DarkWood", shade(DARK, 0.8))
    a.add(lathe([(0.075, 0.0), (0.065, 2.2), (0.045, 3.4), (0.06, 3.45), (0, 3.5)], 8, center=(0, 0.1, 0.55)), "DarkWood", DARK)
    a.add(tube([Vector((0, 0.95, 0.55)), Vector((0, 0.9, -1.7))], 0.035, sides=6), "DarkWood", DARK)
    sb = bmesh.new()
    rows, cols = 6, 5
    grid = []
    for j in range(rows + 1):
        v = j / rows
        row = []
        for i in range(cols + 1):
            u = i / cols
            y = 1.0 + 2.35 * v * (1 - 0.55 * u)
            z = 0.5 - 2.15 * u * (1 - 0.6 * v)
            x = 0.32 * math.sin(math.pi * u) * math.sin(math.pi * min(1, v * 1.2) * 0.9)
            row.append(sb.verts.new((x, y, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(cols):
            sb.faces.new([grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]])
    # Seams read as soft horizontal panels; the foot is tea-stained from spray and the luff is cleaner.
    a.add(sb, "Fabric", lambda p, n: mix(shade(CANVAS, 0.9 + 0.08 * math.sin(p.y * 9)), hexc("c9b48c"),
                                         0.45 * max(0.0, 1.6 - p.y) / 0.6))
    for end in (Vector((0, 0.7, half + 0.1)), Vector((0, 0.75, -half + 0.05)), Vector((0.7, 0.62, 0.55)), Vector((-0.7, 0.62, 0.55))):
        a.add(tube([Vector((0, 3.5, 0.55)), end], 0.008, sides=4, cap=False), "Rope", ROPE)
    # Fishing gear: net heap, buoys, an oar, a crate.
    net = bmesh.new()
    bmesh.ops.create_icosphere(net, subdivisions=2, radius=0.32)
    for v in net.verts:
        v.co = Vector((v.co.x * 1.3, max(v.co.y, -0.05) * 0.45 + 0.18, v.co.z)) * (1 + 0.2 * n3(v.co, 6, 2))
    a.add(net, "Rope", lambda p, n: shade(hexc("6f8a7a"), 0.85 + 0.2 * (math.sin(p.x * 60) * math.sin(p.z * 60) > 0)),
          matrix=Matrix.Translation((0.1, 0.05, -1.35)))
    for k, (x, z) in enumerate(((0.55, -0.4), (-0.5, -0.1))):
        a.add(lathe([(0, 0.0), (0.09, 0.03), (0.1, 0.12), (0.07, 0.2), (0, 0.22)], 10, center=(x, 0.4, z)), "Produce",
              lambda p, n: hexc("d84b3a") if p.y < 0.52 else CANVAS)
    a.add(tube([Vector((0.45, 0.62, -1.6)), Vector((-0.35, 0.58, 1.1))], 0.025, sides=6), "Timber", _wood(TIMBER, r))
    return a


def fence(aid, length, post_gap=1.6):
    a = Asset(aid)
    r = a.rng
    posts = max(2, round(length / post_gap) + 1)
    for i in range(posts):
        z = length * i / (posts - 1)
        a.add(box((0.17, 1.0, 0.17), (0, 0.5, z), bevel=0.025, segments=2), "DarkWood", _wood(DARK, r))
        a.add(lathe([(0.12, 1.0), (0.12, 1.04), (0.06, 1.1), (0.05, 1.14), (0, 1.17)], 8, center=(0, 0, z)), "Brass", BRASS)
    for y in (0.42, 0.86):
        a.add(box((0.08, 0.1, length + 0.1), (0.03, y, length / 2), bevel=0.02, segments=2), "Timber", _wood(TIMBER, r))
    return a


def armillary(aid):
    """Navigation instrument: brass armillary rings on a stone pedestal around a dormant crystal."""
    a = Asset(aid)
    a.add(box((0.6, 0.9, 0.6), (0, 0.45, 0), bevel=0.06, segments=3), "Stone", hexc("b5aa98"))
    a.add(lathe([(0.12, 0.9), (0.06, 0.98), (0.05, 1.1), (0.1, 1.14)], 10), "Brass", BRASS)
    centre = Vector((0, 1.5, 0))
    for k, (rx, rz) in enumerate(((0, 0), (math.pi / 2, 0), (math.pi / 3, math.pi / 5))):
        ring = [centre + Matrix.Rotation(rz, 3, "Z") @ Matrix.Rotation(rx, 3, "X") @ Vector((math.cos(t) * 0.36, math.sin(t) * 0.36, 0))
                for t in [i * math.tau / 24 for i in range(25)]]
        a.add(tube(ring, 0.016, sides=5, cap=False), "Brass", BRASS)
    a.add(_gem(0.1, 0.12), "Crystal", CRYSTAL, matrix=Matrix.Translation(centre) @ Matrix.Rotation(math.pi / 2, 4, "X"))
    a.add(_gem(0.1, 0.12), "Crystal", CRYSTAL, matrix=Matrix.Translation(centre) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    return a


def dormant_engine(aid):
    """Ancient machinery outside the workshop: a geared brass housing cradling a dim crystal."""
    a = Asset(aid)
    a.add(box((1.1, 0.5, 0.8), (0, 0.25, 0), bevel=0.05), "Stone", hexc("a89f92"))
    gear_m = Matrix.Translation((0, 1.05, -0.05)) @ Matrix.Rotation(math.pi / 2, 4, "X")
    prof = []
    for k in range(32):
        rad = 0.5 if k % 4 < 2 else 0.44
        prof.append((rad, 0))
    a.add(lathe([(0.5, -0.05), (0.5, 0.05), (0.36, 0.05), (0.36, -0.05)], 24), "Brass", BRASS, matrix=gear_m)
    for k in range(12):
        ang = k * math.tau / 12
        a.add(box((0.09, 0.1, 0.08), (math.cos(ang) * 0.54, 1.05 + math.sin(ang) * 0.54, -0.05), bevel=0.01, segments=1), "Brass", BRASS)
    for k in range(4):
        ang = k * math.pi / 2 + math.pi / 4
        a.add(box((0.05, 0.4, 0.05), (math.cos(ang) * 0.2, 1.05 + math.sin(ang) * 0.2, -0.05)), "Iron", IRON,
              matrix=None)
    a.add(_gem(0.2, 0.28), "Crystal", shade(CRYSTAL, 0.55), matrix=Matrix.Translation((0, 1.05, -0.12)))
    for sx in (-1, 1):
        a.add(box((0.14, 0.7, 0.5), (sx * 0.5, 0.85, 0), bevel=0.03), "Iron", IRON)
    _ = prof, leaf
    return a


# ---------------------------------------------------------------- harbor storytelling (visual standard v1)

NET = hexc("6f7a6a")
FISH = (hexc("9fb2bd"), hexc("c7a88a"), hexc("8e9aa8"))
SIGN_PAINT = hexc("2f5f73")


def rope_coil(aid, radius=0.32, turns=5):
    """Flat coil of mooring rope with a loose tail."""
    a = Asset(aid)
    for k in range(turns):
        rr = radius - k * 0.045
        ring = [Vector((math.cos(t) * rr, 0.045 + (k % 2) * 0.01, math.sin(t) * rr))
                for t in [i * math.tau / 18 for i in range(19)]]
        a.add(tube(ring, 0.035, sides=6, cap=False), "Rope", shade(ROPE, 0.94 + 0.03 * k))
    tail = [Vector((radius, 0.04, 0)), Vector((radius + 0.18, 0.03, 0.1)), Vector((radius + 0.34, 0.03, 0.02))]
    a.add(tube(tail, 0.033, sides=6), "Rope", ROPE)
    return a


def mooring_bollard(aid):
    """Cast-iron bollard with a brass collar and a rope lashed around its waist."""
    a = Asset(aid)
    a.add(lathe([(0.2, 0), (0.2, 0.05), (0.15, 0.1), (0.13, 0.42), (0.18, 0.5), (0.19, 0.56), (0.12, 0.62), (0, 0.64)], 12),
          "Iron", IRON)
    a.add(lathe([(0.145, 0.28), (0.16, 0.31), (0.145, 0.34)], 12), "Brass", BRASS)
    ring = [Vector((math.cos(t) * 0.155, 0.2 + 0.015 * math.sin(3 * t), math.sin(t) * 0.155))
            for t in [i * math.tau / 16 for i in range(17)]]
    a.add(tube(ring, 0.03, sides=6, cap=False), "Rope", ROPE)
    return a


def net_rack(aid, width=2.2, height=1.6):
    """Timber drying rack with a sagging fishing net, cork floats and a coiled line."""
    a = Asset(aid)
    r = a.rng
    for sx in (-1, 1):
        a.add(box((0.1, height, 0.1), (sx * width / 2, height / 2, 0), bevel=0.015, segments=1), "Timber", _wood(TIMBER, r))
    a.add(box((width + 0.3, 0.08, 0.1), (0, height, 0), bevel=0.015, segments=1), "DarkWood", _wood(DARK, r))
    cols, rows = 11, 7
    grid = [[Vector((-width / 2 + 0.08 + (width - 0.16) * i / (cols - 1),
                     height - 0.05 - (height - 0.35) * j / (rows - 1) * (0.92 + 0.08 * math.sin(i)),
                     0.04 + 0.07 * math.sin(math.pi * j / (rows - 1)) * (1 - abs(i - cols / 2) / cols)))
             for j in range(rows)] for i in range(cols)]
    for i in range(cols):
        a.add(tube(grid[i], 0.009, sides=4, cap=False), "Rope", NET, wind=0.6)
    for j in range(rows):
        a.add(tube([grid[i][j] for i in range(cols)], 0.009, sides=4, cap=False), "Rope", NET, wind=0.6)
    for i in range(0, cols, 2):
        p = grid[i][rows - 1]
        a.add(lathe([(0, -0.05), (0.05, -0.03), (0.05, 0.03), (0, 0.05)], 8, center=(p.x, p.y, p.z)), "Timber",
              hexc("d59a52"), wind=0.6)
    return a


def fish_crate(aid):
    """Low slatted crate packed with the morning catch on ice."""
    a = Asset(aid)
    r = a.rng
    w, h, d = 0.9, 0.26, 0.6
    for sx in (-1, 1):
        a.add(box((0.04, h, d), (sx * (w / 2 - 0.02), h / 2, 0), bevel=0.008, segments=1), "Timber", _wood(TIMBER, r))
        a.add(box((w, h, 0.04), (0, h / 2, sx * (d / 2 - 0.02)), bevel=0.008, segments=1), "Timber", _wood(TIMBER, r))
    a.add(box((w - 0.08, 0.04, d - 0.08), (0, h - 0.08, 0)), "Glass", hexc("d6e8ee"))
    for k in range(7):
        x, z = -0.3 + 0.1 * k + r.uniform(-0.02, 0.02), r.uniform(-0.16, 0.16)
        yaw = r.uniform(-0.5, 0.5)
        body = lathe([(0, -0.17), (0.035, -0.12), (0.05, -0.02), (0.042, 0.08), (0.012, 0.16), (0.045, 0.21), (0, 0.22)], 8)
        a.add(body, "Produce", FISH[k % 3],
              matrix=Matrix.Translation((x, h - 0.03, z)) @ Matrix.Rotation(yaw, 4, "Y") @ Matrix.Rotation(math.pi / 2, 4, "X"))
    return a


def hanging_sign(aid, emblem="fish"):
    """Wrought bracket with a painted board hanging from two rings; the board swings in the wind."""
    a = Asset(aid)
    pts = [Vector((0, 0, 0)), Vector((0, 0, -0.75))]
    a.add(tube(pts, 0.025, sides=6), "Iron", IRON)
    a.add(tube([Vector((0, -0.25, 0)), Vector((0, -0.02, -0.5))], 0.018, sides=5), "Iron", IRON)
    for z in (-0.18, -0.62):
        a.add(tube([Vector((0, 0, z)), Vector((0, -0.12, z))], 0.01, sides=4), "Iron", IRON, chunk="board", wind=1.0)
    a.add(box((0.06, 0.42, 0.56), (0, -0.33, -0.4), bevel=0.02, segments=2), "Timber", SIGN_PAINT, chunk="board", wind=1.0)
    a.add(box((0.075, 0.36, 0.48), (0, -0.33, -0.4), bevel=0.01, segments=1), "Brass", BRASS, chunk="board", wind=1.0)
    a.add(box((0.085, 0.3, 0.42), (0, -0.33, -0.4), bevel=0.01, segments=1), "Timber", SIGN_PAINT, chunk="board", wind=1.0)
    if emblem == "fish":
        fish = lathe([(0, -0.14), (0.05, -0.06), (0.06, 0.03), (0.015, 0.1), (0.05, 0.15), (0, 0.16)], 8)
        a.add(fish, "Brass", BRASS, chunk="board", wind=1.0,
              matrix=Matrix.Translation((0.05, -0.33, -0.4)) @ Matrix.Rotation(math.pi / 2, 4, "Y") @ Matrix.Rotation(math.pi / 2, 4, "X")
              @ Matrix.Scale(1.0, 4, (1, 0, 0)) @ Matrix.Scale(0.35, 4, (0, 0, 1)))
    return a


def conduit_pylon(aid):
    """Signal-age relay post: stone footing, brass conduit column, iron cage around a softly lit crystal node."""
    a = Asset(aid)
    a.add(box((0.5, 0.3, 0.5), (0, 0.15, 0), bevel=0.05, segments=2), "Stone", hexc("a79d90"))
    a.add(lathe([(0.09, 0.3), (0.08, 1.35), (0.11, 1.4), (0.11, 1.46), (0.07, 1.5)], 10), "Brass", BRASS)
    for y in (0.55, 0.95):
        a.add(lathe([(0.1, y - 0.03), (0.12, y), (0.1, y + 0.03)], 10), "Iron", IRON)
    for k in range(4):
        ang = k * math.pi / 2 + math.pi / 4
        a.add(tube([Vector((math.cos(ang) * 0.06, 1.5, math.sin(ang) * 0.06)),
                    Vector((math.cos(ang) * 0.13, 1.68, math.sin(ang) * 0.13)),
                    Vector((0, 1.92, 0))], 0.012, sides=4), "Iron", IRON)
    a.add(_gem(0.08, 0.16), "Crystal", CRYSTAL, matrix=Matrix.Translation((0, 1.72, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "X"))
    cable = [Vector((0.08, 0.32, 0)), Vector((0.3, 0.05, 0.05)), Vector((0.7, 0.02, 0.1))]
    a.add(tube(cable, 0.022, sides=5), "Leather", hexc("3b3036"))
    return a

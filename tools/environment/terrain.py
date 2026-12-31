"""Ground, masonry, stairs, the signal arch, the pier and shoreline rocks."""

import math

import bpy  # noqa: F401 - loads bmesh/mathutils
from mathutils import Matrix, Vector

from envkit import Asset, box, hexc, lathe, mix, n3, prism, rock, shade, tube

STONE = [hexc(c) for c in ("b9b0a2", "a9a49d", "c3b59f", "a0a5aa", "b7a596", "acb1aa", "c9bba6")]
PAVING_BASE = hexc("b8aa98")
MOSS, MOSS_LIGHT = hexc("5f7f34"), hexc("8ea24b")
SOIL, MORTAR = hexc("4b3c31"), hexc("6e655c")
# Visual standard v2: paving is calm, light and zoned. Grout sits ~65% lighter than the old
# soil joints so courses read as soft seams, never as a dark grid.
GROUT = hexc("bdb09f")
PAVING = {
    # Sandstone is pre-desaturated: the warm dusk key light adds the orange back on screen.
    "market": [hexc(c) for c in ("d9cbb4", "d2c3ab", "ddd0ba", "d5c7b0")],      # warm sandstone
    "residential": [hexc(c) for c in ("ddd3c2", "d4cab9", "e1d8c8", "cfc7b8")],  # pale limestone
    "harbor": [hexc(c) for c in ("c3c1b8", "b9b9b2", "c8c4b9", "b4b6b1")],       # sea-washed limestone
}
TERRACOTTA = [hexc(c) for c in ("cfae9c", "c9a796", "d3b4a3")]
BORDER = {"market": hexc("c3a593"), "residential": hexc("c2b49e"), "harbor": hexc("a7a59d")}
STAIN = hexc("3f4a3c")
CRYSTAL = hexc("5fe3d8")
BRASS, IRON = hexc("c99a3e"), hexc("34333a")
TIMBER, DARK = hexc("8a5a36"), hexc("5b3b27")


def _quad(x0, x1, z0, z1, y):
    from envkit import bmesh  # local import keeps module order explicit
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in ((x0, y, z0), (x0, y, z1), (x1, y, z1), (x1, y, z0))]
    bm.faces.new(vs)
    return bm


def _seg_dist(p, a, b):
    ab, ap = b - a, p - a
    t = max(0.0, min(1.0, ap.dot(ab) / max(ab.dot(ab), 1e-9)))
    return (ap - ab * t).length


def cobble_field(aid, x0, x1, z0, z1, top, paths=(), mossy_edges=(), chunk=4.0, zone="residential", border=()):
    """Softly bevelled coursed paving with worn paths, restrained moss and light grout.

    paths: [((xa, za), (xb, zb), width)] polished walking lines. mossy_edges / border: 'x0','x1','z0','z1'.
    zone: palette name, or fn(x, z) -> palette name, so one field can shift from homes to market.
    border: edges finished with a band of long kerb slabs in the zone's border tone.
    """
    a = Asset(aid)
    r = a.rng
    zone_at = zone if callable(zone) else (lambda _x, _z: zone)
    path_segs = [(Vector((pa[0], pa[1])), Vector((pb[0], pb[1])), w) for pa, pb, w in paths]

    def wear(x, z):
        best = 0.0
        for pa, pb, w in path_segs:
            d = _seg_dist(Vector((x, z)), pa, pb)
            best = max(best, 1.0 - d / w)
        return max(0.0, best)

    def edge_dist(x, z):
        d = 9.0
        for e in mossy_edges:
            d = min(d, {"x0": x - x0, "x1": x1 - x, "z0": z - z0, "z1": z1 - z}[e])
        return d

    # Visual standard v2: large, flat, softly bevelled slabs. Height jitter <= 9 mm, tilt <= 0.8%,
    # tone spread ~5%, so the ground reads as one calm surface and characters stay the focus.
    gap = 0.035

    def lay(x, z, w, h, tone):
        cx, cz = x + w / 2, z + h / 2
        worn = wear(cx, cz)
        pts = []
        corners = [(x + gap, z + gap, 1, 1), (x + w - gap, z + gap, -1, 1),
                   (x + w - gap, z + h - gap, -1, -1), (x + gap, z + h - gap, 1, -1)]
        for i, (px, pz, sx, sz) in enumerate(corners):
            c = r.uniform(0.07, 0.11)
            j = lambda: r.uniform(-0.005, 0.005)  # noqa: E731
            # Rounded corners: two points per corner, ordered around the outline.
            first = (px, pz + sz * c) if i % 2 == 0 else (px + sx * c, pz)
            second = (px + sx * c, pz) if i % 2 == 0 else (px, pz + sz * c)
            pts += [(first[0] + j(), first[1] + j()), (second[0] + j(), second[1] + j())]
        height = top + r.uniform(0.004, 0.009) * (1 - 0.6 * worn)
        slope = (r.uniform(-0.008, 0.008), r.uniform(-0.008, 0.008))
        moss_amt = max(0.0, 1 - edge_dist(cx, cz) / 0.7) * (0.5 + 0.5 * n3((cx, 0, cz), 1.7, 3))

        def col(p, n, tone=tone, worn=worn, moss_amt=moss_amt, stone_h=height):
            c = shade(tone, 0.985 + 0.03 * n3(p, 2.0, 11))
            c = mix(c, shade(c, 1.05), worn * 0.7)
            if p.y < stone_h - 0.025:
                c = mix(c, GROUT, 0.35)
            elif moss_amt > 0.45 and n.y > 0.5:
                c = mix(c, MOSS_LIGHT if n3(p, 9, 5) > 0 else MOSS, min(0.55, moss_amt))
            return c

        name = f"{aid}_{int((cx - x0) // chunk)}_{int((cz - z0) // chunk)}"
        a.add(prism(pts, top - 0.05, height, top_inset=0.05, top_drop=0.014, slope=slope),
              "Cobble", col, chunk=name)

    bw = 0.42
    fx0, fx1 = x0 + (bw if "x0" in border else 0), x1 - (bw if "x1" in border else 0)
    fz0, fz1 = z0 + (bw if "z0" in border else 0), z1 - (bw if "z1" in border else 0)

    course = 0
    z = fz0
    while z < fz1 - 0.05:
        h = r.uniform(0.52, 0.66)
        if fz1 - (z + h) < 0.35:
            h = fz1 - z
        # Market squares carry a terracotta band every fourth course: a deliberate, legible pattern.
        band = course % 4 == 3
        x = fx0
        while x < fx1 - 0.05:
            w = r.uniform(0.68, 1.05)
            if fx1 - (x + w) < 0.4:
                w = fx1 - x
            kind = zone_at(x + w / 2, z + h / 2)
            base = r.choice(TERRACOTTA) if band and kind == "market" else r.choice(PAVING[kind])
            lay(x, z, w, h, shade(base, r.uniform(0.98, 1.02)))
            x += w
        z += h
        course += 1

    def kerb(along_x, fixed, start, end):
        p = start
        while p < end - 0.05:
            length = r.uniform(0.8, 1.15)
            if end - (p + length) < 0.4:
                length = end - p
            mid = p + length / 2
            kind = zone_at(mid, fixed + bw / 2) if along_x else zone_at(fixed + bw / 2, mid)
            tone = shade(BORDER[kind], r.uniform(0.98, 1.02))
            if along_x:
                lay(p, fixed, length, bw, tone)
            else:
                lay(fixed, p, bw, length, tone)
            p += length

    if "z0" in border:
        kerb(True, z0, x0, x1)
    if "z1" in border:
        kerb(True, z1 - bw, x0, x1)
    if "x0" in border:
        kerb(False, x0, fz0, fz1)
    if "x1" in border:
        kerb(False, x1 - bw, fz0, fz1)

    cx = x0
    while cx < x1 - 0.01:
        cz = z0
        while cz < z1 - 0.01:
            name = f"{aid}_{int((cx - x0 + 0.01) // chunk)}_{int((cz - z0 + 0.01) // chunk)}"
            a.add(_quad(cx, min(cx + chunk, x1), cz, min(cz + chunk, z1), top - 0.03), "Soil",
                  lambda p, n: shade(GROUT, 0.94 + 0.06 * n3(p, 1.3, 2)), chunk=name)
            cz += chunk
        cx += chunk
    return a


def masonry(a, x0, x1, y0, ytop, zf, facing=-1, water=None, chunk=None, big_base=True, cap=True, backing=True):
    """Coursed rubble facing along x at depth zf. ytop is a float or fn(x) for sloped tops."""
    r = a.rng
    top_at = ytop if callable(ytop) else (lambda _x: ytop)
    ymax = max(top_at(x0), top_at(x1))
    y = y0
    while y < ymax - 0.06:
        ch = r.uniform(0.42, 0.56) if big_base and y < y0 + 0.9 else r.uniform(0.28, 0.42)
        if ymax - (y + ch) < 0.15:
            ch = ymax - y
        x = x0 - r.uniform(0.0, 0.3)
        while x < x1 - 0.05:
            w = r.uniform(0.5, 1.15) * (1.25 if ch > 0.45 else 1.0)
            xa, xb = max(x, x0), min(x + w, x1)
            if x1 - xb < 0.25:
                xb = x1
            limit = min(top_at(xa), top_at(xb))
            hh = min(ch, limit - y)
            if hh > 0.1 and xb - xa > 0.15:
                out = r.uniform(0.0, 0.04)
                depth = 0.32
                centre = (0.5 * (xa + xb), y + hh / 2, zf - facing * (depth / 2) + facing * out)
                tone = shade(r.choice(STONE), r.uniform(0.82, 1.0))

                def col(p, n, tone=tone):
                    c = shade(tone, 0.9 + 0.14 * n3(p, 4.0, 7))
                    if water is not None and p.y < water + 0.55:
                        c = mix(c, STAIN, min(0.75, (water + 0.55 - p.y) / 0.7))
                    elif n3(p, 1.6, 21) > 0.32:
                        c = mix(c, MOSS, 0.55)
                    return c

                a.add(box((xb - xa - 0.035, hh - 0.035, depth), centre, bevel=0.045, segments=2), "Stone", col, chunk=chunk)
            x = xb
        y += ch
    if backing:
        a.add(box((x1 - x0, ymax - y0, 0.2), (0.5 * (x0 + x1), 0.5 * (y0 + ymax), zf - facing * 0.36)),
              "Stone", MORTAR, chunk=chunk)
    if cap and not callable(ytop):
        x = x0
        while x < x1 - 0.05:
            w = min(r.uniform(0.75, 1.3), x1 - x)
            if x1 - (x + w) < 0.3:
                w = x1 - x
            tone = shade(r.choice(STONE), r.uniform(1.0, 1.08))
            a.add(box((w - 0.03, 0.16, 0.56), (x + w / 2, ytop + 0.06, zf - facing * 0.2 + facing * 0.08),
                      bevel=0.04, segments=2), "Stone",
                  lambda p, n, tone=tone: mix(tone, MOSS, 0.5) if n3(p, 2.2, 4) > 0.45 and n.y > 0.5 else tone, chunk=chunk)
            x += w


def sea_wall(aid, x0, x1, y0, y1, zf, water):
    a = Asset(aid)
    masonry(a, x0, x1, y0, y1, zf, water=water)
    return a


def staircase(aid, steps, x0, x1, top, zmin, zmax):
    """Solid stone stairs descending toward +x: shaped tread slabs with rounded nosings, stepped
    masonry flanks, sloped coping, wrought-iron balusters, timber handrails and end posts."""
    a = Asset(aid)
    r = a.rng
    run = (x1 - x0) / steps
    base = -1.0
    for i in range(steps):
        t = top - (i + 1) * top / steps
        xs = x0 + i * run
        a.add(box((run - 0.02, t - base - 0.1, zmax - zmin - 0.04), (xs + run / 2 - 0.01, (t - 0.1 + base) / 2, (zmin + zmax) / 2)),
              "Stone", shade(STONE[1], 0.8))
        z = zmin
        while z < zmax - 0.05:
            length = r.uniform(1.0, 1.8)
            if zmax - (z + length) < 0.6:
                length = zmax - z
            tone = shade(r.choice(STONE), r.uniform(0.95, 1.08))
            a.add(box((run + 0.07, 0.2, length - 0.035), (xs + run / 2 + 0.035, t - 0.1, z + length / 2),
                      bevel=0.05, segments=3), "Stone",
                  lambda p, n, tone=tone: shade(tone, 0.94 + 0.1 * n3(p, 5, 2)) if n.y > 0.6 else shade(tone, 0.86))
            z += length

    slope = top / (x1 - x0)
    rail_h = 0.62

    def flank_top(x):
        return max(0.0, min(top, top - (x - x0) * slope)) + rail_h * 0.55

    for side, zf in ((-1, zmin - 0.02), (1, zmax + 0.02)):
        face = zf + side * 0.42 if side < 0 else zf + 0.42
        masonry(a, x0 - 0.35, x1 + 0.35, base, flank_top, face if side < 0 else face, facing=-1 if side < 0 else 1,
                big_base=False, cap=False, backing=False)
        zc = zf + side * 0.21
        # Core block that the facing stones dress; its top follows the flight.
        core = [(x0 - 0.35, base), (x1 + 0.35, base), (x1 + 0.35, flank_top(x1 + 0.35)), (x0 - 0.35, flank_top(x0 - 0.35))]
        a.add(_vertical_prism(core, zc - 0.2, zc + 0.2), "Stone", MORTAR)
        # Sloped coping slab with a bevelled nose.
        length = math.hypot(x1 - x0, top)
        angle = math.atan2(top, x1 - x0)
        m = Matrix.Translation(((x0 + x1) / 2, top / 2 + rail_h * 0.55 + 0.07, zc)) @ Matrix.Rotation(-angle, 4, "Z")
        a.add(box((length + 0.1, 0.14, 0.56), bevel=0.04, segments=2), "Stone", shade(STONE[2], 1.05), matrix=m)

        # End posts: moulded plinth, shaft, cap and brass finial.
        for px, py in ((x0 - 0.25, top + rail_h * 0.55), (x1 + 0.25, rail_h * 0.55)):
            a.add(box((0.6, 0.3, 0.6), (px, py + 0.15, zc), bevel=0.05), "Stone", shade(STONE[0], 0.95))
            a.add(box((0.46, 0.75, 0.46), (px, py + 0.66, zc), bevel=0.04), "Stone", STONE[2])
            a.add(box((0.62, 0.14, 0.62), (px, py + 1.1, zc), bevel=0.04), "Stone", shade(STONE[0], 1.05))
            a.add(lathe([(0, 0), (0.12, 0.02), (0.14, 0.12), (0.05, 0.2), (0.1, 0.3), (0, 0.4)], 12,
                        center=(px, py + 1.17, zc)), "Brass", BRASS)

        # Wrought-iron balusters standing on the coping and a timber rail with brass collars.
        rail_base = lambda x: top - (x - x0) * slope + rail_h * 0.55 + 0.14  # noqa: E731
        count = 9
        for k in range(1, count):
            x = x0 + (x1 - x0) * k / count
            yb = rail_base(x)
            a.add(lathe([(0.035, 0), (0.05, 0.03), (0.018, 0.08), (0.016, 0.55), (0.03, 0.6), (0.016, 0.66), (0.016, 0.82)],
                        6, center=(x, yb, zc)), "Iron", IRON)
        p0 = Vector((x0 - 0.25, rail_base(x0) + 0.9, zc))
        p1 = Vector((x1 + 0.25, rail_base(x1) + 0.9 - 0.25 * slope * 2, zc))
        a.add(tube([p0, p1], 0.05, sides=8), "DarkWood", DARK)
        for t in (0.12, 0.5, 0.88):
            p = p0.lerp(p1, t)
            a.add(tube([p - (p1 - p0).normalized() * 0.04, p + (p1 - p0).normalized() * 0.04], 0.062, sides=8), "Brass", BRASS)
    return a


def _vertical_prism(outline_xy, z0, z1):
    """Prism with an XY outline extruded along z (built via prism + rotation)."""
    bm = prism([(x, -y) for x, y in outline_xy], -z1, -z0, bottom=True)
    from envkit import transform
    # Rotate so prism's +y extrusion maps to +z and its outline's z maps to y.
    return transform(bm, Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, -1, 0, 0), (0, 0, 0, 1))))


def signal_arch(aid, cx, spring, cz, radius):
    """The signal arcade: moulded pillars of coursed stone, true wedge voussoirs with brass banding
    and a faceted turquoise crystal set in the keystone."""
    a = Asset(aid)
    r = a.rng
    depth = 1.0
    for side in (-1, 1):
        x = cx + side * radius
        a.add(box((1.05, 0.45, 1.35), (x, -0.8, cz), bevel=0.05), "Stone", shade(STONE[0], 0.85))
        a.add(box((0.92, 0.25, 1.22), (x, -0.46, cz), bevel=0.06, segments=3), "Stone", STONE[2])
        y = -0.33
        while y < 3.35:
            hh = min(r.uniform(0.42, 0.6), 3.35 - y)
            tone = shade(r.choice(STONE), r.uniform(0.92, 1.05))
            a.add(box((0.74, hh - 0.03, 1.1), (x, y + hh / 2, cz), bevel=0.035, segments=2), "Stone",
                  lambda p, n, tone=tone: shade(tone, 0.92 + 0.1 * n3(p, 5, 8)))
            y += hh
        a.add(box((0.9, 0.16, 1.24), (x, 3.43, cz), bevel=0.04), "Stone", STONE[2])
        a.add(box((1.0, 0.22, 1.32), (x, 3.62, cz), bevel=0.05, segments=3), "DarkWood", shade(hexc("2f3346"), 1.0))
        for i in range(4):
            yy = 1.9 + i * 0.36
            m = Matrix.Translation((x, yy, cz - 0.56)) @ Matrix.Rotation(math.pi / 4, 4, "Z")
            a.add(box((0.17, 0.17, 0.05), bevel=0.015, segments=1), "Brass", BRASS, matrix=m)
            if i % 2:
                a.add(_gem(0.06, 0.05), "Crystal", CRYSTAL, matrix=Matrix.Translation((x, yy, cz - 0.6)))

    count = 13
    r_in, r_out = radius - 0.28, radius + 0.3
    for i in range(count):
        a0 = -math.pi / 2 + math.pi * i / count + 0.012
        a1 = -math.pi / 2 + math.pi * (i + 1) / count - 0.012
        key = i == count // 2
        ro = r_out + (0.16 if key else r.uniform(-0.02, 0.04))
        pts = []
        for k in range(3):
            t = a0 + (a1 - a0) * k / 2
            pts.append((cx + math.sin(t) * r_in, spring + math.cos(t) * r_in))
        for k in range(3):
            t = a1 - (a1 - a0) * k / 2
            pts.append((cx + math.sin(t) * ro, spring + math.cos(t) * ro))
        tone = shade(r.choice(STONE), r.uniform(0.95, 1.08))
        part = _vertical_prism(pts, cz - depth / 2 - (0.05 if key else 0), cz + depth / 2)
        from envkit import bmesh
        bmesh.ops.bevel(part, geom=part.edges[:], offset=0.035, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
        a.add(part, "Stone", lambda p, n, tone=tone: shade(tone, 0.93 + 0.09 * n3(p, 5, 1)))
        # Brass band on the front face, just proud of the stone.
        mid = (a0 + a1) / 2
        rb = (r_in + r_out) / 2
        m = Matrix.Translation((cx + math.sin(mid) * rb, spring + math.cos(mid) * rb, cz - depth / 2 - 0.03)) @ \
            Matrix.Rotation(-mid, 4, "Z")
        if not key:
            a.add(box((radius * (a1 - a0) * 0.86, 0.08, 0.04), bevel=0.012, segments=1), "Brass", BRASS, matrix=m)

    top = Vector((cx, spring + radius + 0.02, cz - depth / 2 - 0.1))
    m = Matrix.Translation(top) @ Matrix.Rotation(math.pi / 4, 4, "Z")
    a.add(box((0.62, 0.62, 0.1), bevel=0.03), "DarkWood", hexc("2f3346"), matrix=m)
    a.add(box((0.48, 0.48, 0.06), bevel=0.02), "Brass", BRASS, matrix=Matrix.Translation((0, 0, -0.06)) @ m)
    a.add(_gem(0.2, 0.2), "Crystal", CRYSTAL, matrix=Matrix.Translation(top + Vector((0, 0, -0.12))))
    return a


def _gem(radius, depth, sides=6):
    """Faceted crystal: a hexagonal girdle with a pointed crown toward -z."""
    from envkit import bmesh
    bm = bmesh.new()
    ring = [bm.verts.new((math.cos(2 * math.pi * k / sides) * radius, math.sin(2 * math.pi * k / sides) * radius, 0))
            for k in range(sides)]
    table = [bm.verts.new((math.cos(2 * math.pi * k / sides + 0.5) * radius * 0.5,
                           math.sin(2 * math.pi * k / sides + 0.5) * radius * 0.5, -depth)) for k in range(sides)]
    back = bm.verts.new((0, 0, depth * 0.3))
    for k in range(sides):
        j = (k + 1) % sides
        bm.faces.new([ring[k], ring[j], table[j], table[k]])
        bm.faces.new([ring[j], ring[k], back])
    bm.faces.new(table)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def crystal_cluster(aid, count=5):
    from envkit import bmesh
    a = Asset(aid)
    r = a.rng
    for i in range(count):
        h = r.uniform(0.25, 0.6) * (1.4 if i == 0 else 1)
        rad = h * 0.18
        prof = [(0, -0.02), (rad, 0.0), (rad * 1.05, h * 0.7), (0, h)]
        part = lathe(prof, 6)
        m = Matrix.Rotation(r.uniform(-0.5, 0.5), 4, "Z") @ Matrix.Rotation(r.uniform(-0.5, 0.5), 4, "X") \
            if i else Matrix.Identity(4)
        a.add(part, "Crystal", lambda p, n: mix(CRYSTAL, hexc("c8fff9"), p.y / 0.8), matrix=m, smooth=False)
    a.add(rock(0.22, r, subdiv=1), "Stone", STONE[3])
    _ = bmesh
    return a


def pier(aid, cx, z0, z1, width, deck_y, water):
    """Plank deck with gaps over stringers, tapered pilings with rope lashings, algae line and cleats."""
    a = Asset(aid)
    r = a.rng
    for side in (-1, 1):
        a.add(box((0.18, 0.22, z1 - z0), (cx + side * (width / 2 - 0.25), deck_y - 0.2, (z0 + z1) / 2)), "DarkWood", DARK)
    # Sun and salt bleach exposed decking toward silver-grey; the odd replaced plank stays warm and new.
    silver = hexc("a8a196")
    fresh = hexc("c08a5a")
    z = z0
    while z < z1 - 0.05:
        pw = r.uniform(0.2, 0.26)
        roll = r.random()
        if roll < 0.08:
            tone = shade(fresh, r.uniform(0.92, 1.02))
        else:
            tone = shade(mix(TIMBER, silver, r.uniform(0.25, 0.65)), r.uniform(0.86, 1.02))
        # Planks nearer the seaward end take more spray, so they read darker and damper.
        wet = max(0.0, 1.0 - (z - z0) / 2.5) * 0.35
        sag = r.uniform(-0.01, 0.006)

        def plank_col(p, n, tone=tone, wet=wet):
            edge = min(1.0, abs(p[0] - cx) / (width / 2))
            c = shade(tone, 0.92 + 0.1 * n3(p, 2.2, 9))
            c = mix(c, silver, 0.3 * max(0.0, edge - 0.6) / 0.4)
            return shade(c, 1.0 - wet - (0.12 if n[1] < 0.5 else 0.0))

        a.add(box((width + r.uniform(-0.08, 0.08), 0.07, pw - 0.025), (cx + r.uniform(-0.04, 0.04), deck_y - 0.035 + sag, z + pw / 2),
                  bevel=0.015, segments=2), "Timber", plank_col)
        z += pw
    algae, barnacle, tar = hexc("3f5c3c"), hexc("b8b2a2"), hexc("2a211c")

    def piling_col(p, n):
        y = p[1]
        if y < water - 0.15:
            return mix(tar, algae, 0.55 + 0.25 * n3(p, 5, 3))
        if y < water + 0.2:
            # Tide line: algae fading up into a crust of pale barnacles.
            t = (y - (water - 0.15)) / 0.35
            crust = barnacle if n3(p, 14, 7) > 0.15 else algae
            return mix(algae, crust, t)
        dry = shade(DARK, 0.88 + 0.12 * n3(p, 3, 11))
        return mix(dry, hexc("6d6359"), 0.25 * max(0.0, min(1.0, (y - deck_y) / 0.4)))

    zz = z0 + 0.3
    while zz < z1:
        for side in (-1, 1):
            x = cx + side * (width / 2 - 0.12)
            low = water - 1.4
            prof = [(0.17, low), (0.17, water), (0.16, deck_y), (0.15, deck_y + 0.35), (0.12, deck_y + 0.42), (0, deck_y + 0.44)]
            lean = Matrix.Translation((x, 0, zz)) @ Matrix.Rotation(r.uniform(-0.04, 0.04), 4, "Z")
            a.add(lathe(prof, 10), "WetWood", piling_col, matrix=lean)
            for k in range(3):
                yy = deck_y + 0.12 + k * 0.06
                a.add(lathe([(0.172, yy - 0.025), (0.185, yy), (0.172, yy + 0.025)], 10), "Rope", hexc("c4a874"),
                      matrix=lean)
        zz += 2.4
    for z in (z0 + 1.2, z1 - 1.0):
        a.add(box((0.32, 0.08, 0.1), (cx - width / 2 + 0.2, deck_y + 0.05, z), bevel=0.02), "Iron", IRON)
    return a


def rocks(aid, count, x0, x1, z0, z1, y, scale=(0.5, 0.9)):
    a = Asset(aid)
    r = a.rng
    for i in range(count):
        p = Vector((r.uniform(x0, x1), y + r.uniform(-0.12, 0.05), r.uniform(z0, z1)))
        part = rock(r.uniform(*scale), r)
        yaw = r.uniform(0, math.tau)

        def col(q, n, i=i):
            c = shade(STONE[3] if i % 2 else STONE[1], 0.78 + 0.14 * n3(q, 3, i))
            if q.y < y + 0.12:
                return mix(c, STAIN, 0.7)
            return mix(c, MOSS, 0.7) if n.y > 0.55 and n3(q, 2.5, i + 4) > -0.1 else c

        a.add(part, "Stone", col, matrix=Matrix.Translation(p) @ Matrix.Rotation(yaw, 4, "Y"), smooth=True)
    return a


def beacon_islet(aid, radius=3.2):
    """Offshore rock islet with a squat stone signal tower and a dim crystal lamp: distant scenery only."""
    a = Asset(aid)
    r = a.rng
    for k in range(7):
        ang = k * math.tau / 7 + r.uniform(-0.3, 0.3)
        d = radius * r.uniform(0.2, 0.75)
        a.add(rock(radius * r.uniform(0.35, 0.6), r, subdiv=2, squash=0.55),
              "Stone", lambda p, n: mix(shade(hexc("8d8a86"), 0.9 + 0.1 * n3(p, 2, 4)), MOSS, 0.5 if n.y > 0.7 and p.y > 0.6 else 0.0),
              matrix=Matrix.Translation((math.cos(ang) * d, 0.2, math.sin(ang) * d)))
    a.add(lathe([(0.75, 0.9), (0.7, 2.6), (0.62, 3.6), (0.78, 3.7), (0.78, 3.95)], 10),
          "Stone", lambda p, n: shade(hexc("c9bba6"), 0.92 + 0.08 * n3(p, 4, 2)))
    a.add(lathe([(0.82, 3.95), (0.5, 4.5), (0.1, 4.9), (0, 4.95)], 10), "Roof", hexc("3f6fa8"))
    a.add(_gem(0.22, 0.4), "Crystal", CRYSTAL, matrix=Matrix.Translation((0, 4.25, -0.65)))
    return a

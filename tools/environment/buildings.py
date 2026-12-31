"""Harbor houses: stone footing, plaster and timber walls, recessed windows with shutters and sills,
plank doors with iron straps, individually laid roof tiles, chimneys, gutters, balconies and signs.

Local frame: origin at the ground centre, front facade at z = -depth / 2 facing the camera (-z).
"""

import math

import bpy  # noqa: F401
from mathutils import Matrix, Vector

from envkit import Asset, bmesh, box, hexc, lathe, mix, n3, prism, shade, tube
from plants import ivy as _ivy_unused  # noqa: F401 - keeps plant palette import order consistent
from plants import planter
from props import _lantern_head
from terrain import BRASS, CRYSTAL, DARK, IRON, STONE, TIMBER, _gem, _vertical_prism, masonry

GLOW = hexc("f2b061")


def _plaster(tone):
    def col(p, n):
        c = shade(tone, 0.93 + 0.08 * n3(p, 1.2, 5) + 0.03 * n3(p, 6, 2))
        if p.y < 1.0:
            c = mix(c, shade(tone, 0.78), (1.0 - p.y) * 0.5)
        return c
    return col


def _beam(a, p0, p1, size=0.16, tone=TIMBER):
    d = Vector(p1) - Vector(p0)
    length = d.length
    m = Matrix.Translation((Vector(p0) + Vector(p1)) / 2) @ Matrix.Rotation(math.atan2(d.y, d.x), 4, "Z")
    a.add(box((length, size, size), bevel=0.025, segments=2), "DarkWood",
          lambda p, n: shade(tone, 0.86 + 0.14 * n3((p.x * 0.3, p.y * 4, p.z), 5, 1)), matrix=m)


def window(a, x, y, zf, w=0.8, h=1.0, shutters=True, opened=(0.35, 0.6), wood=hexc("3c6e8a")):
    """Window recessed behind a protruding frame, sill and lintel; plank shutters on hinges."""
    r = a.rng
    a.add(box((w, h, 0.03), (x, y, zf + 0.02)), "WindowGlow", lambda p, n: mix(GLOW, hexc("7a5a3a"), 0.4 + 0.4 * n3(p, 3, 2)))
    a.add(box((0.04, h, 0.04), (x, y, zf - 0.01)), "DarkWood", DARK)
    a.add(box((w, 0.04, 0.04), (x, y + h * 0.1, zf - 0.01)), "DarkWood", DARK)
    a.add(box((w + 0.3, 0.14, 0.18), (x, y + h / 2 + 0.07, zf - 0.06), bevel=0.025), "DarkWood", DARK)
    a.add(box((w + 0.36, 0.08, 0.28), (x, y - h / 2 - 0.04, zf - 0.11), bevel=0.025, segments=2), "Stone", STONE[2])
    for sx in (-1, 1):
        a.add(box((0.1, h, 0.14), (x + sx * (w / 2 + 0.05), y, zf - 0.05), bevel=0.02), "DarkWood", DARK)
    if not shutters:
        return
    for sx, ang in ((-1, opened[0]), (1, opened[1])):
        hinge = Vector((x + sx * (w / 2 + 0.1), y, zf - 0.13))
        m = Matrix.Translation(hinge) @ Matrix.Rotation(sx * ang, 4, "Y")
        sw = w / 2
        for k in range(3):
            pw = sw / 3
            a.add(box((pw - 0.012, h - 0.04, 0.035), (sx * (pw * (k + 0.5)), 0, 0), bevel=0.008, segments=1), "Timber",
                  shade(wood, r.uniform(0.88, 1.05)), matrix=m)
        for yy in (-h * 0.3, h * 0.3):
            a.add(box((sw - 0.04, 0.07, 0.03), (sx * sw / 2, yy, -0.03), bevel=0.008, segments=1), "Timber", shade(wood, 0.82), matrix=m)
            a.add(box((0.16, 0.03, 0.012), (sx * 0.06, yy, -0.05)), "Iron", IRON, matrix=m)


def door(a, x, zf, w=1.0, h=2.1, tone=hexc("7b4a2c")):
    r = a.rng
    planks = 5
    for k in range(planks):
        pw = w / planks
        a.add(box((pw - 0.012, h, 0.06), (x - w / 2 + pw * (k + 0.5), h / 2 + 0.06, zf + 0.02), bevel=0.01, segments=1), "Timber",
              lambda p, n, t=shade(tone, r.uniform(0.86, 1.06)): shade(t, 0.9 + 0.12 * n3((p.x, p.y * 3, p.z), 4, 6)))
    for yy in (0.45, h - 0.35):
        a.add(box((w * 0.85, 0.07, 0.02), (x - w * 0.05, yy, zf - 0.02)), "Iron", IRON)
        a.add(lathe([(0.03, 0), (0.03, 0.02)], 8, center=(x - w / 2 + 0.05, yy, zf - 0.02)), "Iron", IRON)
    ring = [Vector((x + w * 0.3 + math.sin(t) * 0.05, h * 0.5 - math.cos(t) * 0.05, zf - 0.05)) for t in [k * math.tau / 10 for k in range(11)]]
    a.add(tube(ring, 0.008, sides=4, cap=False), "Brass", BRASS)
    a.add(box((w + 0.34, 0.2, 0.2), (x, h + 0.16, zf - 0.07), bevel=0.03), "DarkWood", DARK)
    for sx in (-1, 1):
        a.add(box((0.14, h + 0.06, 0.16), (x + sx * (w / 2 + 0.08), h / 2 + 0.06, zf - 0.05), bevel=0.02), "DarkWood", DARK)
    a.add(box((w + 0.6, 0.16, 0.5), (x, 0.08, zf - 0.22), bevel=0.04, segments=2), "Stone", STONE[0])


def roof(a, w, h, d, tone, overhang=0.38):
    """45-degree gable roof of staggered, individually rounded tiles over an underlay."""
    r = a.rng
    rise = d / 2 + overhang * 0.5
    ridge_y = h + rise
    slope_len = math.hypot(d / 2 + overhang, rise + overhang * 0.0)
    angle = math.atan2(rise, d / 2 + overhang)
    tile_w, row_step = 0.3, 0.26
    rows = int(slope_len / row_step)
    xs = -w / 2 - overhang
    for side in (-1, 1):
        down = Vector((0, -math.sin(angle), side * math.cos(angle)))
        normal = Vector((0, math.cos(angle), side * math.sin(angle)))
        ridge = Vector((0, ridge_y, 0))
        under = Matrix.Translation(ridge + down * slope_len / 2 - normal * 0.05) @ Matrix.Rotation(side * angle, 4, "X")
        a.add(box((w + 2 * overhang, 0.06, slope_len), bevel=0.01, segments=1), "DarkWood", shade(DARK, 0.7), matrix=under)
        for row in range(rows):
            offset = (tile_w / 2) * (row % 2)
            count = int((w + 2 * overhang) / tile_w)
            for k in range(count):
                u = xs + offset + tile_w * (k + 0.5)
                if u > w / 2 + overhang - tile_w * 0.3:
                    continue
                v = row * row_step + 0.02
                lift = 0.02 + 0.012 * r.random()
                base = ridge + down * v + normal * lift + Vector((u, 0, 0))
                outline = [(-tile_w / 2 + 0.012, 0), (tile_w / 2 - 0.012, 0), (tile_w / 2 - 0.012, 0.25),
                           (tile_w * 0.3, 0.31), (0, 0.33), (-tile_w * 0.3, 0.31), (-tile_w / 2 + 0.012, 0.25)]
                m = Matrix((Vector((1, 0, 0)), normal, down)).transposed().to_4x4()
                m.translation = base
                m = m @ Matrix.Rotation(r.uniform(-0.03, 0.03), 4, "Y") @ Matrix.Rotation(0.05, 4, "X")
                t = shade(tone, r.uniform(0.82, 1.1))
                a.add(prism(outline, -0.025, 0.025, top_inset=0.012, top_drop=0.008), "Roof",
                      lambda p, n, t=t: shade(t, 0.92 + 0.12 * n3(p, 5, 2)), matrix=m)
        # Gutter and fascia along the eave.
        eave = ridge + down * slope_len
        a.add(box((w + 2 * overhang, 0.18, 0.05), (0, eave.y - 0.06, eave.z + side * 0.02), bevel=0.01), "DarkWood", DARK)
        a.add(lathe([(0.07, -(w / 2 + overhang)), (0.07, w / 2 + overhang)], 8, a0=0, a1=math.pi), "Iron", hexc("5f6c74"),
              matrix=Matrix.Translation((0, eave.y - 0.12, eave.z + side * 0.1)) @ Matrix.Rotation(math.pi / 2, 4, "Z") @
              Matrix.Rotation(math.pi, 4, "Y"))
    for k in range(int((w + 2 * overhang) / 0.36)):
        x = xs + 0.18 + k * 0.36
        a.add(lathe([(0.11, -0.18), (0.12, 0.0), (0.11, 0.18)], 8, a0=0, a1=math.pi), "Roof", shade(tone, 0.75),
              matrix=Matrix.Translation((x, ridge_y + 0.02, 0)) @ Matrix.Rotation(math.pi / 2, 4, "Z"))
    for zf in (-d / 2, d / 2):
        gable = [(-w / 2, h), (w / 2, h), (0, ridge_y - 0.05)]
        a.add(_vertical_prism(gable, zf - (0.0 if zf > 0 else 0.0), zf + 0.18 if zf < 0 else zf), "Plaster", shade(STONE[6], 1.08))
    for sx in (-1, 1):
        _beam(a, (sx * (w / 2 + overhang), h - overhang + 0.12, -d / 2 - 0.08), (0, ridge_y + 0.05, -d / 2 - 0.08), 0.14)
    _beam(a, (-w / 4, h + rise * 0.45, -d / 2 - 0.06), (w / 4, h + rise * 0.45, -d / 2 - 0.06), 0.13)
    _beam(a, (0, h, -d / 2 - 0.06), (0, ridge_y - 0.1, -d / 2 - 0.06), 0.12)
    return ridge_y


def chimney(a, x, z, base_y, top_y):
    r = a.rng
    y = base_y
    while y < top_y:
        hh = r.uniform(0.2, 0.3)
        a.add(box((0.62 + r.uniform(-0.02, 0.02), hh - 0.02, 0.62), (x + r.uniform(-0.015, 0.015), y + hh / 2, z), bevel=0.025),
              "Stone", shade(r.choice(STONE), r.uniform(0.85, 1.0)))
        y += hh
    a.add(box((0.78, 0.1, 0.78), (x, y + 0.05, z), bevel=0.03), "Stone", STONE[2])
    a.add(lathe([(0.12, 0), (0.14, 0.2), (0.11, 0.26), (0.12, 0.3)], 10, center=(x, y + 0.1, z)), "Roof", hexc("b05e3c"))


def building(aid, w, h, d, wall, roof_tone, purpose, door_x=0.0, upper=True):
    a = Asset(aid)
    r = a.rng
    zf = -d / 2
    masonry(a, -w / 2 - 0.08, w / 2 + 0.08, 0.0, 0.62, zf - 0.02, big_base=False, cap=False, backing=False)
    a.add(box((w, h, d), (0, h / 2, 0), bevel=0.05, segments=2), "Plaster", _plaster(wall))
    for x in (-w / 2, w / 2):
        _beam(a, (x, 0.6, zf - 0.04), (x, h, zf - 0.04), 0.18)
    for y in (0.62, h * 0.52, h - 0.08):
        _beam(a, (-w / 2 - 0.1, y, zf - 0.06), (w / 2 + 0.1, y, zf - 0.06), 0.16)
    for x in (-w / 4, w / 4):
        if abs(x - door_x) > 0.9:
            _beam(a, (x, h * 0.52, zf - 0.05), (x, h - 0.08, zf - 0.05), 0.14)
    _beam(a, (-w / 2 + 0.15, h * 0.53, zf - 0.03), (-w / 4, h - 0.1, zf - 0.03), 0.12)
    door(a, door_x, zf - 0.02, w=1.05 if purpose != "workshop" else 1.7)
    ground_windows = [x for x in (-w / 2 + 0.9, w / 2 - 0.9) if abs(x - door_x) > 1.2]
    for x in ground_windows:
        window(a, x, 1.45, zf - 0.03, w=0.8, h=0.9, opened=(r.uniform(0.2, 1.2), r.uniform(0.2, 1.2)))
    if upper:
        for k, x in enumerate((-w / 2 + 1.0, 0.0 if w > 5 else None, w / 2 - 1.0)):
            if x is None:
                continue
            uy = h * 0.52 + (h * 0.48) / 2
            window(a, x, uy, zf - 0.03, w=0.72, h=0.85, opened=(r.uniform(0.0, 1.3), r.uniform(0.0, 1.3)))
            if k != 1:
                box_asset = planter(f"{aid}_planter_{k}", length=0.95)
                for name, data in box_asset.chunks.items():
                    _merge_chunk(a, data, Matrix.Translation((x, uy - 0.58, zf - 0.28)))
    ridge = roof(a, w, h, d, roof_tone)
    chimney(a, w / 2 - 0.9, 0.4, h + 0.2, ridge + 0.35)
    m = Matrix.Translation((door_x + 0.95 * (1 if purpose != "inn" else -1), 2.25, zf - 0.04))
    a.add(box((0.16, 0.26, 0.04), bevel=0.01, segments=1), "Iron", IRON, matrix=m)
    a.add(tube([Vector((0, 0.06, 0)), Vector((0, 0.12, -0.22)), Vector((0, 0.06, -0.32))], 0.018, sides=5), "Iron", IRON, matrix=m)
    _lantern_head_at(a, m @ Vector((0, -0.42, -0.32)))
    for x in (w / 2 - 0.12,):
        a.add(tube([Vector((x, h - 0.2, zf - 0.32)), Vector((x, h - 0.6, zf - 0.12)), Vector((x, 0.1, zf - 0.12))], 0.045, sides=6),
              "Iron", hexc("5f6c74"))
    _purpose(a, purpose, w, h, zf, door_x)
    return a


def _lantern_head_at(a, p):
    _lantern_head(a, (p.x, p.y, p.z), scale=0.72)


def _merge_chunk(a, data, matrix):
    """Copy another asset's chunk geometry (with colours) into this asset's main chunk."""
    src = data["bm"]
    col = src.loops.layers.float_color["Col"]
    for mat_index, mat in enumerate(data["mats"]):
        part = bmesh.new()
        vmap = {}
        colours = {}
        for f in src.faces:
            if f.material_index != mat_index:
                continue
            vs = []
            for loop in f.loops:
                if loop.vert not in vmap:
                    vmap[loop.vert] = part.verts.new(loop.vert.co)
                    colours[vmap[loop.vert].index if False else id(vmap[loop.vert])] = loop[col]
                vs.append(vmap[loop.vert])
            try:
                part.faces.new(vs)
            except ValueError:
                pass
        lookup = {tuple(round(c, 5) for c in v.co): colours[id(v)] for v in part.verts}
        transform_matrix = matrix
        bmesh.ops.transform(part, matrix=transform_matrix, verts=part.verts[:])
        inv = transform_matrix.inverted()
        a.add(part, mat, lambda p, n, inv=inv, lookup=lookup: tuple(lookup.get(tuple(round(c, 5) for c in inv @ p), (1, 1, 1, 0))[:4]),
              wind=lambda p, inv=inv, lookup=lookup: lookup.get(tuple(round(c, 5) for c in inv @ p), (1, 1, 1, 0))[3])


def _purpose(a, purpose, w, h, zf, door_x):
    r = a.rng
    if purpose == "inn":
        # Balcony over the door with turned balusters and brackets; hanging sign on a scrolled arm.
        a.add(box((2.4, 0.1, 0.9), (door_x, h * 0.52 + 0.05, zf - 0.45), bevel=0.02, segments=2), "Timber", TIMBER)
        for sx in (-1, 1):
            a.add(_vertical_prism([(0, 0), (0.5, 0), (0, -0.6)], -0.06, 0.06), "DarkWood", DARK,
                  matrix=Matrix.Translation((door_x + sx * 1.0, h * 0.52, zf)) @ Matrix.Rotation(-math.pi / 2, 4, "Y"))
        for k in range(11):
            x = door_x - 1.15 + k * 0.23
            a.add(lathe([(0.03, 0), (0.045, 0.1), (0.025, 0.25), (0.045, 0.45), (0.03, 0.55)], 6,
                        center=(x, h * 0.52 + 0.1, zf - 0.86)), "DarkWood", DARK)
        a.add(box((2.5, 0.08, 0.1), (door_x, h * 0.52 + 0.7, zf - 0.86), bevel=0.02), "Timber", TIMBER)
        _sign(a, Vector((-w / 2 - 0.05, h * 0.42, zf - 0.2)), hexc("e9c46a"), "mug")
    elif purpose == "grocer":
        for k in range(10):
            x0 = -w / 2 + 0.2 + k * (w - 0.4) / 10
            bm = bmesh.new()
            vs = [bm.verts.new(p) for p in ((x0, 2.7, zf - 0.05), (x0 + (w - 0.4) / 10, 2.7, zf - 0.05),
                                             (x0 + (w - 0.4) / 10, 2.3, zf - 0.95), (x0, 2.3, zf - 0.95))]
            bm.faces.new(vs)
            a.add(bm, "Fabric", hexc("3f8f6b") if k % 2 else hexc("efe3c8"))
        _sign(a, Vector((w / 2 + 0.05, h * 0.42, zf - 0.2)), hexc("8fc06a"), "leaf")
    elif purpose == "moonhouse":
        crescent = [(math.cos(t) * 0.42, math.sin(t) * 0.42) for t in [math.pi * 0.5 + i * math.pi / 8 for i in range(9)]]
        crescent += [(math.cos(t) * 0.3 + 0.16, math.sin(t) * 0.3) for t in [math.pi * 1.5 - i * math.pi / 8 for i in range(9)]]
        a.add(_vertical_prism(crescent, zf - 0.12, zf - 0.06), "Brass", BRASS,
              matrix=Matrix.Translation((door_x, h * 0.52 - 0.45, 0)))
        a.add(_gem(0.07, 0.07), "Crystal", CRYSTAL, matrix=Matrix.Translation((door_x + 0.1, h * 0.52 - 0.45, zf - 0.16)))
    elif purpose == "workshop":
        gear = []
        for k in range(24):
            ang = k * math.tau / 24
            rad = 0.42 if k % 2 == 0 else 0.34
            gear.append((math.cos(ang) * rad, math.sin(ang) * rad))
        a.add(_vertical_prism(gear, zf - 0.12, zf - 0.05), "Brass", BRASS, matrix=Matrix.Translation((door_x, h * 0.52 - 0.5, 0)))
        a.add(_gem(0.1, 0.06), "Crystal", shade(CRYSTAL, 0.7), matrix=Matrix.Translation((door_x, h * 0.52 - 0.5, zf - 0.16)))


def _sign(a, at, tone, emblem):
    arm = [at + Vector((0, 0.55, 0)), at + Vector((0, 0.6, -0.55)), at + Vector((0, 0.5, -0.75))]
    a.add(tube(arm, 0.02, sides=5), "Iron", IRON)
    a.add(box((0.05, 0.5, 0.6), at + Vector((0, 0.15, -0.45)), bevel=0.02, segments=2), "Timber", hexc("6b4128"))
    a.add(box((0.07, 0.36, 0.46), at + Vector((0, 0.15, -0.45)), bevel=0.015, segments=1), "Timber", tone)
    for dz in (-0.25, -0.65):
        a.add(tube([at + Vector((0, 0.55, dz)), at + Vector((0, 0.4, dz))], 0.008, sides=4), "Iron", IRON)

"""Vegetation: shrubs, flowering bushes, coastal grass, flower planters, hanging vines, ivy, a small tree.

Vertex alpha carries the wind weight (0 at the root, 1 at the tips) for the Unity foliage shader.
"""

import math

import bpy  # noqa: F401
from mathutils import Matrix, Vector

from envkit import Asset, bmesh, box, hexc, lathe, leaf, look_matrix, mix, n3, shade, tube
from terrain import SOIL, STONE

LEAVES = [hexc(c) for c in ("3f6e33", "4f8a3a", "65a046", "7fb552")]
BLOOM = {"pink": hexc("e77fa4"), "magenta": hexc("c8457e"), "blue": hexc("7ba2e0"), "white": hexc("f3eedf"),
         "gold": hexc("f0c24a"), "coral": hexc("ee7a5a")}


def _leaf_col(height):
    def col(p, n):
        t = max(0.0, min(1.0, p.y / max(height, 0.01)))
        c = mix(LEAVES[0], LEAVES[2], t)
        return mix(c, LEAVES[3], max(0.0, n3(p, 7, 3)) * 0.6)
    return col


def _canopy(a, centre, radius, height, count, leaf_len, chunk=None, lobes=3):
    r = a.rng
    lobe_centres = [Vector(centre) + Vector((r.uniform(-1, 1) * radius * 0.45, r.uniform(0.2, 0.6) * height,
                                             r.uniform(-1, 1) * radius * 0.45)) for _ in range(lobes)]
    for k in range(count):
        lc = lobe_centres[k % lobes]
        d = Vector((r.gauss(0, 1), abs(r.gauss(0, 0.8)), r.gauss(0, 1))).normalized()
        p = lc + Vector((d.x * radius * 0.6, d.y * height * 0.45, d.z * radius * 0.6)) * r.uniform(0.6, 1.0)
        out = (p - Vector(centre)).normalized()
        out = (out + Vector((0, 0.6, 0))).normalized()
        m = look_matrix(p, out + Vector((r.uniform(-0.3, 0.3), 0, r.uniform(-0.3, 0.3))))
        m = m @ Matrix.Rotation(r.uniform(-0.5, 0.5), 4, "Z")
        part = leaf(leaf_len * r.uniform(0.75, 1.2), leaf_len * 0.55)
        top = Vector(centre).y + height
        a.add(part, "Foliage", _leaf_col(top), wind=lambda q, top=top, base=Vector(centre).y: max(0.0, min(1.0, (q.y - base) / max(top - base, 0.01))),
              chunk=chunk, matrix=m)


def shrub(aid, radius=0.55, height=0.8, flowers=None):
    a = Asset(aid)
    r = a.rng
    for k in range(5):
        ang = k * math.tau / 5 + r.uniform(-0.3, 0.3)
        tip = Vector((math.cos(ang) * radius * 0.5, height * r.uniform(0.5, 0.8), math.sin(ang) * radius * 0.5))
        a.add(tube([Vector((0, 0, 0)), tip * 0.5 + Vector((0, 0.05, 0)), tip], [0.03, 0.02, 0.008], sides=4), "DarkWood", hexc("5a4030"))
    _canopy(a, (0, 0.1, 0), radius, height, 150, 0.13, lobes=4)
    if flowers:
        tone = BLOOM[flowers]
        for k in range(16):
            d = Vector((r.gauss(0, 1), abs(r.gauss(0, 0.6)) + 0.4, r.gauss(0, 1))).normalized()
            p = Vector((d.x * radius * 0.85, 0.15 + d.y * height * 0.85, d.z * radius * 0.85))
            _blossom(a, p, d, tone, r, size=0.05)
    return a


def _blossom(a, p, facing, tone, r, size=0.045, petals=5, chunk=None):
    m = look_matrix(p, facing)
    for k in range(petals):
        pm = m @ Matrix.Rotation(k * math.tau / petals, 4, "Z") @ Matrix.Rotation(-1.2, 4, "X")
        a.add(leaf(size, size * 0.8, fold=0.1, curl=-0.1), "Petal", shade(tone, r.uniform(0.92, 1.08)), wind=0.9, matrix=pm, chunk=chunk)
    a.add(lathe([(0, -0.005), (size * 0.25, 0.005), (0, size * 0.2)], 5), "Petal", hexc("f2c34a"), wind=0.9,
          matrix=m @ Matrix.Rotation(-math.pi / 2, 4, "X"), chunk=chunk)


def grass_tuft(aid, blades=26, height=0.55, seed_heads=True):
    a = Asset(aid)
    r = a.rng
    for k in range(blades):
        ang = r.uniform(0, math.tau)
        lean = r.uniform(0.15, 0.6)
        hgt = height * r.uniform(0.6, 1.1)
        base = Vector((math.cos(ang) * 0.05, 0, math.sin(ang) * 0.05))
        bm = bmesh.new()
        w = 0.022
        pts = []
        for i in range(5):
            t = i / 4
            off = Vector((math.cos(ang), 0, math.sin(ang))) * (lean * hgt * t * t)
            pts.append(base + off + Vector((0, hgt * t, 0)))
        side = Vector((-math.sin(ang), 0, math.cos(ang)))
        left = [bm.verts.new(p - side * w * (1 - i / 4)) for i, p in enumerate(pts)]
        right = [bm.verts.new(p + side * w * (1 - i / 4)) for i, p in enumerate(pts)]
        for i in range(4):
            bm.faces.new([left[i], right[i], right[i + 1], left[i + 1]])
        tone = mix(hexc("7d9a4c"), hexc("c8b874"), r.uniform(0, 0.6))
        a.add(bm, "Foliage", lambda p, n, tone=tone, h=hgt: mix(shade(tone, 0.7), tone, p.y / h),
              wind=lambda p, h=hgt: min(1.0, p.y / h))
        if seed_heads and k % 5 == 0:
            a.add(lathe([(0, 0), (0.012, 0.03), (0.01, 0.09), (0, 0.11)], 5, center=tuple(pts[-1])), "Foliage", hexc("d8c88a"), wind=1.0)
    return a


def planter(aid, length=1.2, width=0.34, blooms=("pink", "white", "coral")):
    """Timber window box with soil, trailing leaves and mixed flowers."""
    a = Asset(aid)
    r = a.rng
    for z in (-width / 2, width / 2):
        a.add(box((length, 0.24, 0.04), (0, 0.12, z), bevel=0.012, segments=1), "Timber", hexc("7a4f30"))
    for x in (-length / 2, length / 2):
        a.add(box((0.04, 0.24, width), (x, 0.12, 0), bevel=0.012, segments=1), "Timber", hexc("6a4429"))
    a.add(box((length - 0.06, 0.04, width - 0.06), (0, 0.2, 0)), "Soil", SOIL)
    for k in range(int(length / 0.12)):
        x = -length / 2 + 0.08 + k * 0.12
        _canopy(a, (x, 0.2, 0), 0.12, 0.18, 8, 0.07, lobes=1)
        if k % 2 == 0:
            tone = BLOOM[blooms[k // 2 % len(blooms)]]
            for j in range(3):
                p = Vector((x + r.uniform(-0.05, 0.05), 0.33 + r.uniform(0, 0.12), r.uniform(-0.08, 0.08)))
                a.add(tube([Vector((p.x, 0.2, p.z)), p], 0.006, sides=3), "Foliage", LEAVES[1], wind=0.6)
                _blossom(a, p, Vector((r.uniform(-0.3, 0.3), 1, -0.4)).normalized(), tone, r)
    # Trailing strands over the front edge.
    for k in range(5):
        x = -length / 2 + 0.15 + k * (length - 0.3) / 4
        _vine_strand(a, Vector((x, 0.22, -width / 2 - 0.02)), r.uniform(0.25, 0.45), r)
    return a


def _vine_strand(a, start, length, r, chunk=None):
    steps = max(3, int(length / 0.07))
    pts = [start + Vector((r.uniform(-0.02, 0.02) * i, -length * i / steps, -0.02 * math.sin(i))) for i in range(steps + 1)]
    a.add(tube(pts, 0.005, sides=3, cap=False), "Foliage", LEAVES[0], wind=lambda p: 0.4, chunk=chunk)
    for i, p in enumerate(pts[1:], 1):
        side = -1 if i % 2 else 1
        m = look_matrix(p, Vector((side * 0.8, -0.2, -0.6))) @ Matrix.Rotation(r.uniform(-0.4, 0.4), 4, "Z")
        a.add(leaf(0.07, 0.05), "Foliage", _leaf_col(start.y), wind=min(1.0, 0.3 + i / steps), matrix=m, chunk=chunk)


def hanging_vines(aid, width=2.0, strands=7, max_len=1.4):
    a = Asset(aid)
    r = a.rng
    for k in range(strands):
        x = -width / 2 + width * k / max(strands - 1, 1) + r.uniform(-0.08, 0.08)
        _vine_strand(a, Vector((x, 0, 0)), r.uniform(0.4, max_len), r)
    return a


def ivy(aid, width=2.2, height=1.8, density=150):
    """Climbing ivy hugging a wall plane (z = 0, wall behind at +z), thinning toward its upper edge."""
    a = Asset(aid)
    r = a.rng
    for k in range(6):
        x = r.uniform(-width / 2, width / 2)
        pts = [Vector((x + math.sin(i * 0.9 + k) * 0.15, i * height / 6, -0.02)) for i in range(7)]
        a.add(tube(pts, 0.012, sides=3), "DarkWood", hexc("5b4634"))
    for k in range(density):
        x = r.uniform(-width / 2, width / 2)
        top = height * (0.55 + 0.45 * math.cos(x / width * math.pi)) * (0.8 + 0.2 * n3((x, 0, 0), 2, 1))
        y = top * (1 - r.random() ** 1.6)
        p = Vector((x, y, -0.03 - r.uniform(0, 0.05)))
        m = look_matrix(p, Vector((r.uniform(-0.3, 0.3), r.uniform(0.2, 0.7), -1)).normalized(), up=(0, 0, 1))
        m = m @ Matrix.Rotation(r.uniform(0, math.tau), 4, "Z")
        a.add(leaf(0.1 * r.uniform(0.7, 1.2), 0.09, fold=0.15), "Foliage",
              lambda q, n: mix(LEAVES[0], LEAVES[2], 0.3 + 0.5 * n3(q, 4, 2)), wind=0.15, matrix=m)
    return a


def tree(aid, height=3.0):
    """Small ornamental tree in a stone planter ring: tapered bent trunk, branches, leaf clusters."""
    a = Asset(aid)
    r = a.rng
    a.add(lathe([(0.55, 0), (0.6, 0.05), (0.6, 0.4), (0.55, 0.46), (0.5, 0.46), (0.5, 0.1), (0, 0.1)], 14), "Stone", STONE[2])
    a.add(lathe([(0, 0.38), (0.5, 0.38)], 14), "Soil", SOIL)
    trunk = [Vector((math.sin(t * 2.2) * 0.12, 0.3 + height * 0.55 * t, math.cos(t * 1.7) * 0.06 - 0.06)) for t in [k / 6 for k in range(7)]]
    a.add(tube(trunk, [0.1, 0.09, 0.08, 0.07, 0.06, 0.05, 0.04], sides=7), "DarkWood",
          lambda p, n: shade(hexc("6a4a35"), 0.85 + 0.2 * n3(p, 8, 4)))
    top = trunk[-1]
    for k in range(5):
        ang = k * math.tau / 5 + r.uniform(-0.3, 0.3)
        start = trunk[3 + k % 3]
        end = start + Vector((math.cos(ang) * 0.75, r.uniform(0.35, 0.8), math.sin(ang) * 0.75))
        a.add(tube([start, start.lerp(end, 0.5) + Vector((0, 0.1, 0)), end], [0.045, 0.03, 0.015], sides=5), "DarkWood", hexc("6a4a35"))
        _canopy(a, tuple(end - Vector((0, 0.25, 0))), 0.55, 0.65, 70, 0.14, lobes=2)
    _canopy(a, tuple(top - Vector((0, 0.1, 0))), 0.6, 0.7, 80, 0.14, lobes=2)
    return a

"""Reusable Blender (bpy/bmesh) environment kit for The Second Sky.

Assets are authored in Unity design coordinates (x right, y up, z away from the
camera, metres; Mira is 1.73 m). Every part is a small bmesh modelled with real
techniques (bevelled edges, extruded outlines, lathed profiles, swept tubes) and
merged into one mesh per asset with:

* one material slot per shared library material (names match the Unity library),
* per-corner linear vertex colour for hand-painted variation (alpha = wind weight),
* box-projected UVs at 1 UV unit per metre so texel density is consistent,
* hard edges above HARD_ANGLE, smooth shading elsewhere.

Generation is deterministic: each asset owns a random.Random seeded by its stable
asset id, so re-running the generator yields identical GLBs.
"""

import math
import random
from pathlib import Path

import bpy  # noqa: I001 - the pip bpy module must load before bmesh/mathutils
import bmesh
from mathutils import Matrix, Vector, noise

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity/TheSecondSky/Assets/Art/Environment/Models"
HARD_ANGLE = math.radians(38)

# glTF export plus glTFast import maps Blender (bx, by, bz) to Unity (-bx, bz, -by).
# Design -> Blender is therefore (x, y, z) -> (-x, -z, y), a reflection, so face
# winding is reversed after the mapping to keep normals outward.
TO_BLENDER = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))

LIBRARY = [
    "Stone", "Cobble", "Plaster", "Timber", "DarkWood", "Roof", "Brass", "Iron",
    "Glass", "WindowGlow", "Fabric", "Leather", "Foliage", "Petal", "Crystal",
    "Soil", "Wicker", "Produce", "Lamp", "Rope", "Paint", "WetWood",
]


def hexc(code, alpha=1.0):
    """sRGB hex -> linear RGBA (vertex colours are stored linear)."""
    code = code.lstrip("#")
    srgb = [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (lin[0], lin[1], lin[2], alpha)


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(4))


def shade(c, k):
    return (c[0] * k, c[1] * k, c[2] * k, c[3])


def n3(p, scale=1.0, seed=0.0):
    """Deterministic Perlin noise in [-1, 1]."""
    return noise.noise(Vector((p[0] * scale + seed, p[1] * scale + seed * 0.37, p[2] * scale - seed * 0.71)))


# ---------------------------------------------------------------- part builders
# Each returns a fresh bmesh in design coordinates with outward (right-handed) winding.

def _poly_faces(bm, rings, closed=True, cap_start=False, cap_end=False):
    """Bridge consecutive vertex rings with quads; optional n-gon caps."""
    for a, b in zip(rings, rings[1:]):
        n = len(a)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            quad = [a[i], a[j], b[j], b[i]]
            uniq = []
            for v in quad:
                if v not in uniq:
                    uniq.append(v)
            if len(uniq) >= 3:
                try:
                    bm.faces.new(uniq)
                except ValueError:
                    pass
    if cap_start and len(set(rings[0])) >= 3:
        bm.faces.new(list(reversed(rings[0])))
    if cap_end and len(set(rings[-1])) >= 3:
        bm.faces.new(rings[-1])


def prism(outline, y0, y1, top_inset=0.0, top_drop=0.0, bottom=False, slope=(0.0, 0.0)):
    """Extrude a CCW (seen from above) XZ outline from y0 to y1.

    top_inset/top_drop give a rounded, chamfered top (stones, slabs) without a bevel
    modifier. slope tilts the top by (dy/dx, dy/dz).
    """
    bm = bmesh.new()
    pts = [Vector((x, 0, z)) for x, z in outline]
    # Ensure CCW when viewed from +y (x right, z up in the XZ plane seen from above means CW in math).
    area = sum(a.x * b.z - b.x * a.z for a, b in zip(pts, pts[1:] + pts[:1]))
    if area > 0:
        pts.reverse()

    centre = sum(pts, Vector()) / len(pts)

    def top_y(p, drop=0.0):
        return y1 - drop + (p.x - centre.x) * slope[0] + (p.z - centre.z) * slope[1]

    low = [bm.verts.new((p.x, y0, p.z)) for p in pts]
    ring = [bm.verts.new((p.x, top_y(p, top_drop), p.z)) for p in pts]
    rings = [low, ring]
    if top_inset > 0:
        c = sum(pts, Vector()) / len(pts)
        inner = []
        for p in pts:
            d = c - p
            q = p + d.normalized() * min(top_inset, d.length * 0.45)
            inner.append(bm.verts.new((q.x, top_y(q), q.z)))
        rings.append(inner)
    _poly_faces(bm, rings, cap_start=True, cap_end=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if not bottom:
        bottom_faces = [f for f in bm.faces if all(v in low for v in f.verts)]
        bmesh.ops.delete(bm, geom=bottom_faces, context="FACES_ONLY")
    return bm


def box(size, center=(0, 0, 0), bevel=0.0, segments=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0] + center[0], v.co.y * size[1] + center[1], v.co.z * size[2] + center[2]))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:] + bm.verts[:], offset=min(bevel, min(size) * 0.45),
                        segments=segments, profile=0.5, affect="EDGES", clamp_overlap=True)
    return bm


def lathe(profile, segments=12, a0=0.0, a1=2 * math.pi, cap_bottom=False, cap_top=False, center=(0, 0, 0)):
    """Revolve [(radius, y)] around the y axis (bottom to top)."""
    bm = bmesh.new()
    full = abs(a1 - a0 - 2 * math.pi) < 1e-6
    count = segments if full else segments + 1
    rings = []
    for r, y in profile:
        if r < 1e-5:
            pole = bm.verts.new((center[0], center[1] + y, center[2]))
            rings.append([pole] * count)
            continue
        ring = []
        for i in range(count):
            a = a0 + (a1 - a0) * i / segments
            ring.append(bm.verts.new((center[0] + math.cos(a) * r, center[1] + y, center[2] + math.sin(a) * r)))
        rings.append(ring)
    _poly_faces(bm, rings, closed=full, cap_start=cap_bottom, cap_end=cap_top)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def tube(points, radius, sides=6, cap=True):
    """Sweep a circle along a polyline. radius may be a float or a per-point list."""
    bm = bmesh.new()
    pts = [Vector(p) for p in points]
    radii = radius if isinstance(radius, (list, tuple)) else [radius] * len(pts)
    up = Vector((0, 1, 0))
    rings = []
    normal = None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if normal is None:
            normal = t.cross(up if abs(t.dot(up)) < 0.95 else Vector((1, 0, 0))).normalized()
        else:
            normal = (normal - t * normal.dot(t)).normalized()
        binormal = t.cross(normal)
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            ring.append(bm.verts.new(p + (normal * math.cos(a) + binormal * math.sin(a)) * radii[i]))
        rings.append(ring)
    _poly_faces(bm, rings, cap_start=cap, cap_end=cap)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def rock(radius, rng, subdiv=2, squash=0.62, rough=0.28):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    seed = rng.uniform(0, 100)
    sx, sz = rng.uniform(0.8, 1.25), rng.uniform(0.8, 1.2)
    for v in bm.verts:
        d = v.co.copy()
        k = 1 + rough * n3(d, 1.4, seed) + rough * 0.45 * n3(d, 3.1, seed + 9)
        # Faceted planes give the chiselled, stylised read rather than a blob.
        v.co = Vector((d.x * sx, max(d.y, -0.35) * squash, d.z * sz)) * radius * k
    return bm


def leaf(length, width, fold=0.25, curl=0.12):
    """A folded, pointed leaf along +z from the origin, midrib along z."""
    bm = bmesh.new()
    base = bm.verts.new((0, 0, 0))
    l1 = bm.verts.new((-width * 0.5, width * fold, length * 0.35))
    l2 = bm.verts.new((-width * 0.32, width * fold * 0.7 - curl * length * 0.4, length * 0.72))
    tip = bm.verts.new((0, -curl * length, length))
    r2 = bm.verts.new((width * 0.32, width * fold * 0.7 - curl * length * 0.4, length * 0.72))
    r1 = bm.verts.new((width * 0.5, width * fold, length * 0.35))
    mid = bm.verts.new((0, -curl * length * 0.3, length * 0.5))
    for f in ([base, mid, l1], [l1, mid, l2], [l2, mid, tip], [base, r1, mid], [r1, r2, mid], [r2, tip, mid]):
        bm.faces.new(f)
    return bm


def transform(bm, matrix):
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts[:])
    return bm


def place(bm, at=(0, 0, 0), yaw=0.0, pitch=0.0, roll=0.0, scale=1.0):
    s = Matrix.Diagonal((scale, scale, scale, 1)) if not isinstance(scale, (tuple, list)) \
        else Matrix.Diagonal((scale[0], scale[1], scale[2], 1))
    m = Matrix.Translation(at) @ Matrix.Rotation(yaw, 4, "Y") @ Matrix.Rotation(pitch, 4, "X") @ \
        Matrix.Rotation(roll, 4, "Z") @ s
    return transform(bm, m)


def look_matrix(origin, forward, up=(0, 1, 0)):
    """Matrix whose local +z points along forward and +y toward up."""
    f = Vector(forward).normalized()
    r = Vector(up).cross(f)
    if r.length < 1e-5:
        r = Vector((1, 0, 0))
    r.normalize()
    u = f.cross(r)
    m = Matrix((r, u, f)).transposed().to_4x4()
    m.translation = Vector(origin)
    return m


# ---------------------------------------------------------------- asset container

class Asset:
    """Accumulates coloured, material-tagged parts and exports one GLB node per chunk."""

    def __init__(self, asset_id, seed=1030):
        self.id = asset_id
        self.rng = random.Random(f"{asset_id}:{seed}")
        self.chunks = {}

    def _chunk(self, name):
        if name not in self.chunks:
            bm = bmesh.new()
            bm.loops.layers.float_color.new("Col")
            bm.loops.layers.uv.new("UVMap")
            self.chunks[name] = {"bm": bm, "mats": []}
        return self.chunks[name]

    def add(self, part, material, color, wind=0.0, chunk=None, matrix=None, smooth=True):
        """Merge a part. color is RGBA or fn(position, normal) -> RGBA; wind is alpha or fn(position)."""
        if material not in LIBRARY:
            raise ValueError(f"{self.id}: unknown material {material}")
        if matrix is not None:
            transform(part, matrix)
        part.normal_update()
        target = self._chunk(chunk or self.id)
        bm, mats = target["bm"], target["mats"]
        if material not in mats:
            mats.append(material)
        index = mats.index(material)
        col = bm.loops.layers.float_color["Col"]
        vmap = {v: bm.verts.new(v.co) for v in part.verts}
        for f in part.faces:
            try:
                nf = bm.faces.new([vmap[v] for v in f.verts])
            except ValueError:
                continue
            nf.material_index = index
            nf.smooth = smooth
            for loop in nf.loops:
                p = loop.vert.co
                c = color(p, f.normal) if callable(color) else color
                w = wind(p) if callable(wind) else wind
                loop[col] = (c[0], c[1], c[2], w)
        part.free()

    def export(self, path=None):
        path = Path(path or OUT / f"{self.id}.glb")
        path.parent.mkdir(parents=True, exist_ok=True)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene = bpy.context.scene
        materials = {}
        tris = 0
        bounds = [Vector((1e9,) * 3), Vector((-1e9,) * 3)]
        for name, data in sorted(self.chunks.items()):
            bm = data["bm"]
            for v in bm.verts:
                for i in range(3):
                    bounds[0][i] = min(bounds[0][i], v.co[i])
                    bounds[1][i] = max(bounds[1][i], v.co[i])
            self._finish(bm)
            mesh = bpy.data.meshes.new(name)
            bm.to_mesh(mesh)
            bm.free()
            for m in data["mats"]:
                if m not in materials:
                    materials[m] = self._material(m)
                mesh.materials.append(materials[m])
            mesh.color_attributes.active_color = mesh.color_attributes["Col"]
            obj = bpy.data.objects.new(name, mesh)
            scene.collection.objects.link(obj)
            mesh.calc_loop_triangles()
            tris += len(mesh.loop_triangles)
        # Export the "Col" attribute by name: bpy 5.x skips ACTIVE colours on meshes whose materials don't
        # sample them, which silently drops all kit tinting (white assets in Unity).
        bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_vertex_color="NAME",
                                  export_vertex_color_name="Col", export_all_vertex_colors=False,
                                  export_normals=True, export_tangents=True,
                                  export_animations=False, export_apply=True)
        size = bounds[1] - bounds[0]
        print(f"[env] {self.id}: {tris} tris, {len(self.chunks)} nodes, size {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m")
        return {"id": self.id, "triangles": tris, "nodes": len(self.chunks),
                "size": [round(size.x, 3), round(size.y, 3), round(size.z, 3)],
                "materials": sorted(materials)}

    @staticmethod
    def _finish(bm):
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=1e-6)
        bm.normal_update()
        for e in bm.edges:
            if len(e.link_faces) == 2:
                a, b = e.link_faces
                e.smooth = a.smooth and b.smooth and a.normal.angle(b.normal, 0.0) < HARD_ANGLE
            else:
                e.smooth = False
        uv = bm.loops.layers.uv["UVMap"]
        for f in bm.faces:
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                p = loop.vert.co
                loop[uv].uv = (p.z, p.y) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
        transform(bm, TO_BLENDER)
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])

    @staticmethod
    def _material(name):
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        attr = nodes.new("ShaderNodeVertexColor")
        attr.layer_name = "Col"
        links.new(attr.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
        return mat

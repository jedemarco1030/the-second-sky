"""Reusable Blender (bpy) character builder for The Second Sky.

Design coordinates are (x, height, forward); Blender receives (x, -forward, height).
Every primitive belongs to a bone and to a proportion region ("head" or "body"), so a
character can be re-proportioned (3.3 / 3.8 / 4 heads) at a fixed world height without
re-authoring geometry. Bone names match scripts/prototypes/courier.gd.
"""

from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Color, Euler, Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]

# Finish presets: roughness, metallic, specular, emission strength.
FINISH = {
    "skin": (0.62, 0.0, 0.32, 0.0),
    "hair": (0.5, 0.0, 0.42, 0.0),
    "cloth": (0.88, 0.0, 0.22, 0.0),
    "wool": (0.94, 0.0, 0.16, 0.0),
    "leather": (0.58, 0.0, 0.36, 0.0),
    "metal": (0.36, 0.72, 0.5, 0.0),
    "eye": (0.22, 0.0, 0.5, 0.0),
    "glow": (0.25, 0.0, 0.5, 0.4),
    "glass": (0.12, 0.0, 0.6, 0.15),
}

BONES = [
    ("Root", (0, 0, 0), None),
    ("Chest", (0, 0.84, 0), "Root"),
    ("Head", (0, 1.37, 0), "Chest"),
    ("Eyes", (0, 1.665, 0.27), "Head"),
    ("Tail", (0, 1.36, -0.19), "Chest"),
]
for _s, _d in [(-1, "L"), (1, "R")]:
    BONES += [
        ("Arm" + _d, (_s * 0.225, 1.24, 0), "Chest"),
        ("Hand" + _d, (_s * 0.36, 0.82, 0.06), "Arm" + _d),
        ("Leg" + _d, (_s * 0.128, 0.81, 0), "Root"),
        ("Knee" + _d, (_s * 0.13, 0.42, 0), "Leg" + _d),
        ("Foot" + _d, (_s * 0.13, 0.12, 0), "Knee" + _d),
    ]


def xyz(x, h, f):
    return (x, -f, h)


class Character:
    """Accumulates skinned geometry, then proportions, rigs and exports it."""

    NECK = 1.40
    TOP = 2.08

    def __init__(self, name, palette, heads=3.3, height=1.0, width=1.0):
        self.name = name
        self.heads = heads
        self.height = height
        self.width = width
        self.verts, self.faces, self.colors, self.regions = [], [], [], []
        self.weights = {}
        self.palette = palette
        self.region = "body"
        self.attachments = []

    # ---------------------------------------------------------------- primitives
    def loft(self, key, joint, rows, n=10, tilt=0.0, origin=(0, 0, 0), cap=True):
        """Ring sweep. rows: (x, h, f, half-width, half-depth) per ring."""
        base, start = len(self.verts), len(self.faces)
        rot = Euler((0, tilt, 0)).to_matrix()
        for j, (x, h, f, w, r) in enumerate(rows):
            for k in range(n):
                a = 2 * pi * k / n
                v = rot @ Vector((x + w * cos(a), h, f + r * sin(a))) + Vector(origin)
                i = len(self.verts)
                self.verts.append(tuple(v))
                self.regions.append(self.region)
                self.weights.setdefault(joint, []).append(i)
                if j:
                    q = base + j * n + (k + 1) % n
                    self.faces.append((i - n, i, q, q - n))
        if cap:
            self.faces.append(tuple(range(base, base + n)))
            self.faces.append(tuple(reversed(range(len(self.verts) - n, len(self.verts)))))
        self.colors.extend([key] * (len(self.faces) - start))

    def oval(self, key, joint, x, h, f, w, y, r, tilt=0.0, n=10, rings=7):
        steps = [(-1.49 + 2.98 * i / (rings - 1)) for i in range(rings)]
        self.loft(
            key, joint, [(0, sin(a) * y, 0, w * cos(a), r * cos(a)) for a in steps], n, tilt, (x, h, f)
        )

    def ring(self, key, joint, h, w, r, thick=0.012, f=0.0, n=16):
        """Thin band (seam, cuff, strap) around a torso or limb section."""
        self.loft(key, joint, [(0, h - thick, f, w, r), (0, h, f, w * 1.03, r * 1.03), (0, h + thick, f, w, r)], n)

    def strand(self, key, joint, points, n=8):
        """Tapered tube through (x, h, f, radius_w, radius_d) control points."""
        self.loft(key, joint, points, n)

    def attach(self, name, bone, builder):
        """Separate rigid mesh parented to a bone (equipment)."""
        self.attachments.append((name, bone, builder))

    # ---------------------------------------------------------------- proportion
    def _proportion(self, p):
        """Scale head around the neck and stretch the body so total height stays fixed."""
        k = 3.3 / self.heads
        head_h = (self.TOP - self.NECK) * k
        neck = self.TOP - head_h
        sy = neck / self.NECK
        sx = 1 + (sy - 1) * 0.55
        x, h, f = p
        if h >= self.NECK - 0.02 and self.region_of_point(p) == "head":
            return (x * k, neck + (h - self.NECK) * k, f * k)
        return (x * sx * self.width, h * sy, f * sx)

    def region_of_point(self, _p):
        return self._current_region

    def transform(self, p, region):
        self._current_region = region
        x, h, f = self._proportion(p)
        return xyz(x * self.height, h * self.height, f * self.height)

    def bone_point(self, name, p):
        region = "head" if name in ("Head", "Eyes") else "body"
        return self.transform(p, region)

    # ---------------------------------------------------------------- materials
    def material(self, key):
        tint, finish = self.palette[key]
        m = bpy.data.materials.new(f"{self.name}_{key}")
        m.use_nodes = True
        node = m.node_tree.nodes.get("Principled BSDF")
        rgb = Color(tuple(c / 255 for c in bytes.fromhex(tint))).from_srgb_to_scene_linear()
        rough, metal, spec, glow = FINISH[finish]
        node.inputs["Base Color"].default_value = (*rgb, 1)
        node.inputs["Roughness"].default_value = rough
        node.inputs["Metallic"].default_value = metal
        node.inputs["Specular IOR Level"].default_value = spec
        if glow:
            node.inputs["Emission Color"].default_value = (*rgb, 1)
            node.inputs["Emission Strength"].default_value = glow
        return m

    # ---------------------------------------------------------------- build
    def build_static(self, out):
        """Unrigged prop (weapon) authored in local space: height runs along Godot +Y."""
        bpy.ops.wm.read_factory_settings(use_empty=True)
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([xyz(*v) for v in self.verts], [], self.faces)
        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        keys = list(dict.fromkeys(self.colors))
        for key in keys:
            mesh.materials.append(self.material(key))
        for poly, key in zip(mesh.polygons, self.colors):
            poly.material_index = keys.index(key)
            poly.use_smooth = True
        mesh.calc_loop_triangles()
        out = Path(out).resolve()
        out.parent.mkdir(parents=True, exist_ok=True)
        bpy.ops.export_scene.gltf(filepath=str(out), export_format="GLB")
        print(f"{self.name}: {len(mesh.loop_triangles)} triangles -> {out}")
        return len(mesh.loop_triangles)

    def build(self, out):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene = bpy.context.scene
        arm = bpy.data.armatures.new(self.name)
        rig = bpy.data.objects.new(self.name, arm)
        scene.collection.objects.link(rig)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode="EDIT")
        for name, p, parent in BONES:
            b = arm.edit_bones.new(name)
            b.head = self.bone_point(name, p)
            b.tail = Vector(b.head) + Vector((0, 0, 0.1))
            if parent:
                b.parent = arm.edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")

        verts = [self.transform(v, r) for v, r in zip(self.verts, self.regions)]
        mesh = bpy.data.meshes.new(self.name + "Body")
        mesh.from_pydata(verts, [], self.faces)
        mesh.update()
        obj = bpy.data.objects.new(self.name + "Body", mesh)
        scene.collection.objects.link(obj)
        keys = list(dict.fromkeys(self.colors))
        for key in keys:
            mesh.materials.append(self.material(key))
        for poly, key in zip(mesh.polygons, self.colors):
            poly.material_index = keys.index(key)
            poly.use_smooth = True
        for joint, ids in self.weights.items():
            obj.vertex_groups.new(name=joint).add(ids, 1, "REPLACE")
        obj.parent = rig
        obj.modifiers.new("Skin", "ARMATURE").object = rig
        mesh.calc_loop_triangles()
        tris = len(mesh.loop_triangles)

        for name, bone, builder in self.attachments:
            part = Character(name, self.palette, self.heads, self.height, self.width)
            builder(part)
            pv = [xyz(*v) for v in part.verts]
            pm = bpy.data.meshes.new(name)
            pm.from_pydata(pv, [], part.faces)
            pm.update()
            po = bpy.data.objects.new(name, pm)
            scene.collection.objects.link(po)
            pkeys = list(dict.fromkeys(part.colors))
            for key in pkeys:
                pm.materials.append(self.material(key))
            for poly, key in zip(pm.polygons, part.colors):
                poly.material_index = pkeys.index(key)
                poly.use_smooth = True
            pm.calc_loop_triangles()
            tris += len(pm.loop_triangles)
            # Bone parenting attaches to the bone tail; cancel that so authored
            # world-space vertices stay where they were modeled.
            pbone = rig.pose.bones[bone]
            po.parent = rig
            po.parent_type = "BONE"
            po.parent_bone = bone
            po.matrix_parent_inverse = (
                rig.matrix_world @ pbone.matrix @ Matrix.Translation((0, pbone.length, 0))
            ).inverted()

        out = Path(out).resolve()
        out.parent.mkdir(parents=True, exist_ok=True)
        bpy.ops.export_scene.gltf(filepath=str(out), export_format="GLB", export_animations=False)
        print(f"{self.name}: {tris} triangles, {self.heads} heads -> {out}")
        return tris

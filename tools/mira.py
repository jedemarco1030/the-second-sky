"""Blender 5.3 background generator. Design coordinates: x, height, forward."""

from pathlib import Path
from math import sin, cos, pi
import bpy
from mathutils import Vector, Euler, Color

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
arm = bpy.data.armatures.new("Courier")
rig = bpy.data.objects.new("Courier", arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")


def xyz(x, h, f):
    return (x, -f, h)


def bone(name, p, parent=None):
    b = arm.edit_bones.new(name)
    b.head = xyz(*p)
    b.tail = b.head + Vector((0, 0, 0.1))
    if parent:
        b.parent = arm.edit_bones[parent]


bone("Root", (0, 0, 0))
bone("Chest", (0, 0.84, 0), "Root")
bone("Head", (0, 1.37, 0), "Chest")
bone("Eyes", (0, 1.665, 0.27), "Head")
bone("Tail", (0, 1.36, -0.19), "Chest")
for s, d in [(-1, "L"), (1, "R")]:
    bone("Arm" + d, (s * 0.225, 1.24, 0), "Chest")
    bone("Hand" + d, (s * 0.36, 0.82, 0.06), "Arm" + d)
    bone("Leg" + d, (s * 0.128, 0.81, 0), "Root")
    bone("Knee" + d, (s * 0.13, 0.42, 0), "Leg" + d)
    bone("Foot" + d, (s * 0.13, 0.12, 0), "Knee" + d)
bpy.ops.object.mode_set(mode="OBJECT")
verts = []
faces = []
colors = []
weights = {}
mats = {}
for key, tint in dict(
    hair="783921",
    light="ac5833",
    shade="462133",
    skin="ffc295",
    red="b51e32",
    hem="f34839",
    ivory="ffe4ab",
    gold="ffb943",
    leather="783927",
    dark="392638",
    eye="211327",
    iris="bd5821",
    white="fffbea",
    gem="38efdc",
    lip="9b463d",
).items():
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    node = m.node_tree.nodes.get("Principled BSDF")
    rgb = Color(tuple(x / 255 for x in bytes.fromhex(tint))).from_srgb_to_scene_linear()
    node.inputs["Base Color"].default_value = (*rgb, 1)
    node.inputs["Roughness"].default_value = (
        0.43 if key in ("gold", "hair", "iris", "gem") else 0.73
    )
    if key == "gold":
        node.inputs["Metallic"].default_value = 0.55
    if key in ("gem", "white"):
        node.inputs["Emission Color"].default_value = (*rgb, 1)
        node.inputs["Emission Strength"].default_value = 0.38
    mats[key] = m


def loft(key, joint, rows, n=10, tilt=0, origin=(0, 0, 0)):
    base = len(verts)
    start = len(faces)
    rot = Euler((0, tilt, 0)).to_matrix()
    for j, (x, h, f, w, r) in enumerate(rows):
        for k in range(n):
            a = 2 * pi * k / n
            v = rot @ Vector((x + w * cos(a), h, f + r * sin(a))) + Vector(origin)
            i = len(verts)
            verts.append(xyz(*v))
            weights.setdefault(joint, []).append(i)
            if j:
                q = base + j * n + (k + 1) % n
                faces.append((i - n, i, q, q - n))
    faces.extend(
        [
            tuple(range(base, base + n)),
            tuple(reversed(range(len(verts) - n, len(verts)))),
        ]
    )
    colors.extend([key] * (len(faces) - start))


def oval(key, joint, x, h, f, w, y, r, tilt=0, n=10):
    loft(
        key,
        joint,
        [
            (0, sin(a) * y, 0, w * cos(a), r * cos(a))
            for a in (-1.49, -0.91, -0.45, 0, 0.45, 0.91, 1.49)
        ],
        n,
        tilt,
        (x, h, f),
    )


def coat(key, rows):
    loft(key, "Chest", [(0, h, 0, x, z) for h, x, z in rows], 16)


coat(
    "ivory",
    [
        (0.665, 0.306, 0.22),
        (0.704, 0.32, 0.226),
        (0.88, 0.24, 0.162),
        (0.96, 0.201, 0.156),
        (1.18, 0.247, 0.18),
        (1.27, 0.207, 0.145),
        (1.34, 0.14, 0.12),
    ],
)
coat("gold", [(0.7, 0.322, 0.229), (0.726, 0.315, 0.222)])
coat("leather", [(0.876, 0.25, 0.177), (0.95, 0.228, 0.172)])
oval("gold", "Chest", 0, 0.913, 0.174, 0.064, 0.048, 0.014)
oval("dark", "Chest", 0, 0.913, 0.185, 0.043, 0.027, 0.009)
loft(
    "leather",
    "Chest",
    [
        (0.235, 0.89, 0.105, 0.038, 0.016),
        (0.15, 0.98, 0.144, 0.039, 0.016),
        (0.032, 1.09, 0.174, 0.039, 0.016),
        (-0.11, 1.226, 0.174, 0.038, 0.016),
    ],
)
oval("leather", "Chest", 0.277, 0.836, 0.104, 0.118, 0.136, 0.087, 0.22)
oval("light", "Chest", 0.277, 0.874, 0.144, 0.119, 0.079, 0.058, 0.22)
oval("gold", "Chest", 0.277, 0.84, 0.201, 0.024, 0.024, 0.009)
coat("red", [(1.158, 0.275, 0.193), (1.23, 0.323, 0.211), (1.371, 0.197, 0.164)])
oval("hem", "Chest", 0, 1.365, 0, 0.278, 0.094, 0.246, 0.08, 16)
oval("red", "Chest", 0, 1.313, 0.03, 0.299, 0.099, 0.231, -0.13, 16)
oval("gold", "Chest", -0.155, 1.273, 0.233, 0.059, 0.059, 0.024)
oval("gem", "Chest", -0.155, 1.273, 0.253, 0.036, 0.036, 0.014)
loft(
    "red",
    "Tail",
    [
        (-0.26, 0.802, -0.422, 0.017, 0.01),
        (-0.186, 0.95, -0.435, 0.11, 0.032),
        (-0.13, 1.124, -0.29, 0.108, 0.036),
        (0, 1.36, -0.18, 0.122, 0.066),
    ],
)
for s, d in [(-1, "L"), (1, "R")]:

    def leg(key, joint, rows):
        loft(key, joint + d, [(s * 0.13, h, f, w, r) for h, f, w, r in rows], 12)

    leg(
        "dark",
        "Leg",
        [
            (0.375, 0, 0.078, 0.079),
            (0.453, 0, 0.094, 0.097),
            (0.69, 0, 0.114, 0.118),
            (0.846, 0, 0.095, 0.11),
        ],
    )
    leg(
        "leather",
        "Knee",
        [
            (0.083, 0, 0.084, 0.092),
            (0.213, 0, 0.091, 0.093),
            (0.364, 0, 0.108, 0.11),
            (0.424, 0, 0.099, 0.099),
        ],
    )
    leg(
        "light",
        "Knee",
        [(0.337, 0, 0.105, 0.112), (0.394, 0, 0.126, 0.126), (0.415, 0, 0.117, 0.12)],
    )
    leg(
        "leather",
        "Foot",
        [
            (0.022, 0.046, 0.107, 0.166),
            (0.07, 0.052, 0.115, 0.18),
            (0.126, 0.038, 0.11, 0.156),
            (0.185, 0, 0.089, 0.095),
        ],
    )
    leg("dark", "Foot", [(0.002, 0.05, 0.102, 0.164), (0.046, 0.05, 0.117, 0.182)])
    oval("gold", "Knee", s * 0.189, 0.356, 0.099, 0.029, 0.029, 0.017)

    def arm_part(key, rows):
        loft(key, "Arm" + d, [(x * s, h, f, r, r) for x, h, f, r in rows])

    arm_part(
        "ivory",
        [
            (0.341, 0.858, 0.044, 0.069),
            (0.331, 0.973, 0.01, 0.086),
            (0.304, 1.075, 0, 0.076),
            (0.276, 1.158, 0, 0.112),
            (0.232, 1.27, 0, 0.066),
        ],
    )
    arm_part(
        "red",
        [(0.288, 1.151, 0, 0.122), (0.266, 1.216, 0, 0.123), (0.195, 1.307, 0, 0.083)],
    )
    arm_part("leather", [(0.353, 0.839, 0.054, 0.078), (0.319, 0.974, 0.017, 0.096)])
    arm_part("gold", [(0.351, 0.854, 0.052, 0.082), (0.347, 0.88, 0.047, 0.085)])
    oval("skin", "Hand" + d, s * 0.361, 0.797, 0.063, 0.072, 0.088, 0.072)
    oval("skin", "Hand" + d, s * 0.32, 0.814, 0.12, 0.034, 0.042, 0.035)

loft(
    "skin",
    "Head",
    [
        (0, h, f, w, r)
        for h, f, w, r in [
            (1.4, 0.09, 0.076, 0.1),
            (1.442, 0.069, 0.18, 0.184),
            (1.53, 0.032, 0.264, 0.249),
            (1.63, 0.016, 0.297, 0.277),
            (1.78, 0, 0.298, 0.276),
            (1.915, 0, 0.246, 0.229),
            (1.98, 0, 0.115, 0.11),
        ]
    ],
    24,
)
oval("hair", "Head", 0, 1.719, -0.102, 0.354, 0.366, 0.285, n=20)
oval("hair", "Head", 0, 1.891, 0.014, 0.336, 0.202, 0.311, n=20)
oval("skin", "Head", 0, 1.596, 0.294, 0.022, 0.02, 0.018)
oval("lip", "Head", 0, 1.528, 0.283, 0.043, 0.009, 0.008)
for s in [-1, 1]:
    oval("skin", "Head", s * 0.283, 1.584, 0.016, 0.056, 0.077, 0.048)
    oval("gold", "Head", s * 0.31, 1.508, 0.081, 0.025, 0.041, 0.024)
    for key, x, h, f, w, y, r in [
        ("eye", 0.119, 1.675, 0.271, 0.066, 0.09, 0.027),
        ("white", 0.117, 1.665, 0.28, 0.059, 0.079, 0.024),
        ("iris", 0.11, 1.668, 0.299, 0.044, 0.071, 0.013),
        ("eye", 0.11, 1.685, 0.309, 0.034, 0.052, 0.008),
        ("white", 0.095, 1.712, 0.318, 0.015, 0.018, 0.005),
    ]:
        oval(key, "Eyes", s * x, h, f, w, y, r, s * 0.08)
    oval("shade", "Head", s * 0.127, 1.789, 0.267, 0.069, 0.014, 0.016, s * 0.14)
    for i in range(5):
        f = 0.177 - i * 0.103
        loft(
            "hair" if i % 2 == 0 else "light",
            "Head",
            [
                (s * (0.278 + 0.049 * sin(i)), 1.405 + 0.025 * i, f, 0.009, 0.007),
                (s * 0.302, 1.56, f, 0.061, 0.067),
                (s * 0.297, 1.766, f, 0.079, 0.088),
                (s * 0.24, 1.937, f * 0.8, 0.071, 0.078),
                (s * 0.078, 2.06, 0, 0.048, 0.048),
            ],
        )
for i, x in enumerate([-0.257, -0.194, -0.083, 0.023, 0.134, 0.227]):
    z = 0.311 - x * x * 1.24
    loft(
        "hair" if i in (0, 2, 3, 5) else "light",
        "Head",
        [
            (x - 0.043, 1.735 + 0.077 * sin(i * 2), z, 0.005, 0.006),
            (x, 1.86, z, 0.068, 0.047),
            (x * 0.88, 1.969, z * 0.78, 0.091, 0.066),
            (x * 0.65, 2.038, z * 0.48, 0.082, 0.055),
            (0.041, 2.087, 0.034, 0.018, 0.018),
        ],
    )
for h in [1.828, 1.871]:
    oval("gold", "Head", 0.258, h, 0.238, 0.066, 0.012, 0.019, 0.41)
mesh = bpy.data.meshes.new("Mira")
mesh.from_pydata(verts, [], faces)
mesh.update()
obj = bpy.data.objects.new("Mira", mesh)
scene.collection.objects.link(obj)
for m in mats.values():
    mesh.materials.append(m)
for poly, key in zip(mesh.polygons, colors):
    poly.material_index = list(mats).index(key)
    poly.use_smooth = True
for key, ids in weights.items():
    obj.vertex_groups.new(name=key).add(ids, 1, "REPLACE")
obj.parent = rig
obj.modifiers.new("Skin", "ARMATURE").object = rig
print("Mira triangles", len(mesh.loop_triangles))
bpy.ops.export_scene.gltf(
    filepath=str(Path(__file__).resolve().parents[1] / "art/port/mira.glb"),
    export_format="GLB",
    export_animations=False,
)

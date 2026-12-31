"""Tovan, the harbor keeper, for Milestone 1.95: long navy coat, white hair and beard.

    /tmp/art/bin/python tools/characters/tovan.py
Writes art/characters/tovan.glb.
"""

import kit
import parts
from parts import SIDES

PALETTE = {
    "skin": ("e8a684", "skin"),
    "blush": ("d9806e", "skin"),
    "lip": ("8f4a40", "skin"),
    "sclera": ("f4efe2", "eye"),
    "iris": ("4d6f8c", "eye"),
    "pupil": ("1d1a24", "eye"),
    "shine": ("ffffff", "glow"),
    "lash": ("4a4448", "hair"),
    "brow": ("d8d2c8", "hair"),
    "hair": ("b8b2a8", "hair"),
    "hair_light": ("e1dad0", "hair"),
    "hair_shade": ("9c958c", "hair"),
    "coat": ("2c4366", "wool"),
    "coat_shade": ("1f2f4c", "wool"),
    "coat_trim": ("3c5a82", "wool"),
    "shirt": ("e1dad0", "cloth"),
    "trouser": ("252033", "cloth"),
    "leather": ("533735", "leather"),
    "leather_light": ("7a5244", "leather"),
    "sole": ("1c1820", "leather"),
    "brass": ("c9a25a", "metal"),
}


def tovan():
    c = kit.Character("Tovan", PALETTE, heads=4.2, height=1.08, width=1.14)

    # Long double-breasted coat flaring to the shins.
    parts.torso(
        c,
        "coat",
        [
            (0.34, 0.33, 0.25),
            (0.5, 0.31, 0.235),
            (0.7, 0.285, 0.215),
            (0.9, 0.27, 0.205),
            (1.06, 0.29, 0.215),
            (1.2, 0.3, 0.21),
            (1.3, 0.25, 0.17),
            (1.37, 0.15, 0.13),
        ],
        20,
    )
    parts.seam(c, "coat_shade", 0.36, 0.333, 0.252, 0.018)
    c.loft("coat_shade", "Chest", [(0, 0.35, 0.25, 0.012, 0.006), (0, 0.88, 0.205, 0.012, 0.006)], 6)  # front split
    for i in range(4):
        for s in (-1, 1):
            c.oval("brass", "Chest", s * 0.08, 0.98 + i * 0.075, 0.214, 0.014, 0.014, 0.008)
    # Turned-up collar with a pale shirt showing at the throat.
    c.loft("coat_trim", "Chest", [(0, 1.3, -0.02, 0.24, 0.18), (0, 1.39, -0.03, 0.2, 0.16), (0, 1.45, -0.05, 0.17, 0.14)], 16)
    c.oval("shirt", "Chest", 0, 1.33, 0.13, 0.08, 0.06, 0.04)
    for s, _ in SIDES:
        c.oval("coat_trim", "Chest", s * 0.11, 1.24, 0.17, 0.09, 0.1, 0.03, s * 0.5)  # lapels
        c.oval("coat_shade", "Chest", s * 0.2, 0.74, 0.2, 0.07, 0.05, 0.02)  # pockets

    parts.belt(c, "leather", "brass", 0.9, 0.276, 0.21, 0.045)

    for s, d in SIDES:
        parts.leg(c, s, d, "trouser", "sole", "sole", "leather", x=0.14, bulk=1.12, boot_top=0.36)
        parts.arm(c, s, d, "coat", "coat", "skin", shoulder=(0.27, 1.26), elbow=(0.34, 1.04), wrist=(0.37, 0.86), bulk=1.22)
        c.ring("coat_trim", "Arm" + d, 0.9, 0.088, 0.086, 0.022, 0.04, 14)  # cuff band
        parts.hand(c, s, d, "skin", at=(0.375, 0.79, 0.06), size=1.15)

    parts.head(c, width=1.04, jaw=1.12)
    parts.eyes(c, spread=0.12, height=1.66, size=0.62, brow_lift=-0.02)
    for s, _ in SIDES:  # bushy brows over the slim eyes
        c.oval("brow", "Head", s * 0.12, 1.75, 0.27, 0.07, 0.022, 0.024, -s * 0.18)
    parts.beard(c, "hair", "hair_light", length=0.15)
    parts.hair_cap(c, "hair", "hair_light", back=0.9, crown=0.9)
    parts.side_locks(c, "hair", "hair_light", count=2, drop=1.68, flare=0.02)
    c.region = "head"
    c.oval("hair_shade", "Head", 0, 1.6, -0.2, 0.25, 0.1, 0.14, n=16)
    c.oval("skin", "Head", 0, 1.86, 0.19, 0.2, 0.07, 0.07, n=16)  # high, weathered forehead
    c.oval("blush", "Head", 0, 1.63, 0.29, 0.035, 0.03, 0.03)  # nose
    c.region = "body"
    return c


if __name__ == "__main__":
    tovan().build(kit.ROOT / "art/characters/tovan.glb")

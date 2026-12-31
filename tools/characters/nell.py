"""Nell, the pier radio tinkerer, for Milestone 1.95: goggles, rolled sleeves, tool belt.

    /tmp/art/bin/python tools/characters/nell.py
Writes art/characters/nell.glb.
"""

import kit
import parts
from parts import SIDES

PALETTE = {
    "skin": ("9a6035", "skin"),
    "blush": ("b8664a", "skin"),
    "lip": ("6e3428", "skin"),
    "sclera": ("fbf4e4", "eye"),
    "iris": ("5c7a3a", "eye"),
    "pupil": ("1f1418", "eye"),
    "shine": ("ffffff", "glow"),
    "lash": ("1f1418", "hair"),
    "brow": ("2c2128", "hair"),
    "hair": ("2c2128", "hair"),
    "hair_light": ("563429", "hair"),
    "shirt": ("d1913a", "cloth"),
    "shirt_check": ("9a6a28", "cloth"),
    "denim": ("344461", "cloth"),
    "denim_seam": ("4f6590", "cloth"),
    "leather": ("72452f", "leather"),
    "leather_light": ("b27148", "leather"),
    "sole": ("2a1a20", "leather"),
    "brass": ("e3af61", "metal"),
    "steel": ("a9b4bd", "metal"),
    "lens": ("7fe3c8", "glass"),
    "wire": ("9ea060", "cloth"),
}


def nell():
    c = kit.Character("Nell", PALETTE, heads=3.9, height=1.04)

    # Work shirt with plaid bands, tucked into high-waisted denim.
    parts.torso(
        c,
        "denim",
        [(0.66, 0.29, 0.21), (0.74, 0.28, 0.2), (0.86, 0.245, 0.175)],
    )
    parts.torso(
        c,
        "shirt",
        [(0.86, 0.236, 0.17), (0.96, 0.215, 0.16), (1.08, 0.236, 0.172), (1.18, 0.252, 0.18), (1.27, 0.212, 0.148), (1.34, 0.14, 0.12)],
    )
    for h in (0.98, 1.1, 1.22):
        parts.seam(c, "shirt_check", h, 0.232, 0.172, 0.007)
    for x in (-0.12, 0.0, 0.12):
        c.loft("shirt_check", "Chest", [(x, 0.88, 0.17, 0.008, 0.004), (x, 1.28, 0.15, 0.008, 0.004)], 4)
    c.loft("shirt", "Chest", [(0, 1.3, 0.02, 0.2, 0.15), (0, 1.38, 0.0, 0.17, 0.13)], 14)  # collar
    for s, _ in SIDES:
        c.oval("shirt", "Chest", s * 0.08, 1.33, 0.14, 0.07, 0.05, 0.02, s * 0.6)
        c.oval("shirt_check", "Chest", s * 0.12, 1.16, 0.18, 0.05, 0.045, 0.012)  # chest pockets

    # Tool belt: band, buckle, pouch, wrench and a coil of wire.
    parts.belt(c, "leather", "brass", 0.84, 0.258, 0.19, 0.04)
    c.oval("leather_light", "Chest", 0.2, 0.75, 0.15, 0.08, 0.1, 0.06, 0.15, n=12)
    c.oval("brass", "Chest", 0.2, 0.8, 0.21, 0.018, 0.018, 0.008)
    c.loft("steel", "Chest", [(-0.22, 0.7, 0.14, 0.014, 0.01), (-0.24, 0.84, 0.15, 0.014, 0.01)], 6)
    c.ring("steel", "Chest", 0.865, 0.03, 0.03, 0.01, 0.14, 8)
    c.ring("wire", "Chest", 0.78, 0.05, 0.05, 0.01, 0.16, 12)

    for s, d in SIDES:
        parts.leg(c, s, d, "denim", "leather", "sole", "leather_light", x=0.13, bulk=1.02)
        c.loft("denim_seam", "Leg" + d, [(s * 0.19, 0.5, 0.0, 0.006, 0.006), (s * 0.2, 0.82, 0.0, 0.006, 0.006)], 4)
        # Sleeves rolled to the elbow: bare forearm, thick roll at the joint.
        parts.arm(c, s, d, "shirt", "skin", "skin", bulk=0.98)
        c.ring("shirt_check", "Arm" + d, 1.03, 0.078, 0.076, 0.03, 0.012, 14)
        parts.hand(c, s, d, "skin")

    parts.head(c, jaw=0.96)
    parts.eyes(c, spread=0.122, size=0.9, brow_lift=0.01)
    parts.mouth(c, smile=0.016)
    parts.hair_cap(c, "hair", "hair_light", back=1.0, crown=1.02)
    parts.side_locks(c, "hair", "hair_light", count=3, drop=1.6, flare=0.02)
    parts.bangs(c, "hair", "hair_light", xs=(-0.16, -0.05, 0.06, 0.17), length=0.3)
    parts.tie_up(c, "hair", at=(0, 2.06, -0.1), size=0.15)
    parts.tie_up(c, "hair_light", at=(0.04, 2.13, -0.06), size=0.07)
    parts.goggles(c, "leather", "brass", "lens", h=1.93)
    c.region = "head"
    for s, _ in SIDES:
        c.oval("brass", "Head", s * 0.3, 1.52, 0.06, 0.018, 0.018, 0.018)
    c.region = "body"
    return c


if __name__ == "__main__":
    nell().build(kit.ROOT / "art/characters/nell.glb")

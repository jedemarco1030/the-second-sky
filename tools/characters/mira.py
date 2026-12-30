"""Refined Mira for Milestone 1.95, built on kit.py + parts.py.

    /tmp/art/bin/python tools/characters/mira.py          # all three proportions + weapons
    /tmp/art/bin/python tools/characters/mira.py 3.8      # one proportion
Writes art/characters/mira_33.glb, mira_38.glb, mira_40.glb, sword.glb and rapier.glb.
"""

import sys

import kit
import parts
from parts import SIDES

PALETTE = {
    "skin": ("ffc8a0", "skin"),
    "blush": ("ff9c8e", "skin"),
    "lip": ("a8483e", "skin"),
    "sclera": ("fffbea", "eye"),
    "iris": ("bd5821", "eye"),
    "pupil": ("2a1320", "eye"),
    "shine": ("ffffff", "glow"),
    "lash": ("2c1622", "hair"),
    "brow": ("5a2a1a", "hair"),
    "hair": ("7a3a22", "hair"),
    "hair_light": ("b0603a", "hair"),
    "hair_shade": ("4a2018", "hair"),
    "tunic": ("ffe4ab", "cloth"),
    "tunic_seam": ("d8b77c", "cloth"),
    "scarf": ("b51e32", "wool"),
    "scarf_hem": ("e8443a", "wool"),
    "trouser": ("3a2838", "cloth"),
    "leather": ("7a3a26", "leather"),
    "leather_light": ("a8582f", "leather"),
    "sole": ("2a1a20", "leather"),
    "brass": ("ffb943", "metal"),
    "gem": ("38efdc", "glass"),
}


def mira(heads):
    c = kit.Character("Courier", PALETTE, heads=heads)

    # Tunic with a gold-stitched hem, waist seam and shoulder seams.
    parts.torso(
        c,
        "tunic",
        [
            (0.665, 0.306, 0.22),
            (0.704, 0.32, 0.226),
            (0.8, 0.27, 0.19),
            (0.88, 0.24, 0.165),
            (0.96, 0.205, 0.158),
            (1.08, 0.228, 0.17),
            (1.18, 0.247, 0.18),
            (1.27, 0.207, 0.145),
            (1.34, 0.14, 0.12),
        ],
    )
    parts.seam(c, "brass", 0.712, 0.322, 0.228, 0.012)
    parts.seam(c, "tunic_seam", 1.02, 0.218, 0.166, 0.008)
    c.oval("tunic_seam", "Chest", 0, 1.08, 0.172, 0.006, 0.17, 0.004)  # placket
    for i in range(3):
        c.oval("brass", "Chest", 0.0, 1.0 + i * 0.07, 0.176, 0.012, 0.012, 0.006)

    parts.belt(c, "leather", "brass", 0.912, 0.236, 0.172)

    # Satchel: strap, body, flap and clasp.
    c.strand(
        "leather",
        "Chest",
        [
            (0.235, 0.89, 0.105, 0.036, 0.014),
            (0.15, 0.98, 0.15, 0.037, 0.014),
            (0.032, 1.09, 0.18, 0.037, 0.014),
            (-0.11, 1.226, 0.18, 0.036, 0.014),
            (-0.2, 1.3, 0.05, 0.034, 0.014),
        ],
    )
    c.oval("leather", "Chest", 0.277, 0.836, 0.104, 0.118, 0.136, 0.087, 0.22, n=14)
    c.oval("leather_light", "Chest", 0.277, 0.874, 0.144, 0.119, 0.079, 0.058, 0.22, n=14)
    c.oval("brass", "Chest", 0.277, 0.84, 0.201, 0.024, 0.024, 0.009)
    c.ring("sole", "Chest", 0.79, 0.12, 0.088, 0.006, 0.104)

    # Scarf: wrapped collar, knot, brooch and a tail on the Tail bone for follow-through.
    parts.torso(c, "scarf", [(1.158, 0.275, 0.193), (1.23, 0.323, 0.211), (1.371, 0.197, 0.164)])
    c.oval("scarf_hem", "Chest", 0, 1.365, 0, 0.278, 0.094, 0.246, 0.08, 18)
    c.oval("scarf", "Chest", 0, 1.313, 0.03, 0.299, 0.099, 0.231, -0.13, 18)
    c.oval("scarf", "Chest", 0.09, 1.24, 0.2, 0.06, 0.06, 0.05)  # knot
    c.oval("brass", "Chest", -0.155, 1.273, 0.233, 0.059, 0.059, 0.024)
    c.oval("gem", "Chest", -0.155, 1.273, 0.253, 0.036, 0.036, 0.014)
    c.loft(
        "scarf",
        "Tail",
        [
            (-0.26, 0.802, -0.422, 0.017, 0.01),
            (-0.22, 0.86, -0.43, 0.09, 0.028),
            (-0.186, 0.95, -0.435, 0.11, 0.032),
            (-0.13, 1.124, -0.29, 0.108, 0.036),
            (0, 1.36, -0.18, 0.122, 0.066),
        ],
        12,
    )
    c.ring("scarf_hem", "Tail", 0.83, 0.07, 0.03, 0.01, -0.425, 10)

    for s, d in SIDES:
        parts.leg(c, s, d, "trouser", "leather", "sole", "leather_light")
        parts.arm(c, s, d, "tunic", "leather", "skin")
        c.loft("scarf", "Arm" + d, [(s * 0.288, 1.151, 0, 0.122, 0.122), (s * 0.266, 1.216, 0, 0.123, 0.123), (s * 0.195, 1.307, 0, 0.083, 0.083)], 12)
        c.loft("brass", "Arm" + d, [(s * 0.351, 0.88, 0.05, 0.068, 0.066), (s * 0.349, 0.9, 0.048, 0.07, 0.068)], 12)
        parts.hand(c, s, d, "skin")

    parts.head(c)
    parts.eyes(c)
    parts.mouth(c)
    parts.hair_cap(c, "hair", "hair_light")
    parts.side_locks(c, "hair", "hair_light")
    parts.bangs(c, "hair", "hair_light")
    parts.ahoge(c, "hair")
    c.region = "head"
    c.oval("hair_shade", "Head", 0, 1.56, -0.2, 0.25, 0.1, 0.14, n=16)  # nape underlayer
    for h in (1.828, 1.871):
        c.oval("brass", "Head", 0.258, h, 0.238, 0.066, 0.012, 0.019, 0.41)
    for s, _ in SIDES:
        c.oval("brass", "Head", s * 0.31, 1.508, 0.081, 0.022, 0.038, 0.022)  # earrings
    c.region = "body"
    return c


def blade(name, length, width, steel, finish_key):
    """Local space: grip at origin, blade along +height. Matches courier.gd's socket."""
    w = kit.Character(name, {**PALETTE, "steel": (steel, finish_key), "wrap": ("3d2432", "leather")})
    w.oval("brass", "Root", 0, -0.17, 0, 0.034, 0.04, 0.034)
    w.loft("wrap", "Root", [(0, -0.155, 0, 0.026, 0.026), (0, 0.125, 0, 0.026, 0.026)], 8)
    for i in range(6):
        w.ring("sole", "Root", -0.12 + i * 0.045, 0.028, 0.028, 0.006, 0.0, 8)
    if name == "Rapier":
        w.oval("brass", "Root", 0, 0.14, 0, 0.085, 0.045, 0.085, n=14)  # cup guard
        w.strand("brass", "Root", [(0.06, 0.14, 0.04, 0.008, 0.008), (0.08, 0.0, 0.05, 0.008, 0.008), (0.03, -0.14, 0.02, 0.008, 0.008)], 6)
    else:
        w.oval("brass", "Root", 0, 0.134, 0, 0.15, 0.03, 0.035)
        for x in (-0.15, 0.15):
            w.oval("brass", "Root", x, 0.14, 0, 0.026, 0.03, 0.03)
    w.oval("gem", "Root", 0, 0.14, 0.04, 0.022, 0.022, 0.008)
    w.oval("gem", "Root", 0, 0.14, -0.04, 0.022, 0.022, 0.008)
    # Diamond cross-section (n=4) gives sharp edges and a central ridge.
    w.loft(
        "steel",
        "Root",
        [
            (0, 0.16, 0, width, width * 0.28),
            (0, 0.16 + length * 0.5, 0, width * 0.96, width * 0.26),
            (0, 0.16 + length * 0.88, 0, width * 0.78, width * 0.22),
            (0, 0.16 + length, 0, 0.003, 0.003),
        ],
        4,
    )
    return w


if __name__ == "__main__":
    out = kit.ROOT / "art/characters"
    wanted = [float(a) for a in sys.argv[1:]] or [3.3, 3.8, 4.0]
    for heads in wanted:
        mira(heads).build(out / f"mira_{int(round(heads * 10))}.glb")
    if not sys.argv[1:]:
        blade("Sword", 0.72, 0.062, "eaf4ff", "metal").build_static(out / "sword.glb")
        blade("Rapier", 0.96, 0.03, "84f4ee", "glow").build_static(out / "rapier.glb")

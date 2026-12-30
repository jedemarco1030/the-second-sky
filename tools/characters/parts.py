"""Reusable body parts for kit.Character. All sizes are in Mira-scale design units.

Every function takes the character first. `s` is -1 for the left (L) side and +1 for the right.
Palette keys used: skin, blush, lip, sclera, iris, pupil, shine, lash, brow, plus whatever
clothing keys the caller passes in.
"""

from math import cos, pi, sin

SIDES = [(-1, "L"), (1, "R")]


# --------------------------------------------------------------------------- head
def head(c, skin="skin", width=1.0, jaw=1.0):
    c.region = "head"
    rows = [
        (1.40, 0.09, 0.076, 0.10),
        (1.43, 0.075, 0.15 * jaw, 0.16),
        (1.47, 0.055, 0.215 * jaw, 0.22),
        (1.53, 0.032, 0.262, 0.252),
        (1.60, 0.02, 0.29, 0.272),
        (1.68, 0.012, 0.3, 0.279),
        (1.78, 0, 0.298, 0.276),
        (1.86, 0, 0.278, 0.258),
        (1.93, 0, 0.236, 0.22),
        (1.985, 0, 0.14, 0.13),
        (2.0, 0, 0.04, 0.04),
    ]
    c.loft(skin, "Head", [(0, h, f, w * width, r) for h, f, w, r in rows], 28)
    c.oval(skin, "Head", 0, 1.592, 0.29, 0.024, 0.026, 0.02)  # nose
    for s, _ in SIDES:
        c.oval(skin, "Head", s * 0.288 * width, 1.62, 0.0, 0.05, 0.075, 0.04)  # ears
        c.oval("blush", "Head", s * 0.19 * width, 1.565, 0.215, 0.06, 0.026, 0.02, s * 0.5)
    c.region = "body"


def mouth(c, smile=0.01):
    c.region = "head"
    c.strand(
        "lip",
        "Head",
        [
            (-0.045, 1.53 + smile, 0.268, 0.004, 0.004),
            (-0.02, 1.522, 0.279, 0.008, 0.006),
            (0.0, 1.52, 0.281, 0.009, 0.006),
            (0.02, 1.522, 0.279, 0.008, 0.006),
            (0.045, 1.53 + smile, 0.268, 0.004, 0.004),
        ],
        6,
    )
    c.region = "body"


def eyes(c, spread=0.118, height=1.668, size=1.0, brow_lift=0.0):
    """Layered anime eye: lid shadow, sclera, iris, pupil, two catchlights, lash and brow."""
    c.region = "head"
    k = size
    for s, _ in SIDES:
        x = s * spread
        t = s * 0.08
        c.oval("lash", "Eyes", x, height + 0.006, 0.271, 0.067 * k, 0.09 * k, 0.026, t)
        c.oval("sclera", "Eyes", x, height - 0.002, 0.28, 0.06 * k, 0.08 * k, 0.024, t)
        c.oval("iris", "Eyes", x - s * 0.008, height, 0.297, 0.045 * k, 0.07 * k, 0.012, t)
        c.oval("pupil", "Eyes", x - s * 0.008, height + 0.012, 0.306, 0.026 * k, 0.042 * k, 0.007, t)
        c.oval("shine", "Eyes", x - s * 0.024, height + 0.04 * k, 0.314, 0.014, 0.017, 0.004, t)
        c.oval("shine", "Eyes", x + s * 0.008, height - 0.03 * k, 0.312, 0.007, 0.008, 0.003, t)
        # Upper lash line sweeps outward into a small flick.
        c.strand(
            "lash",
            "Eyes",
            [
                (x - s * 0.06 * k, height + 0.05 * k, 0.286, 0.006, 0.006),
                (x - s * 0.01, height + 0.083 * k, 0.29, 0.012, 0.008),
                (x + s * 0.05 * k, height + 0.07 * k, 0.276, 0.012, 0.008),
                (x + s * 0.082 * k, height + 0.05 * k, 0.25, 0.004, 0.004),
            ],
            6,
        )
        b = height + 0.122 + brow_lift
        c.strand(
            "brow",
            "Head",
            [
                (x - s * 0.055, b - 0.006, 0.272, 0.006, 0.006),
                (x, b + 0.008, 0.274, 0.011, 0.007),
                (x + s * 0.06, b - 0.004, 0.25, 0.004, 0.004),
            ],
            6,
        )
    c.region = "body"


# --------------------------------------------------------------------------- body
def torso(c, key, rows, n=18):
    """rows: (height, half-width, half-depth), bottom to top."""
    c.loft(key, "Chest", [(0, h, 0, w, r) for h, w, r in rows], n)


def seam(c, key, h, w, r, thick=0.011):
    c.ring(key, "Chest", h, w, r, thick)


def belt(c, band, buckle, h, w, r, height=0.035):
    c.loft(band, "Chest", [(0, h - height, 0, w, r), (0, h, 0, w * 1.02, r * 1.02), (0, h + height, 0, w, r)], 18)
    c.oval(buckle, "Chest", 0, h, r + 0.004, 0.05, 0.04, 0.012)
    c.oval(band, "Chest", 0, h, r + 0.012, 0.028, 0.02, 0.006)
    c.oval(buckle, "Chest", 0.008, h, r + 0.016, 0.01, 0.022, 0.004)  # tongue


def arm(c, s, d, sleeve, cuff, skin, shoulder=(0.232, 1.27), elbow=(0.312, 1.05), wrist=(0.352, 0.87), bulk=1.0):
    """Upper arm and forearm as separate segments with an elbow seam and a cuff."""
    j = "Arm" + d
    sx, sh = shoulder
    ex, eh = elbow
    wx, wh = wrist
    c.loft(
        sleeve,
        j,
        [
            (s * sx, sh, 0, 0.07 * bulk, 0.07 * bulk),
            (s * (sx + ex) / 2, (sh + eh) / 2, 0.0, 0.08 * bulk, 0.078 * bulk),
            (s * ex, eh + 0.01, 0.01, 0.068 * bulk, 0.066 * bulk),
        ],
        12,
    )
    c.loft(sleeve, j, [(s * ex, eh + 0.02, 0.01, 0.064 * bulk, 0.064 * bulk), (s * ex, eh - 0.02, 0.014, 0.068 * bulk, 0.066 * bulk)], 12)
    c.loft(
        cuff,
        j,
        [
            (s * ex, eh - 0.015, 0.014, 0.069 * bulk, 0.067 * bulk),
            (s * (ex + wx) / 2, (eh + wh) / 2, 0.03, 0.072 * bulk, 0.07 * bulk),
            (s * wx, wh + 0.015, 0.048, 0.064 * bulk, 0.062 * bulk),
        ],
        12,
    )
    return j


def hand(c, s, d, skin, at=(0.361, 0.8, 0.063), size=1.0):
    """Palm with four fingers and an opposed thumb, slightly curled toward the body."""
    j = "Hand" + d
    x, h, f = at
    k = size
    c.oval(skin, j, s * x, h, f, 0.05 * k, 0.056 * k, 0.05 * k)
    for i in range(4):
        ff = f - 0.03 * k + i * 0.021 * k
        length = (0.05, 0.058, 0.055, 0.045)[i] * k
        c.strand(
            skin,
            j,
            [
                (s * (x - 0.004), h - 0.04 * k, ff, 0.014 * k, 0.012 * k),
                (s * (x - 0.012), h - 0.04 * k - length * 0.6, ff + 0.004, 0.013 * k, 0.011 * k),
                (s * (x - 0.028), h - 0.04 * k - length, ff + 0.006, 0.01 * k, 0.009 * k),
            ],
            6,
        )
    c.strand(
        skin,
        j,
        [
            (s * (x - 0.02), h - 0.006, f + 0.04 * k, 0.015 * k, 0.014 * k),
            (s * (x - 0.038), h - 0.03 * k, f + 0.06 * k, 0.013 * k, 0.012 * k),
            (s * (x - 0.05), h - 0.05 * k, f + 0.062 * k, 0.01 * k, 0.01 * k),
        ],
        6,
    )


def leg(c, s, d, trouser, boot, sole, trim, x=0.13, bulk=1.0, boot_top=0.43):
    """Thigh and shin with a seam at the knee, a cuffed boot, and a separate sole and heel."""
    c.loft(
        trouser,
        "Leg" + d,
        [(s * x, h, 0, w * bulk, r * bulk) for h, w, r in [(0.47, 0.092, 0.096), (0.69, 0.112, 0.116), (0.846, 0.095, 0.11)]],
        12,
    )
    c.loft(
        trouser,
        "Knee" + d,
        [(s * x, h, 0, w * bulk, r * bulk) for h, w, r in [(boot_top - 0.02, 0.082, 0.086), (0.47, 0.093, 0.097)]],
        12,
    )
    c.loft(
        boot,
        "Knee" + d,
        [(s * x, h, f, w * bulk, r * bulk) for h, f, w, r in [(0.083, 0, 0.084, 0.092), (0.213, 0, 0.088, 0.09), (boot_top - 0.06, 0, 0.1, 0.102), (boot_top, 0, 0.098, 0.1)]],
        14,
    )
    c.loft(
        trim,
        "Knee" + d,
        [(s * x, h, 0, w * bulk, r * bulk) for h, w, r in [(boot_top - 0.08, 0.104, 0.108), (boot_top - 0.03, 0.124, 0.124), (boot_top, 0.116, 0.118)]],
        14,
    )
    c.oval(trim, "Knee" + d, s * (x + 0.06), boot_top - 0.07, 0.096, 0.024, 0.024, 0.014)
    for i in range(3):  # laces
        c.oval(sole, "Knee" + d, s * x, 0.15 + i * 0.065, 0.09 * bulk, 0.036, 0.007, 0.008)
    c.loft(
        boot,
        "Foot" + d,
        [(s * x, h, f, w, r) for h, f, w, r in [(0.03, 0.046, 0.104, 0.165), (0.075, 0.052, 0.112, 0.176), (0.13, 0.036, 0.106, 0.15), (0.185, 0, 0.088, 0.094)]],
        14,
    )
    c.loft(sole, "Foot" + d, [(s * x, h, f, w, r) for h, f, w, r in [(0.0, 0.05, 0.1, 0.168), (0.035, 0.05, 0.11, 0.178)]], 14)
    c.oval(sole, "Foot" + d, s * x, 0.03, -0.09, 0.07, 0.03, 0.04)  # heel


# --------------------------------------------------------------------------- hair
def hair_cap(c, base, light, back=1.0, crown=1.0):
    c.region = "head"
    c.oval(base, "Head", 0, 1.719, -0.102, 0.354, 0.366 * back, 0.285, n=24, rings=9)
    c.oval(base, "Head", 0, 1.891, 0.014, 0.336 * crown, 0.202, 0.311, n=24, rings=9)
    c.oval(light, "Head", -0.08, 1.98, 0.04, 0.16, 0.06, 0.18, 0.3, n=16)  # crown sheen
    c.region = "body"


def side_locks(c, base, light, count=5, drop=1.405, flare=0.049):
    c.region = "head"
    for s, _ in SIDES:
        for i in range(count):
            f = 0.177 - i * 0.103
            c.strand(
                base if i % 2 == 0 else light,
                "Head",
                [
                    (s * (0.278 + flare * sin(i)), drop + 0.025 * i, f, 0.01, 0.008),
                    (s * 0.302, 1.48 + 0.02 * i, f, 0.05, 0.056),
                    (s * 0.306, 1.62, f, 0.072, 0.078),
                    (s * 0.297, 1.766, f, 0.079, 0.088),
                    (s * 0.24, 1.937, f * 0.8, 0.071, 0.078),
                    (s * 0.078, 2.06, 0, 0.048, 0.048),
                ],
                8,
            )
    c.region = "body"


def bangs(c, base, light, xs=(-0.257, -0.194, -0.083, 0.023, 0.134, 0.227), length=1.0):
    c.region = "head"
    for i, x in enumerate(xs):
        z = 0.311 - x * x * 1.24
        tip = 1.86 - (1.86 - (1.735 + 0.077 * sin(i * 2))) * length
        c.strand(
            base if i in (0, 2, 3, 5) else light,
            "Head",
            [
                (x - 0.043, tip, z, 0.005, 0.006),
                (x - 0.02, (tip + 1.86) / 2, z + 0.004, 0.04, 0.03),
                (x, 1.86, z, 0.068, 0.047),
                (x * 0.88, 1.969, z * 0.78, 0.091, 0.066),
                (x * 0.65, 2.038, z * 0.48, 0.082, 0.055),
                (0.041, 2.087, 0.034, 0.018, 0.018),
            ],
            8,
        )
    c.region = "body"


def ahoge(c, key):
    """The single upturned strand on the crown."""
    c.region = "head"
    c.strand(key, "Head", [(0.02, 2.06, 0.02, 0.022, 0.018), (0.05, 2.15, -0.02, 0.016, 0.012), (0.11, 2.17, -0.07, 0.004, 0.004)], 6)
    c.region = "body"


def beard(c, key, light, length=0.18):
    c.region = "head"
    c.loft(
        key,
        "Head",
        [
            (0, 1.6, 0.17, 0.27, 0.11),
            (0, 1.52, 0.23, 0.24, 0.09),
            (0, 1.45, 0.25, 0.2, 0.08),
            (0, 1.43 - length * 0.5, 0.24, 0.15, 0.07),
            (0, 1.43 - length, 0.2, 0.04, 0.03),
        ],
        18,
    )
    for s, _ in SIDES:  # moustache
        c.strand(light, "Head", [(s * 0.01, 1.56, 0.29, 0.02, 0.014), (s * 0.07, 1.55, 0.28, 0.026, 0.018), (s * 0.13, 1.52, 0.24, 0.008, 0.008)], 6)
    c.region = "body"


def tie_up(c, key, at=(0, 1.86, -0.3), size=0.13):
    """Bun or tied-back hair."""
    c.region = "head"
    x, h, f = at
    c.oval(key, "Head", x, h, f, size, size, size * 0.9, n=16)
    c.region = "body"


def goggles(c, strap, rim, lens, h=1.9):
    c.region = "head"
    c.ring(strap, "Head", h, 0.33, 0.31, 0.016, 0.0, 24)
    for s, _ in SIDES:
        c.loft(rim, "Head", [(s * 0.12, h + 0.0, 0.28, 0.07, 0.022), (s * 0.12, h + 0.03, 0.3, 0.076, 0.028)], 12, 0.0, (0, 0, 0))
        c.oval(lens, "Head", s * 0.12, h + 0.04, 0.31, 0.056, 0.05, 0.012)
    c.region = "body"


def circle(n):
    return [(cos(2 * pi * i / n), sin(2 * pi * i / n)) for i in range(n)]

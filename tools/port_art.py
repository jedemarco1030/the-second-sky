"""Optional offline rebuild: Python 3 + Pillow, from the project root."""

from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

src = Path("art_src/port")
out = Path("art/port")
out.mkdir(exist_ok=True)
rng = Random(308)
atlas = Image.open(src / "atlas.png").convert("RGBA")
for i, name in enumerate(["house", "works", "boat", "grass"]):
    x, y = 512 * (i % 2), 512 * (i // 2)
    obj = atlas.crop((x, y, x + 512, y + 512))
    obj.putdata(
        [
            (0, 0, 0, 0) if min(r, b) > g + 70 else (r, g, b, a)
            for r, g, b, a in obj.getdata()
        ]
    )
    obj = obj.crop(obj.getbbox())
    width = [192, 192, 136, 60][i]
    obj.resize(
        (width, round(width * obj.height / obj.width)), Image.Resampling.LANCZOS
    ).save(out / (name + ".png"))
Image.open(src / "bay.png").resize((768, 432), Image.Resampling.LANCZOS).save(
    out / "bay.png"
)
for name, palette in [
    ("stone", [(120, 123, 153), (142, 137, 159), (109, 118, 145), (152, 147, 166)]),
    ("wood", [(146, 95, 80), (167, 119, 92), (125, 80, 73)]),
]:
    tile = Image.new("RGB", (128, 128), "#38344e")
    d = ImageDraw.Draw(tile)
    for y in range(0, 128, 16):
        w = 32 if name == "stone" else 128
        for x in range(-16 if y % 32 and w == 32 else 0, 128, w):
            c = rng.choice(palette)
            d.rounded_rectangle(
                (x, y, x + w - 2, y + 14), radius=3 if w == 32 else 1, fill=c
            )
            d.line((x + 2, y + 1, x + w - 4, y + 1), fill=tuple(k + 29 for k in c))
            for _ in range(w):
                a, b = x + rng.randrange(2, w - 3), y + rng.randrange(2, 14)
                shift = rng.randint(-17, 12)
                d.line(
                    (a, b, min(x + w - 3, a + rng.randrange(2 if w == 32 else 20)), b),
                    tuple(k + shift for k in c),
                )
            if w == 128:
                for a in [3, 122]:
                    d.rectangle((a, y + 7, a + 1, y + 8), fill="#493447")
    tile.save(out / (name + ".png"))
blade = Image.new("RGBA", (7, 24))
d = ImageDraw.Draw(blade)
d.rectangle((2, 3, 4, 22), fill="#1b2542")
d.polygon([(3, 0), (5, 4), (4, 16), (2, 16), (1, 4)], fill="#51c5dd", outline="#182742")
d.line((3, 3, 3, 15), fill="#efffff")
d.rectangle((0, 16, 6, 17), fill="#ffbc4a")
d.point((3, 22), fill="#ffbc4a")
blade.save(out / "blade.png")

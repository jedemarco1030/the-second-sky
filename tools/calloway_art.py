"""Offline Pillow pass for the HD-2D scene only. Run from repository root."""

from pathlib import Path
from PIL import Image, ImageFilter

src = Path("art_src/port")
out = Path("art/port")


def sheet(name, cuts, green=False):
    image = Image.open(src / (name + ".png")).convert("RGB")
    mask = Image.new("L", image.size)
    mask.putdata(
        [
            0 if (g - max(r, b) if green else min(r, b) - g) > 42 else 255
            for r, g, b in image.getdata()
        ]
    )
    image.putalpha(mask.filter(ImageFilter.MedianFilter(5)))
    for a, b in zip(cuts, cuts[1:]):
        obj = image.crop((a, 0, b, image.height))
        yield obj.crop(obj.getbbox())


def pixel(obj, height):
    size = (round(obj.width * height / obj.height), height)
    obj = obj.resize(size, Image.Resampling.LANCZOS)
    alpha = obj.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    obj = obj.convert("RGB").quantize(64, dither=Image.Dither.NONE).convert("RGBA")
    obj.putalpha(alpha)
    return obj


for obj, name in zip(sheet("fixtures", [0, 576, 1152, 1728]), ["dial", "sign", "gear"]):
    pixel(obj, 96).save(out / (name + ".png"))
for name in ("waves", "slate", "paving"):
    Image.open(src / (name + ".png")).resize((256, 256), Image.Resampling.LANCZOS).save(
        out / (name + ".png")
    )
for source, names in [
    ("cargo", ["nets", "fruit", "radio"]),
    ("shore", ["rocks", "bush", "flowers"]),
]:
    for obj, name in zip(sheet(source, [0, 576, 1152, 1728]), names):
        pixel(obj, 80).save(out / (name + ".png"))
for obj, name in zip(sheet("crew", [0, 512, 1024], True), ["nell", "tovan"]):
    pixel(obj, 88).save(out / (name + ".png"))
pixel(next(sheet("blade", [0, 864], True)), 60).save(out / "saber.png")

# Preserve the painted face across all poses. Articulate the boots from the hip
# down with two contact poses and alternating lifted passing poses.
front, profile, back = sheet("mira", [0, 480, 860, 1344], True)
atlas = Image.new("RGBA", (320, 288))
for row, obj in enumerate((front, back, profile)):
    body = pixel(obj, 88)
    base = Image.new("RGBA", (64, 96))
    base.alpha_composite(body, ((64 - body.width) // 2, 8))
    for col, stride in enumerate((0, 1, 0, -1, 0)):
        if row == 2 and col:
            continue
        frame = Image.new("RGBA", base.size)
        lift = int(col in (2, 4)) * 2
        frame.alpha_composite(base.crop((0, 0, 64, 68)), (0, -lift))
        for side in (-1, 1):
            x = 0 if side < 0 else 32
            raised = (
                stride * side == 1 or (col == 2 and side < 0) or (col == 4 and side > 0)
            )
            for y in range(68, 96):
                t = (y - 68) / 27
                dx = round(
                    t
                    * (
                        abs(stride) * side * (8 if row == 2 else 2)
                        + (3 if raised and row == 2 else 0)
                    )
                )
                dy = round(t * (5 if raised else 0) + (1 - t) * lift)
                frame.alpha_composite(
                    base.crop((x, y, x + 32, y + 1)), (x + dx, y - dy)
                )
        atlas.alpha_composite(frame, (col * 64, row * 96))
for i, pose in enumerate(sheet("stride", [0, 336, 672, 1008, 1344], True)):
    sprite = pixel(pose, 88 if i % 2 else 86)
    frame = Image.new("RGBA", (64, 96))
    frame.alpha_composite(sprite, ((64 - sprite.width) // 2, 96 - sprite.height))
    atlas.paste(frame, ((i + 1) * 64, 192))
atlas.save(out / "courier.png")

"""Cuts the "Holiday Nights" winter event's art out of the Codex-generated sources in Tools/Art/holiday/src.

The sources are painted on flat chroma-key green (frost, snow on black); the prompts that made them are in
Tools/Art/holiday/prompts (holiday/generate.sh re-runs one of them through `codex exec`). This script mattes the
background out, crops and sizes every sprite and writes the PNGs into Assets/_Hauntscope/Art/Sprites/UI/Holiday.
The banner source is 3:1, so the strip is composed from it: tree and fireplace keep their size at the edges and the
calm centre is a mirrored tile of the dark middle. Needs numpy, scipy and Pillow. Run: python -I Tools/Art/holiday_sprites.py
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Tools", "Art", "holiday", "src")
OUT = os.path.join(ROOT, "Assets", "_Hauntscope", "Art", "Sprites", "UI", "Holiday")


def load(name):
    return Image.open(os.path.join(SRC, name + ".png")).convert("RGB")


def key_green(image):
    """Mattes the flat green out: alpha from how much of the pixel is pure key colour, then the key is subtracted from
    the edge pixels so no green fringe is left. Dark fir foliage has a small green dominance and stays opaque."""
    rgb = np.asarray(image).astype(np.float32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    dominance = g - np.maximum(r, b)
    alpha = np.clip((250.0 - dominance) / 215.0, 0.0, 1.0)
    alpha = np.where(alpha < 0.12, 0.0, alpha)
    safe = np.maximum(alpha, 1e-3)[..., None]
    key = np.array([0.0, 255.0, 0.0], dtype=np.float32)
    fg = np.where(alpha[..., None] < 0.995, (rgb - (1.0 - alpha[..., None]) * key) / safe, rgb)
    fg = np.clip(fg, 0.0, 255.0)
    fg[..., 1] = np.where(alpha < 0.995, np.minimum(fg[..., 1], np.maximum(fg[..., 0], fg[..., 2]) + 12.0), fg[..., 1])
    near = ndimage.distance_transform_edt(alpha > 0.0) < 60.0
    warm = near & (fg[..., 0] > 60.0) & (fg[..., 1] > fg[..., 0]) & (fg[..., 2] < 0.5 * fg[..., 1])
    fg[..., 1] = np.where(warm, fg[..., 0], fg[..., 1])
    out = np.dstack([fg, alpha * 255.0]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def key_black(image):
    """Luminance becomes opacity, so glowing light on black lands as light on transparent."""
    rgb = np.asarray(image).astype(np.float32) / 255.0
    alpha = np.clip(rgb.max(axis=2) * 1.35 - 0.04, 0.0, 1.0)
    safe = np.maximum(alpha, 1e-3)[..., None]
    color = np.clip(rgb / safe, 0.0, 1.0)
    out = np.dstack([color, alpha]) * 255.0
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def bbox_of(image, threshold=24):
    alpha = image.getchannel("A").point(lambda v: 255 if v > threshold else 0)
    return alpha.getbbox()


def main_part(image, gap=40):
    """Drops the slivers of neighbouring sprites that a sheet crop picks up: keeps the biggest blob of opaque pixels."""
    alpha = np.asarray(image.getchannel("A")) > 24
    labels, count = ndimage.label(ndimage.binary_dilation(alpha, iterations=gap))
    if count < 2:
        return image
    sizes = ndimage.sum(alpha, labels, range(1, count + 1))
    keep = labels == (int(np.argmax(sizes)) + 1)
    cleaned = np.asarray(image).copy()
    cleaned[..., 3] = np.where(keep, cleaned[..., 3], 0)
    return Image.fromarray(cleaned, "RGBA")


def square_crop(image, box, pad):
    """The box padded by pad (a fraction) and widened to a square; the canvas is extended where the box runs out."""
    left, top, right, bottom = box
    side = int(max(right - left, bottom - top) * (1.0 + pad * 2.0))
    cx, cy = (left + right) // 2, (top + bottom) // 2
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(image, (side // 2 - cx, side // 2 - cy))
    return canvas


def fit(image, size, pad=0.04):
    return square_crop(image, bbox_of(image), pad).resize((size, size), Image.LANCZOS)


def save(image, name, folder=OUT):
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, name + ".png")
    image.save(path)
    print("wrote", os.path.relpath(path, ROOT), image.size)


def sheet_sprites(source, boxes, pad, size=256, gap=40):
    sheet = key_green(load(source))
    for name, box in boxes.items():
        save(fit(main_part(sheet.crop(box), gap), size, pad), name)


def lures():
    sheet_sprites("lures", {
        "LureTree": (100, 20, 590, 620),
        "LureGift": (640, 90, 1170, 600),
        "LureCandle": (60, 650, 590, 1190),
        "LureSled": (610, 700, 1230, 1190),
    }, 0.15)


def filters():
    sheet_sprites("filters", {
        "FilterFrost": (40, 30, 620, 610),
        "FilterSnow": (630, 30, 1220, 610),
        "FilterFrame": (310, 600, 940, 1210),
    }, 0.04)


def skins():
    sheet_sprites("skins", {
        "SkinFrosty": (0, 0, 887, 887),
        "SkinGarland": (887, 0, 1774, 887),
    }, 0.02, gap=10)


def mirror_tile(strip, width):
    """Repeats the strip left to right, flipping every other copy so the joins are seamless."""
    tiles, x, flip = [], 0, False
    while x < width:
        tiles.append(strip.transpose(Image.FLIP_LEFT_RIGHT) if flip else strip)
        x += strip.width
        flip = not flip
    canvas = Image.new("RGB", (x, strip.height))
    px = 0
    for tile in tiles:
        canvas.paste(tile, (px, 0))
        px += tile.width
    return canvas.crop((0, 0, width, strip.height))


def banner(width=1440, height=224):
    """The title sits in the middle of the strip: the tree and window keep the left edge, the fireplace the right edge,
    and everything between is the source's dark, snowy centre."""
    image = load("banner")
    top, bottom = 76, 594
    scale = height / float(bottom - top)
    band = image.crop((0, top, image.width, bottom))
    scaled = band.resize((int(round(band.width * scale)), height), Image.LANCZOS)
    left_w, right_w = int(round(676 * scale)), int(round((image.width - 1504) * scale))
    centre = scaled.crop((int(round(700 * scale)), 0, int(round(1480 * scale)), height))
    canvas = mirror_tile(centre, width)
    ramp = 110

    def blend(side, x0, fade_left):
        alpha = np.ones(side.size[::-1], dtype=np.float32)
        t = np.clip(np.arange(side.width, dtype=np.float32) / ramp, 0.0, 1.0)
        alpha[:] = (t if fade_left else t[::-1])[None, :]
        alpha = alpha * alpha * (3.0 - 2.0 * alpha)
        base = np.asarray(canvas.crop((x0, 0, x0 + side.width, height))).astype(np.float32)
        mixed = base * (1.0 - alpha[..., None]) + np.asarray(side).astype(np.float32) * alpha[..., None]
        canvas.paste(Image.fromarray(mixed.astype(np.uint8)), (x0, 0))

    blend(scaled.crop((0, 0, left_w, height)), 0, False)
    blend(scaled.crop((scaled.width - right_w, 0, scaled.width, height)), width - right_w, True)
    save(canvas.convert("RGBA"), "HolidayBanner")


def frost(size=768):
    save(key_black(load("frost")).resize((size, size), Image.LANCZOS), "FrostCorner")


def seamless(image):
    """Cross-fades the picture with a copy rolled by half a tile, so the left/right and top/bottom edges continue."""
    rgb = np.asarray(image).astype(np.float32)
    h, w = rgb.shape[:2]
    rolled = np.roll(rgb, (h // 2, w // 2), axis=(0, 1))
    wy = np.sin(np.linspace(0.0, np.pi, h, dtype=np.float32)) ** 2
    wx = np.sin(np.linspace(0.0, np.pi, w, dtype=np.float32)) ** 2
    weight = (wy[:, None] * wx[None, :])[..., None]
    mixed = np.maximum(rgb * weight, rolled * (1.0 - weight))
    return Image.fromarray(mixed.clip(0, 255).astype(np.uint8))


def snow(size=512):
    save(key_black(seamless(load("snow"))).resize((size, size), Image.LANCZOS), "SnowFlakes")


def garland(width=1024, height=128):
    """The strip is the garland's own bounding box: full width, scaled to the target width and centred in the height."""
    sheet = key_green(load("garland"))
    left, top, right, bottom = bbox_of(sheet)
    crop = sheet.crop((0, top, sheet.width, bottom))
    scale = width / float(crop.width)
    resized = crop.resize((width, max(1, int(round(crop.height * scale)))), Image.LANCZOS)
    if resized.height > height:
        resized = resized.resize((width, height), Image.LANCZOS)
    canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    canvas.paste(resized, (0, (height - resized.height) // 2))
    save(canvas, "GarlandStrip")


def main():
    save(fit(key_green(load("emblem")), 256, 0.04), "HolidayEmblem")
    save(fit(key_green(load("advent")), 256, 0.06), "AdventIcon")
    save(fit(key_green(load("trophy")), 256, 0.06), "TrophyHost")
    banner()
    lures()
    filters()
    skins()
    frost()
    snow()
    garland()


if __name__ == "__main__":
    main()

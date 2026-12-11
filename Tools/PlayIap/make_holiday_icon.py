"""Builds icons/holiday_bundle.png (1024x1024) for the Play Console product icon.

The other icons are drawn by Scripts/Editor/IapIconGenerator.cs; this one reuses the finished full-colour
HolidayEmblem sprite on the same camcorder background (dark screen, warm glow, scan lines, viewfinder corners).
Play crops the edges and corners into a hexagon, so the emblem sits in the central ~60% and the background is full-bleed.

    python -I Tools/PlayIap/make_holiday_icon.py
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
EMBLEM = ROOT / 'Assets/_Hauntscope/Art/Sprites/UI/Holiday/HolidayEmblem.png'
OUT = Path(__file__).resolve().parent / 'icons/holiday_bundle.png'
SIZE = 1024
GLOW = (255, 181, 71)
BRACKET = (44, 173, 79)
BACKDROP = (7, 11, 14)
EMBLEM_SHARE = 0.60
BRACKET_INSET = 96
BRACKET_LENGTH = 120
BRACKET_WIDTH = 9
SCAN_STEP = 4


def background():
    image = Image.new('RGB', (SIZE, SIZE), BACKDROP)
    glow = Image.new('L', (SIZE, SIZE), 0)
    ImageDraw.Draw(glow).ellipse((SIZE * 0.2, SIZE * 0.2, SIZE * 0.8, SIZE * 0.8), fill=200)
    glow = glow.filter(ImageFilter.GaussianBlur(SIZE * 0.17))
    image.paste(Image.new('RGB', (SIZE, SIZE), tuple(int(c * 0.6) for c in GLOW)), mask=glow)
    scan = Image.new('L', (SIZE, SIZE), 0)
    draw = ImageDraw.Draw(scan)
    for y in range(0, SIZE, SCAN_STEP):
        draw.line((0, y, SIZE, y), fill=26)
    image.paste(Image.new('RGB', (SIZE, SIZE), (0, 0, 0)), mask=scan)
    return image


def brackets(image):
    draw = ImageDraw.Draw(image)
    near, far = BRACKET_INSET, SIZE - BRACKET_INSET
    for x, sx in ((near, 1), (far, -1)):
        for y, sy in ((near, 1), (far, -1)):
            draw.line((x, y, x + sx * BRACKET_LENGTH, y), fill=BRACKET, width=BRACKET_WIDTH)
            draw.line((x, y, x, y + sy * BRACKET_LENGTH), fill=BRACKET, width=BRACKET_WIDTH)


def emblem():
    sprite = Image.open(EMBLEM).convert('RGBA')
    sprite = sprite.crop(sprite.getbbox())
    side = int(SIZE * EMBLEM_SHARE)
    scale = side / max(sprite.size)
    return sprite.resize((round(sprite.width * scale), round(sprite.height * scale)), Image.LANCZOS)


def main():
    image = background()
    brackets(image)
    sprite = emblem()
    at = ((SIZE - sprite.width) // 2, (SIZE - sprite.height) // 2)

    halo = Image.new('L', (SIZE, SIZE), 0)
    halo.paste(sprite.getchannel('A'), at)
    halo = halo.filter(ImageFilter.GaussianBlur(34)).point(lambda v: min(255, int(v * 1.6)))
    image.paste(Image.new('RGB', (SIZE, SIZE), GLOW), mask=ImageChops.multiply(halo, Image.new('L', (SIZE, SIZE), 150)))

    image.paste(sprite, at, sprite)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    image.save(OUT)
    print('saved %s (%dx%d)' % (OUT, SIZE, SIZE))
    return 0


if __name__ == '__main__':
    sys.exit(main())

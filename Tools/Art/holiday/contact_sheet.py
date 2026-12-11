"""Contact sheet of the Holiday sprites on the game's navy background, labeled. Usage: python -I contact_sheet.py <out.png>"""
import os
import sys

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
FOLDER = os.path.join(ROOT, "Assets", "_Hauntscope", "Art", "Sprites", "UI", "Holiday")
BG = (11, 15, 20, 255)

names = sorted(f[:-4] for f in os.listdir(FOLDER) if f.endswith(".png"))
small = [n for n in names if Image.open(os.path.join(FOLDER, n + ".png")).size[0] <= 300]
wide = [n for n in names if n not in small]
cols, cell = 4, 300
rows = (len(small) + cols - 1) // cols
height = rows * (cell + 24) + sum(Image.open(os.path.join(FOLDER, n + ".png")).size[1] * 1000 // Image.open(os.path.join(FOLDER, n + ".png")).size[0] + 40 for n in wide) + 20
sheet = Image.new("RGBA", (cols * cell, height), BG)
draw = ImageDraw.Draw(sheet)
for i, n in enumerate(small):
    img = Image.open(os.path.join(FOLDER, n + ".png")).convert("RGBA")
    x, y = (i % cols) * cell + (cell - img.width) // 2, (i // cols) * (cell + 24) + 4
    sheet.alpha_composite(img, (x, y))
    draw.text((x, y + img.height + 4), n, fill=(255, 209, 102, 255))
y = rows * (cell + 24) + 10
for n in wide:
    img = Image.open(os.path.join(FOLDER, n + ".png")).convert("RGBA")
    w = cols * cell - 20
    img = img.resize((w, img.height * w // img.width))
    draw.text((10, y), n, fill=(255, 209, 102, 255))
    sheet.alpha_composite(img, (10, y + 16))
    y += img.height + 40
sheet.convert("RGB").save(sys.argv[1])

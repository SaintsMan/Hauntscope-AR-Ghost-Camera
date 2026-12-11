# Textures of the festive parlor (GDD 5.45): oak floor, damask wallpaper, wainscot panels, a worn rug, plaster ceiling,
# the winter night behind the window and the snow outside. Procedural so anyone can rebuild them:
#   python -I Tools/Art/holiday_room_textures.py
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Hauntscope', 'Art', 'Models', 'Holiday', 'Textures')
rng = np.random.default_rng(1225)


def noise(size, scale, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    h, w = size
    acc = np.zeros(size, np.float32)
    amp, total = 1.0, 0.0
    for o in range(octaves):
        s = max(1, int(scale * (2 ** o)))
        small = r.random((s + 1, s + 1)).astype(np.float32)
        img = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        acc += np.asarray(img, np.float32) / 255 * amp
        total += amp
        amp *= 0.5
    return acc / total


def tileable(fn, size):
    # Blend four shifted copies so the noise wraps.
    a = fn(size)
    h, w = size
    yy, xx = np.mgrid[0:h, 0:w]
    wx = np.minimum(xx, w - xx) / (w / 2)
    wy = np.minimum(yy, h - yy) / (h / 2)
    b = np.roll(a, (h // 2, w // 2), (0, 1))
    m = np.clip(np.minimum(wx, wy) * 2, 0, 1)
    return a * m + b * (1 - m)


def save(arr, name):
    arr = np.clip(arr, 0, 1)
    Image.fromarray((arr * 255).astype(np.uint8)).save(os.path.join(OUT, name))
    print('wrote', name)


def floor():
    W = H = 1024
    planks = 8
    ph = H // planks
    img = np.zeros((H, W, 3), np.float32)
    grain = tileable(lambda s: noise(s, 3, 5, 3), (H, W))
    fine = np.asarray(Image.fromarray((rng.random((H, 64)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    base = np.array([0.56, 0.32, 0.16])
    for p in range(planks):
        y0 = p * ph
        offset = rng.integers(0, W)
        seams = [offset % W, (offset + W // 2) % W]
        tone = rng.uniform(0.75, 1.15)
        hue = rng.uniform(-0.03, 0.03)
        for y in range(y0, y0 + ph):
            row = base * tone + np.array([hue, hue * 0.5, 0])
            stripe = 0.82 + 0.25 * fine[y] * grain[y]
            img[y] = row[None, :] * stripe[:, None]
        for s in seams:
            img[y0:y0 + ph, max(0, s - 1):s + 2] *= 0.35
        img[y0:y0 + 2] *= 0.3
    knots = rng.integers(0, W, (14, 2))
    yy, xx = np.mgrid[0:H, 0:W]
    for ky, kx in knots:
        d = np.sqrt((xx - kx) ** 2 * 0.25 + (yy - ky) ** 2)
        img *= (1 - 0.35 * np.exp(-d ** 2 / 60))[:, :, None]
    save(img, 'room_floor_albedo.png')


def wallpaper():
    S = 512
    img = Image.new('RGB', (S, S), (30, 64, 52))
    d = ImageDraw.Draw(img)
    gold = (86, 112, 76)
    for cx, cy in [(S // 2, S // 2), (0, 0), (S, 0), (0, S), (S, S)]:
        for r in range(130, 20, -22):
            d.ellipse([cx - r * 0.55, cy - r, cx + r * 0.55, cy + r], outline=gold, width=3)
        d.polygon([(cx, cy - 150), (cx + 40, cy), (cx, cy + 150), (cx - 40, cy)], outline=gold)
    for cx, cy in [(S // 2, 0), (0, S // 2), (S, S // 2), (S // 2, S)]:
        for k in range(6):
            a = k * np.pi / 3
            d.ellipse([cx + 34 * np.cos(a) - 14, cy + 34 * np.sin(a) - 14, cx + 34 * np.cos(a) + 14, cy + 34 * np.sin(a) + 14], outline=gold, width=2)
        d.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=gold)
    for x in range(0, S, 64):
        d.line([(x, 0), (x, S)], fill=(36, 72, 58), width=1)
    arr = np.asarray(img.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
    arr *= (0.85 + 0.25 * tileable(lambda s: noise(s, 2, 4, 9), (S, S)))[:, :, None]
    save(arr, 'room_wallpaper_albedo.png')


def wainscot():
    S = 512
    grain = tileable(lambda s: noise(s, 4, 5, 5), (S, S))
    base = np.array([0.24, 0.13, 0.07])
    img = base[None, None, :] * (0.8 + 0.35 * grain)[:, :, None]
    m = 46
    yy, xx = np.mgrid[0:S, 0:S]
    inner = (xx > m) & (xx < S - m) & (yy > m) & (yy < S - m)
    img[inner] *= 1.12
    edge = (np.abs(xx - m) < 4) | (np.abs(xx - (S - m)) < 4) | (np.abs(yy - m) < 4) | (np.abs(yy - (S - m)) < 4)
    img[edge & ~((xx < m - 4) | (xx > S - m + 4) | (yy < m - 4) | (yy > S - m + 4))] *= 0.45
    hi = (np.abs(xx - m - 5) < 2) | (np.abs(yy - m - 5) < 2)
    img[hi & inner] *= 1.5
    save(img, 'room_wainscot_albedo.png')


def rug():
    W, H = 1024, 704
    img = Image.new('RGB', (W, H), (92, 18, 22))
    d = ImageDraw.Draw(img)
    navy, gold, cream = (22, 30, 58), (176, 128, 52), (198, 170, 120)
    for i, (inset, col) in enumerate([(18, navy), (52, gold), (60, navy), (110, gold), (116, (92, 18, 22))]):
        d.rectangle([inset, inset, W - inset, H - inset], outline=col, width=30 if i in (0, 3) else 6)
    for x in range(40, W - 40, 44):
        for y in (34, H - 34):
            d.polygon([(x, y - 9), (x + 9, y), (x, y + 9), (x - 9, y)], fill=cream)
    for y in range(40, H - 40, 44):
        for x in (34, W - 34):
            d.polygon([(x, y - 9), (x + 9, y), (x, y + 9), (x - 9, y)], fill=cream)
    cx, cy = W // 2, H // 2
    for r, col in [(230, navy), (190, gold), (170, (92, 18, 22)), (120, navy), (80, gold), (60, (92, 18, 22)), (26, cream)]:
        d.polygon([(cx, cy - r * 0.95), (cx + r * 1.4, cy), (cx, cy + r * 0.95), (cx - r * 1.4, cy)], fill=col)
    for sx, sy in [(1, 1), (-1, 1), (1, -1), (-1, -1)]:
        px, py = cx + sx * 330, cy + sy * 190
        for r, col in [(70, navy), (50, gold), (30, (92, 18, 22))]:
            d.polygon([(px, py - r), (px + r, py), (px, py + r), (px - r, py)], fill=col)
    arr = np.asarray(img.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    wear = noise((H, W), 3, 5, 21)
    pile = np.asarray(Image.fromarray((rng.random((H, W)) * 255).astype(np.uint8)), np.float32) / 255
    arr *= (0.78 + 0.22 * wear + 0.08 * pile)[:, :, None]
    arr = arr * 0.85 + 0.15 * arr.mean(axis=2, keepdims=True) * 1.1
    save(arr, 'room_rug_albedo.png')


def plaster():
    S = 512
    n = tileable(lambda s: noise(s, 6, 5, 33), (S, S))
    base = np.array([0.55, 0.5, 0.43])
    save(base[None, None, :] * (0.85 + 0.2 * n)[:, :, None], 'room_plaster_albedo.png')


def night():
    W, H = 2048, 1024
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    t = yy / H
    top = np.array([0.02, 0.035, 0.09])
    mid = np.array([0.09, 0.14, 0.27])
    sky = top[None, None, :] * (1 - t[:, :, None]) + mid[None, None, :] * t[:, :, None]
    stars = rng.random((H, W)) > 0.9985
    sky[stars & (t < 0.55)] = 0.85
    moon_x, moon_y = W * 0.68, H * 0.2
    dm = np.sqrt((xx - moon_x) ** 2 + (yy - moon_y) ** 2)
    sky += (np.exp(-dm ** 2 / (2 * 160 ** 2)) * 0.25)[:, :, None] * np.array([0.6, 0.75, 1.0])
    sky[dm < 46] = np.array([0.92, 0.95, 1.0])
    img = Image.fromarray((np.clip(sky, 0, 1) * 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    horizon = int(H * 0.66)
    for layer, (col, base_h, step) in enumerate([((22, 34, 58), 230, 70), ((12, 20, 36), 300, 95)]):
        x = -40
        while x < W + 40:
            h = base_h * rng.uniform(0.6, 1.2)
            w = h * 0.42
            gy = horizon + layer * 40
            d.polygon([(x, gy - h), (x + w / 2, gy), (x - w / 2, gy)], fill=col)
            x += step * rng.uniform(0.6, 1.3)
    d.rectangle([0, horizon + 30, W, H], fill=(150, 168, 196))
    for _ in range(9):
        wx = rng.uniform(0, W)
        d.rectangle([wx, horizon - 40, wx + 18, horizon - 22], fill=(255, 196, 110))
    img = img.filter(ImageFilter.GaussianBlur(1.0))
    img.save(os.path.join(OUT, 'room_night_sky.png'))
    print('wrote room_night_sky.png')


def snow():
    S = 512
    n = tileable(lambda s: noise(s, 5, 5, 44), (S, S))
    base = np.array([0.82, 0.88, 0.98])
    save(base[None, None, :] * (0.9 + 0.12 * n)[:, :, None], 'room_snow_albedo.png')


def flake():
    S = 64
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    d = np.sqrt((xx - S / 2 + 0.5) ** 2 + (yy - S / 2 + 0.5) ** 2) / (S / 2)
    a = np.clip(1 - d, 0, 1) ** 2.2
    rgba = np.dstack([np.ones_like(a), np.ones_like(a), np.ones_like(a), a])
    Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'room_soft_dot.png'))
    print('wrote room_soft_dot.png')


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    floor(); wallpaper(); wainscot(); rug(); plaster(); night(); snow(); flake()

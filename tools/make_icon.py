"""Generates the FrameHawk icon: src/FrameHawk.Desktop/Assets/framehawk.ico + .png and assets/framehawk-256.png.
Run: python tools/make_icon.py   (needs Pillow)

A coral-to-magenta tile holding a white stage. On it a ball bounces along an arc, with onion skins of the frames
before it (blue) and after it (green), and under the stage sits a strip of timeline frames with keyframe dots and a
red playhead.
"""
from PIL import Image, ImageDraw, ImageFilter
import os

S = 1024
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.dirname(here)


def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def grad(box, c0, c1, vertical=0.65):
    x0, y0, x1, y1 = box
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = g.load()
    for y in range(max(0, int(y0)), min(S, int(y1))):
        for x in range(max(0, int(x0)), min(S, int(x1))):
            t = (x - x0) / (x1 - x0) * (1 - vertical) + (y - y0) / (y1 - y0) * vertical
            px[x, y] = lerp(c0, c1, t)
    return g


def mask_of(draw_fn):
    m = Image.new("L", (S, S), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def shadow(m, color, blur, offset):
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh.paste(color, (0, 0), m)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)), offset)


BIG = 4

img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Tile
tile = [96, 96, 928, 928]
tile_mask = mask_of(lambda d: d.rounded_rectangle(tile, radius=196, fill=255))
shadow(mask_of(lambda d: d.rounded_rectangle([110, 130, 914, 934], radius=190, fill=255)), (80, 10, 30, 130), 34, (0, 0))
img.paste(grad(tile, (255, 150, 92, 255), (196, 40, 120, 255)), (0, 0), tile_mask)
hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(hl).ellipse([60, -260, 964, 360], fill=(255, 255, 255, 50))
hl = hl.filter(ImageFilter.GaussianBlur(40))
img.paste(hl, (0, 0), Image.composite(hl.split()[3], Image.new("L", (S, S), 0), tile_mask))

# Stage: white bezel, warm light stage with a floor line
mx0, my0, mx1, my1 = 196, 196, 828, 610
bezel = mask_of(lambda d: d.rounded_rectangle([mx0, my0, mx1, my1], radius=44, fill=255))
shadow(bezel, (70, 10, 30, 150), 24, (0, 16))
img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), bezel)
sx0, sy0, sx1, sy1 = mx0 + 26, my0 + 26, mx1 - 26, my1 - 26
screen = mask_of(lambda d: d.rounded_rectangle([sx0, sy0, sx1, sy1], radius=24, fill=255))
img.paste(grad([sx0, sy0, sx1, sy1], (255, 246, 236, 255), (255, 222, 200, 255), vertical=1.0), (0, 0), screen)

fx = Image.new("RGBA", (S * BIG, S * BIG), (0, 0, 0, 0))
fd = ImageDraw.Draw(fx)
floor = 520
fd.rectangle([sx0 * BIG, floor * BIG, sx1 * BIG, sy1 * BIG], fill=(255, 196, 168, 255))
fd.line([(sx0 * BIG, floor * BIG), (sx1 * BIG, floor * BIG)], fill=(214, 120, 90, 255), width=8 * BIG)


def ball_at(t):
    # one hop: x moves left to right, y is a parabola from the floor up and back down
    x = 300 + 430 * t
    y = floor - 44 - 230 * 4 * t * (1 - t)
    return x, y


# dotted arc
for i in range(0, 40, 2):
    a, b = ball_at(i / 40), ball_at((i + 1) / 40)
    fd.line([(a[0] * BIG, a[1] * BIG), (b[0] * BIG, b[1] * BIG)], fill=(150, 110, 230, 150), width=6 * BIG)
# onion skins: earlier frames blue, later frames green
for t, col in ((0.12, (60, 120, 255, 90)), (0.27, (60, 120, 255, 150)), (0.73, (40, 180, 100, 150)), (0.88, (40, 180, 100, 90))):
    x, y = ball_at(t)
    r = 42
    fd.ellipse([(x - r) * BIG, (y - r) * BIG, (x + r) * BIG, (y + r) * BIG], fill=col)
fx = fx.resize((S, S), Image.LANCZOS)
img.paste(fx, (0, 0), Image.composite(fx.split()[3], Image.new("L", (S, S), 0), screen))

# the ball itself at the top of the hop, with a highlight and its shadow on the floor
bx, by = ball_at(0.5)
sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(sh).ellipse([bx - 48, floor - 10, bx + 48, floor + 10], fill=(120, 40, 20, 90))
sh = sh.filter(ImageFilter.GaussianBlur(5))
img.paste(sh, (0, 0), Image.composite(sh.split()[3], Image.new("L", (S, S), 0), screen))
ball = Image.new("RGBA", (S * BIG, S * BIG), (0, 0, 0, 0))
bd = ImageDraw.Draw(ball)
r = 50
bd.ellipse([(bx - r) * BIG, (by - r) * BIG, (bx + r) * BIG, (by + r) * BIG], fill=(232, 72, 52, 255))
bd.ellipse([(bx - 30) * BIG, (by - 32) * BIG, (bx - 6) * BIG, (by - 16) * BIG], fill=(255, 255, 255, 220))
img.alpha_composite(ball.resize((S, S), Image.LANCZOS))

# Frame strip under the stage: cells, keyframe dots (filled and hollow), a tween span and the playhead
tl = Image.new("RGBA", (S * BIG, S * BIG), (0, 0, 0, 0))
td = ImageDraw.Draw(tl)
td.rounded_rectangle([196 * BIG, 662 * BIG, 828 * BIG, 760 * BIG], radius=22 * BIG, fill=(255, 255, 255, 255))
td.rounded_rectangle([300 * BIG, 682 * BIG, 610 * BIG, 740 * BIG], radius=10 * BIG, fill=(212, 204, 255, 255))
for x in range(244, 800, 52):
    td.line([(x * BIG, 676 * BIG), (x * BIG, 746 * BIG)], fill=(240, 220, 214, 255), width=3 * BIG)
for x, filled in ((270, True), (326, True), (636, False), (742, True)):
    d = 15
    box = [(x - d) * BIG, (711 - d) * BIG, (x + d) * BIG, (711 + d) * BIG]
    if filled:
        td.ellipse(box, fill=(48, 26, 22, 255))
    else:
        td.ellipse(box, outline=(48, 26, 22, 255), width=6 * BIG)
td.line([(346 * BIG, 711 * BIG), (586 * BIG, 711 * BIG)], fill=(70, 50, 120, 255), width=5 * BIG)
td.polygon([(600 * BIG, 711 * BIG), (582 * BIG, 700 * BIG), (582 * BIG, 722 * BIG)], fill=(70, 50, 120, 255))
px = 480
td.rectangle([(px - 7) * BIG, 640 * BIG, (px + 7) * BIG, 800 * BIG], fill=(232, 54, 90, 255))
td.rounded_rectangle([(px - 34) * BIG, 610 * BIG, (px + 34) * BIG, 656 * BIG], radius=12 * BIG, fill=(232, 54, 90, 255))
tl = tl.resize((S, S), Image.LANCZOS)
shadow(tl.split()[3], (70, 10, 30, 140), 14, (0, 10))
img.alpha_composite(tl)

out_dir = os.path.join(root, "src", "FrameHawk.Desktop", "Assets")
os.makedirs(out_dir, exist_ok=True)
os.makedirs(os.path.join(root, "assets"), exist_ok=True)
small = img.resize((256, 256), Image.LANCZOS)
small.save(os.path.join(out_dir, "framehawk.png"))
small.save(os.path.join(root, "assets", "framehawk-256.png"))
img.save(os.path.join(out_dir, "framehawk.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print("icon written")

"""Generate Cursor Glow's multi-resolution Windows icon. Requires Pillow."""
from math import exp
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent
S = 8
N = 64 * S


def bezier(start, a, b, end, steps=18):
    points = []
    for i in range(1, steps + 1):
        t = i / steps
        u = 1 - t
        points.append(tuple(u**3 * start[j] + 3*u*u*t*a[j] +
                            3*u*t*t*b[j] + t**3*end[j] for j in range(2)))
    return points


def main():
    image = Image.new("RGBA", (N, N))
    pixels = image.load()
    for y in range(N):
        for x in range(N):
            nx, ny = x / S, y / S
            light = .64 * exp(-((nx-31)**2 + (ny-31)**2) / (2*12**2))
            base = (255, 255, 255)
            blue = (77, 145, 255)
            pixels[x, y] = tuple(round(base[i]*(1-light) + blue[i]*light)
                                  for i in range(3)) + (255,)
    mask = Image.new("L", (N, N))
    ImageDraw.Draw(mask).rounded_rectangle((S, S, 63*S-1, 63*S-1),
                                            radius=15*S, fill=255)
    image.putalpha(mask)
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((S, S, 63*S-1, 63*S-1), radius=15*S,
                           outline=(194, 207, 229, 255), width=S)

    points = [(6.1, 4.8)]
    points += bezier(points[-1], (4.7, 4.3), (4.1, 5.3), (4.8, 7.1))
    points += [(10.5, 25.8)]
    points += bezier(points[-1], (11.2, 28.7), (12.9, 28.7), (14, 25.8))
    points += [(16.4, 19.4)]
    points += bezier(points[-1], (17, 18), (17.7, 17.6), (19, 17.1))
    points += [(26.3, 14.1)]
    points += bezier(points[-1], (29, 13), (29.2, 11.7), (26.4, 10.7))
    # Center the pointer optically on the tile.
    points = [((x-16)*1.35+32, (y-16)*1.35+32) for x, y in points]
    points = [(round(x*S), round(y*S)) for x, y in points]
    shadow = Image.new("RGBA", (N, N))
    ImageDraw.Draw(shadow).polygon([(x, y+2*S) for x, y in points],
                                    fill=(5, 12, 32, 180))
    image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(1.6*S)))
    draw = ImageDraw.Draw(image)
    draw.polygon(points, fill=(12, 20, 37, 255))
    draw.line(points + [points[0]], fill=(244, 250, 255, 255),
              width=round(2.1*S), joint="curve")
    image.putalpha(mask)
    image.resize((256, 256), Image.Resampling.LANCZOS).save(
        ROOT / "CursorGlow-icon.png")
    for filename in ("CursorGlow.ico",):
        image.resize((256, 256), Image.Resampling.LANCZOS).save(
            ROOT / filename, format="ICO",
            sizes=[(n, n) for n in (16, 24, 32, 48, 64, 96, 128, 256)])


if __name__ == "__main__":
    main()

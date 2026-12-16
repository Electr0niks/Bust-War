"""Steam's pictures (docs/STEAM.md, section 3): puts the name on the plates rendered by Unity
(Bust Wars > Make Steam Pictures) and cuts every size. Needs Pillow. Run from anywhere:
    python tools/steam_art.py
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
PLATES = ROOT / "docs/steam/plates"
OUT = ROOT / "docs/steam"
FONT = ROOT / "unity/Assets/_Project/Art/Fonts/LilitaOne-Regular.ttf"

INK = (24, 26, 48)
BLUE = ((122, 190, 255), (28, 92, 224))    # top and bottom of the letters
ORANGE = ((255, 196, 84), (240, 92, 14))


def word(text, colors, size, tilt):
    """One word: shaded letters, each a little tilted, with a white then a dark outline."""
    font = ImageFont.truetype(str(FONT), size)
    pad = size // 2
    width = int(sum(font.getlength(c) for c in text)) + 2 * pad + size // 8 * len(text)
    letters = Image.new("L", (width, size + 2 * pad), 0)
    x = pad
    for i, c in enumerate(text):
        one = Image.new("L", letters.size, 0)
        ImageDraw.Draw(one).text((x, pad), c, font=font, fill=255)
        lean = tilt if i % 2 == 0 else -tilt
        middle = (x + font.getlength(c) / 2, letters.height / 2)
        one = one.rotate(lean, Image.BICUBIC, center=middle, translate=(0, -size * 0.02 if i % 2 else size * 0.02))
        letters = ImageChops.lighter(letters, one)
        x += font.getlength(c) + size * 0.055
    top, bottom = colors
    box = letters.getbbox()
    shade = Image.new("RGB", (1, letters.height))
    for y in range(letters.height):
        t = min(1, max(0, (y - box[1]) / (box[3] - box[1])))
        shade.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return letters, shade.resize(letters.size)


def grow(mask, radius):
    """Round outline around the letters."""
    soft = mask.filter(ImageFilter.GaussianBlur(radius * 0.6))
    return soft.point(lambda v: min(255, max(0, int((v - 20) * 24))))


def logo(lines, size=420):
    """Transparent picture of the name. lines: list of lists of (word, colors)."""
    parts = []
    for line in lines:
        drawn = [word(text, colors, size, 3.2) for text, colors in line]
        gap = -int(size * 0.9)
        mask = Image.new("L", (sum(m.width for m, _ in drawn) + gap * (len(drawn) - 1), drawn[0][0].height), 0)
        paint = Image.new("RGB", mask.size)
        x = 0
        for m, p in drawn:
            mask.paste(ImageChops.lighter(m, mask.crop((x, 0, x + m.width, m.height))), (x, 0))
            paint.paste(p, (x, 0), m.point(lambda v: 255 if v else 0))
            x += m.width + gap
        parts.append((mask, paint))
    step = int(size * 0.84)
    width = max(m.width for m, _ in parts)
    letters = Image.new("L", (width, parts[0][0].height + step * (len(parts) - 1)), 0)
    paint = Image.new("RGB", letters.size)
    for i, (m, p) in enumerate(parts):
        at = ((width - m.width) // 2, i * step)
        paint.paste(p, at, m.point(lambda v: 255 if v else 0))
        box = (at[0], at[1], at[0] + m.width, at[1] + m.height)
        letters.paste(ImageChops.lighter(letters.crop(box), m), at)
    white, ink = grow(letters, size * 0.055), grow(letters, size * 0.12)
    drop = ImageChops.offset(ink, 0, int(size * 0.045))
    out = Image.new("RGBA", letters.size, INK + (0,))
    out.putalpha(ImageChops.lighter(ink, drop))
    out.paste(Image.new("RGBA", out.size, (255, 255, 255, 255)), (0, 0), white)
    # A thin dark line between the letters and their white outline keeps them crisp when small.
    out.paste(Image.new("RGBA", out.size, INK + (255,)), (0, 0), grow(letters, size * 0.014))
    out.paste(paint.convert("RGBA"), (0, 0), letters)
    return out.crop(out.getbbox())


def plate(name, size):
    picture = Image.open(PLATES / f"{name}.png").convert("RGB")
    picture = ImageEnhance.Color(picture).enhance(1.22)
    picture = ImageEnhance.Contrast(picture).enhance(1.06)
    scale = max(size[0] / picture.width, size[1] / picture.height)
    picture = picture.resize((round(picture.width * scale), round(picture.height * scale)), Image.LANCZOS)
    x, y = (picture.width - size[0]) // 2, (picture.height - size[1]) // 2
    return picture.crop((x, y, x + size[0], y + size[1]))


def banner(name, source, size, mark, width, center_y, dark=0.55):
    """Plate, a dark foot so that the name stands out, the name."""
    picture = plate(source, size)
    foot = Image.new("L", (1, size[1]))
    for y in range(size[1]):
        t = max(0, (y / size[1] - 0.5) / 0.5)
        foot.putpixel((0, y), int(255 * dark * t ** 1.3))
    picture.paste(INK, (0, 0), foot.resize(size))
    w = round(size[0] * width)
    small = mark.resize((w, round(mark.height * w / mark.width)), Image.LANCZOS)
    picture.paste(small, ((size[0] - w) // 2, round(size[1] * center_y - small.height / 2)), small)
    picture.save(OUT / f"{name}.png")
    print(name, picture.size)


def main():
    line = logo([[("BUST", BLUE), ("WARS", ORANGE)]])
    stack = logo([[("BUST", BLUE)], [("WARS", ORANGE)]])
    banner("header_920x430", "wide", (920, 430), line, 0.66, 0.79)
    banner("library_header_920x430", "wide", (920, 430), line, 0.66, 0.79)
    banner("small_capsule_462x174", "small", (462, 174), line, 0.86, 0.78, 0.4)
    banner("main_capsule_1232x706", "main", (1232, 706), line, 0.7, 0.8)
    banner("vertical_capsule_748x896", "tall", (748, 896), stack, 0.78, 0.78)
    banner("library_capsule_600x900", "library", (600, 900), stack, 0.84, 0.79)
    plate("hero", (3840, 1240)).save(OUT / "library_hero_3840x1240.png")
    mark = line.resize((1280, round(line.height * 1280 / line.width)), Image.LANCZOS)
    mark.save(OUT / "library_logo_1280.png")
    print("logo", mark.size)


if __name__ == "__main__":
    main()

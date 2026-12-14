#!/usr/bin/env python3
"""Generate the in-game HUD mockup (docs/hud_mockup.svg), 1920x1080.

Layout reference for docs/UI.md. Pure illustration: values shown are examples.

Usage: python3 tools/hud_svg.py
"""

from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "docs" / "hud_mockup.svg"
W, H = 1920, 1080
BLUE, ORANGE = "#3b82f6", "#f97316"
FONT = 'font-family="sans-serif"'


def text(x, y, s, size=24, color="#fff", anchor="middle", weight="bold"):
    return (f'<text x="{x}" y="{y}" {FONT} font-size="{size}" fill="{color}" text-anchor="{anchor}" '
            f'font-weight="{weight}" stroke="#000" stroke-width="{size / 12:.1f}" paint-order="stroke">{s}</text>')


def gauge(x, color, angle, label):
    """Bust tilt gauge with a small Bustus face; angle in degrees (fall at 35)."""
    w, h = 300, 26
    fill = w * min(angle / 35, 1)
    face_x = x - 36 if color == BLUE else x + w + 36
    return "\n".join([
        f'<rect x="{x}" y="40" width="{w}" height="{h}" rx="13" fill="#000" fill-opacity="0.45"/>',
        f'<rect x="{x}" y="40" width="{fill:.0f}" height="{h}" rx="13" fill="{color}"/>',
        f'<line x1="{x + w * 30 / 35:.0f}" y1="36" x2="{x + w * 30 / 35:.0f}" y2="70" stroke="#ef4444" stroke-width="3"/>',
        f'<circle cx="{face_x}" cy="53" r="28" fill="#f5f5f4" stroke="{color}" stroke-width="5"/>',
        f'<circle cx="{face_x - 9}" cy="47" r="4" fill="{color}"/><circle cx="{face_x + 9}" cy="47" r="4" fill="{color}"/>',
        f'<path d="M{face_x - 10},{66} Q{face_x},{58} {face_x + 10},{66}" fill="none" stroke="#111" stroke-width="3"/>',
        text(x + w / 2, 98, label, 20),
    ])


def hotbar():
    items = [("Maillet", ""), ("Planches", "8"), ("Caisses", "3"), ("Or", "42"), ("", "")]
    size, gap = 96, 12
    total = 5 * size + 4 * gap
    x0, y0 = (W - total) / 2, H - size - 40
    parts = []
    for i, (name, qty) in enumerate(items):
        active = i == 0
        s = size + (12 if active else 0)
        x = x0 + i * (size + gap) - (6 if active else 0)
        y = y0 - (12 if active else 0)
        stroke = "#facc15" if active else "#fff"
        parts.append(f'<rect x="{x:.0f}" y="{y:.0f}" width="{s}" height="{s}" rx="12" fill="#000" '
                     f'fill-opacity="0.5" stroke="{stroke}" stroke-width="{4 if active else 2}"/>')
        parts.append(text(x + 14, y + 26, str(i + 1), 18, anchor="start"))
        if name:
            parts.append(text(x + s / 2, y + s / 2 + 8, name, 18, weight="normal"))
        if qty:
            parts.append(text(x + s - 10, y + s - 10, qty, 22, anchor="end"))
    return "\n".join(parts)


def build_svg():
    parts = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">',
        # Stand-in for the 3D view: sky, island, enemy bust in the distance.
        '<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">'
        '<stop offset="0" stop-color="#7cc4ff"/><stop offset="1" stop-color="#dbeafe"/></linearGradient></defs>',
        f'<rect width="{W}" height="{H}" fill="url(#sky)"/>',
        '<polygon points="0,760 1920,700 1920,1080 0,1080" fill="#a3b18a"/>',
        '<polygon points="760,700 1160,690 1200,760 720,770" fill="#9ca3af"/>',
        '<rect x="1300" y="520" width="60" height="70" fill="#d6d3d1"/>',
        '<circle cx="1330" cy="495" r="32" fill="#f5f5f4" stroke="#f97316" stroke-width="5"/>',
        # Held mallet, bottom right of the view.
        '<rect x="1500" y="760" width="40" height="320" rx="10" fill="#92400e" transform="rotate(-25 1520 900)"/>',
        '<rect x="1440" y="700" width="200" height="110" rx="18" fill="#57534e" transform="rotate(-25 1540 755)"/>',
        # Top: gauges, timer, alert.
        gauge(W / 2 - 370, BLUE, 12, "Ton buste 12°"),
        gauge(W / 2 + 70, ORANGE, 27, "Buste adverse 27°"),
        text(W / 2, 62, "14:32", 30),
        text(W / 2, 150, "Un adversaire touche ton socle !", 30, "#fca5a5"),
        # Event feed, top right.
        text(W - 40, 50, "Léa a envoyé Tom dans le vide", 20, anchor="end", weight="normal"),
        text(W - 40, 80, "Objet rare au centre : aimant", 20, "#e9d5ff", anchor="end", weight="normal"),
        # Crosshair with charge ring.
        f'<circle cx="{W / 2}" cy="{H / 2}" r="4" fill="#fff" stroke="#000" stroke-width="1.5"/>',
        f'<circle cx="{W / 2}" cy="{H / 2}" r="26" fill="none" stroke="#fff" stroke-opacity="0.35" stroke-width="4"/>',
        f'<path d="M{W / 2},{H / 2 - 26} A26,26 0 1,1 {W / 2 - 22.5},{H / 2 + 13}" fill="none" stroke="#fff" stroke-width="4"/>',
        # Health, bottom left.
        '<rect x="40" y="980" width="360" height="34" rx="17" fill="#000" fill-opacity="0.5"/>',
        '<rect x="40" y="980" width="252" height="34" rx="17" fill="#22c55e"/>',
        text(60, 1006, "70 PV", 22, anchor="start"),
        # Gold, bottom right.
        '<circle cx="1790" cy="996" r="20" fill="#facc15" stroke="#a16207" stroke-width="4"/>',
        text(1824, 1006, "42", 30, anchor="start"),
        hotbar(),
        "</svg>",
    ]
    return "\n".join(parts)


if __name__ == "__main__":
    OUT.write_text(build_svg(), encoding="utf-8")
    print(f"Wrote {OUT}")

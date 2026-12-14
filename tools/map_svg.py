#!/usr/bin/env python3
"""Generate the top-down greybox map diagram (docs/map_topdown.svg).

Coordinates are in meters, matching docs/MAP.md: X goes from blue (west, negative)
to orange (east, positive), Z points north. Unity uses the same axes (X right, Z forward).

Usage: python3 tools/map_svg.py
"""

from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "docs" / "map_topdown.svg"

SCALE = 6            # pixels per meter
HALF_W, HALF_H = 70, 40  # visible area in meters (x, z)
W, H = 2 * HALF_W * SCALE, 2 * HALF_H * SCALE

BLUE, ORANGE = "#3b82f6", "#f97316"
GREY, DARK = "#b8bec7", "#4b5563"


def px(x, z):
    """World meters to SVG pixels (Z up becomes SVG y down)."""
    return (HALF_W + x) * SCALE, (HALF_H - z) * SCALE


def rect(x0, z0, x1, z1, fill, stroke="none", opacity=1.0):
    ax, ay = px(min(x0, x1), max(z0, z1))
    w, h = abs(x1 - x0) * SCALE, abs(z1 - z0) * SCALE
    return (f'<rect x="{ax:.1f}" y="{ay:.1f}" width="{w:.1f}" height="{h:.1f}" '
            f'fill="{fill}" stroke="{stroke}" fill-opacity="{opacity}"/>')


def circle(x, z, r, fill, stroke="none", dash=False):
    cx, cy = px(x, z)
    extra = ' stroke-dasharray="4 3"' if dash else ""
    return (f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r * SCALE:.1f}" fill="{fill}" '
            f'stroke="{stroke}" stroke-width="1.5"{extra}/>')


def text(x, z, label, size=12, anchor="middle", color="#111827", weight="normal"):
    tx, ty = px(x, z)
    return (f'<text x="{tx:.1f}" y="{ty:.1f}" font-family="sans-serif" font-size="{size}" '
            f'text-anchor="{anchor}" fill="{color}" font-weight="{weight}">{label}</text>')


def marker(x, z, kind, color):
    """Small symbols: spawn (triangle), shop (square), generator (diamond)."""
    cx, cy = px(x, z)
    s = 7
    if kind == "spawn":
        pts = f"{cx},{cy - s} {cx - s},{cy + s} {cx + s},{cy + s}"
        return f'<polygon points="{pts}" fill="{color}" stroke="#111" stroke-width="1"/>'
    if kind == "shop":
        return f'<rect x="{cx - s}" y="{cy - s}" width="{2 * s}" height="{2 * s}" fill="{color}" stroke="#111" stroke-width="1"/>'
    pts = f"{cx},{cy - s} {cx + s},{cy} {cx},{cy + s} {cx - s},{cy}"
    return f'<polygon points="{pts}" fill="#facc15" stroke="#111" stroke-width="1"/>'


def base(sign, color):
    """One base island; sign = -1 for blue (west), +1 for orange (east)."""
    out = [rect(sign * 38, -15, sign * 62, 15, color, opacity=0.35)]
    out.append(circle(sign * 58, 0, 1.5, DARK))                   # bust pedestal
    out.append(text(sign * 58, 3, "Buste", 11, weight="bold"))
    for x, z, kind in [(sign * 50, -9, "spawn"), (sign * 50, 9, "shop")]:
        out.append(circle(x, z, 3, "none", "#dc2626", dash=True))  # no-build radius
        out.append(marker(x, z, kind, color))
    out.append(marker(sign * 44, 0, "gen", color))
    return out


def build_svg():
    parts = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">',
             f'<rect width="{W}" height="{H}" fill="#dbeafe"/>']

    # North passage: 5 m wide, protected by railings.
    path = " ".join(f"{px(x, z)[0]:.1f},{px(x, z)[1]:.1f}" for x, z in
                    [(-44, 15), (-44, 28), (44, 28), (44, 15)])
    parts.append(f'<polyline points="{path}" fill="none" stroke="{GREY}" stroke-width="{5 * SCALE}"/>')
    parts.append(f'<polyline points="{path}" fill="none" stroke="{DARK}" stroke-width="1" stroke-dasharray="6 4"/>')

    # Central bridges: 3 m wide.
    for sign in (-1, 1):
        parts.append(rect(sign * 12, -1.5, sign * 38, 1.5, GREY))

    # South platforms: 2.5 m squares, 4.5 m apart (2 m gaps).
    x = -36.0
    while x <= 36.01:
        parts.append(rect(x - 1.25, -21.25, x + 1.25, -18.75, GREY, DARK))
        x += 4.5
    for sign in (-1, 1):
        parts.append(rect(sign * 39.5, -18.75, sign * 41, -15, GREY))  # step down from base

    # Connectors: north passage to center, south platforms to center.
    parts.append(rect(-1.5, 11.5, 1.5, 25.5, GREY))
    parts.append(rect(-1.25, -16.75, 1.25, -14.25, GREY, DARK))

    # Launch pads at each base front, flying to the center island.
    for sign in (-1, 1):
        x0, y0 = px(sign * 40, 12)
        x1, y1 = px(sign * 6, 6)
        cx, cy = px(sign * 23, 22)
        parts.append(f'<path d="M{x0},{y0} Q{cx},{cy} {x1},{y1}" fill="none" stroke="#16a34a" '
                     f'stroke-width="2" stroke-dasharray="5 4"/>')
        parts.append(circle(sign * 40, 12, 1.2, "#22c55e", "#111"))

    # Islands.
    parts += base(-1, BLUE) + base(1, ORANGE)
    parts.append(circle(0, 0, 12, "#9ca3af", DARK))
    parts.append(marker(0, -4, "gen", DARK))
    parts.append(circle(0, 4, 1.2, "#a855f7", "#111"))

    # Labels.
    parts += [
        text(-50, -17.5, "Base bleue", 13, color=BLUE, weight="bold"),
        text(50, -17.5, "Base orange", 13, color=ORANGE, weight="bold"),
        text(0, 9, "Île centrale (+2 m)", 11, weight="bold"),
        text(0, 30.5, "Passage nord : 5 m de large, garde-corps", 11),
        text(0, -24, "Plateformes sud : 2,5 m, écarts de 2 m", 11),
        text(-25, 2.5, "Pont 3 m", 10), text(25, 2.5, "Pont 3 m", 10),
        text(3, 19, "Passerelle", 10, anchor="start"),
        text(-68, -33, "▲ réapparition  ■ boutique  ◆ générateur  ● violet : objets rares  ● vert : tremplin  cercles rouges : construction interdite (3 m)", 11, anchor="start"),
        text(-68, -37, "Échelle : 10 m = 60 px. Vide tout autour (sol de mort à y = -30).", 11, anchor="start"),
    ]
    # 10 m scale bar.
    x0, y0 = px(50, -35)
    parts.append(f'<line x1="{x0}" y1="{y0}" x2="{x0 + 10 * SCALE}" y2="{y0}" stroke="#111" stroke-width="3"/>')
    parts.append(text(55, -33.5, "10 m", 10))
    parts.append("</svg>")
    return "\n".join(parts)


if __name__ == "__main__":
    OUT.write_text(build_svg(), encoding="utf-8")
    print(f"Wrote {OUT}")

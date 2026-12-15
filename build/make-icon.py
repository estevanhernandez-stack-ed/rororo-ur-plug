"""Draw Ur Plug's icon.png in the RoRoRo plugin family shape (generator copied from Ur Score).

The family is Ur Task's icon: a navy rounded tile with transparent corners, an isometric slab
with magenta sides, a top face edged in a cyan-to-magenta gradient, and one white glyph on the
top face. Ur MCP shares the shape but its PNG was flattened to RGB, so its corners are white;
Ur Task's RGBA file is the reference and its colours and radius were sampled, not guessed.

Ur Plug's glyph is a plug: a body, two prongs pointing right, and a cord leaving left. Its slab
carries both brand colours, cyan on the left side and magenta on the right, because Ur Plug is the
door to every other plugin rather than one of them. Every colour comes from PALETTE, so a later
version can draw the same icon in any RoRoRo theme.

Drawn at 4x and downsampled, which is the whole antialiasing strategy.

    python build/make-icon.py              # writes icon.png at the repo root
    python build/make-icon.py --preview P  # also writes a 256px + 48px comparison sheet to P
"""
from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

SIZE = 256
SS = 4                      # supersample factor
S = SIZE * SS

# Sampled from rororo-ur-task/icon.png, plus the brand tokens in 626labs-design.
NAVY = (15, 31, 49, 255)          # --brand-navy-deep #0f1f31, the tile
FACE = (19, 40, 64, 255)          # top face fill
SIDE_LEFT = (18, 160, 196, 255)   # shaded cyan
SIDE_RIGHT = (242, 47, 137, 255)  # --brand-magenta #f22f89
CYAN = (23, 212, 250)             # --brand-cyan #17d4fa
MAGENTA = (242, 47, 137)
WHITE = (238, 246, 251, 255)
RADIUS = 52                       # Ur Task's tile corner

# Slab geometry, in 256px units.
CX = 128
TOP, RIGHT, BOTTOM, LEFT = (CX, 76), (210, 110), (CX, 144), (46, 110)
DEPTH = 52
EDGE = 4


def u(v: float) -> int:
    return round(v * SS)


def pt(p: tuple[float, float], dy: float = 0) -> tuple[int, int]:
    return (u(p[0]), u(p[1] + dy))


def lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


def draw_icon(threshold: bool = True) -> Image.Image:
    img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    d.rounded_rectangle((0, 0, S - 1, S - 1), radius=u(RADIUS), fill=NAVY)

    # Sides first, so the top face and its edge sit over their seams.
    d.polygon([pt(LEFT), pt(BOTTOM), pt(BOTTOM, DEPTH), pt(LEFT, DEPTH)], fill=SIDE_LEFT)
    d.polygon([pt(BOTTOM), pt(RIGHT), pt(RIGHT, DEPTH), pt(BOTTOM, DEPTH)], fill=SIDE_RIGHT)
    d.polygon([pt(TOP), pt(RIGHT), pt(BOTTOM), pt(LEFT)], fill=FACE)

    # Gradient edge: colour by x across the face, cyan on the left to magenta on the right,
    # laid down as short overlapping segments with round caps.
    ring = [TOP, RIGHT, BOTTOM, LEFT, TOP]
    steps = 60
    for a, b in zip(ring, ring[1:]):
        for i in range(steps):
            t0, t1 = i / steps, (i + 1) / steps
            p0 = (a[0] + (b[0] - a[0]) * t0, a[1] + (b[1] - a[1]) * t0)
            p1 = (a[0] + (b[0] - a[0]) * t1, a[1] + (b[1] - a[1]) * t1)
            mid_x = (p0[0] + p1[0]) / 2
            colour = lerp(CYAN, MAGENTA, (mid_x - LEFT[0]) / (RIGHT[0] - LEFT[0]))
            d.line([pt(p0), pt(p1)], fill=colour, width=u(EDGE))
            r = u(EDGE) / 2
            d.ellipse((u(p1[0]) - r, u(p1[1]) - r, u(p1[0]) + r, u(p1[1]) + r), fill=colour)

    # Glyph: a plug lying on its side, centred on the face. Prongs right, cord left.
    # The face is a flat diamond, so a wide glyph clears the gradient edge better than a tall one.
    body = (106, 95, 144, 125)
    d.rounded_rectangle(tuple(u(v) for v in body), radius=u(6), fill=WHITE)
    for y in (101, 113):
        d.rounded_rectangle((u(144), u(y), u(166), u(y + 6.5)), radius=u(2.5), fill=WHITE)
    # Cord: from the body's left face, a short run left, then a dip, in cyan so it reads as the lead.
    cord = [(106, 110), (92, 110), (84, 118), (72, 118)]
    d.line([pt(p) for p in cord], fill=CYAN + (255,), width=u(6.5), joint='curve')
    r = u(3.25)
    for p in (cord[0], cord[-1]):
        d.ellipse((u(p[0]) - r, u(p[1]) - r, u(p[0]) + r, u(p[1]) + r), fill=CYAN + (255,))

    return img.resize((SIZE, SIZE), Image.LANCZOS)


def preview(path: Path) -> None:
    """Both variants at full size and at 48px, which is roughly how the Plugins list shows it."""
    pad = 24
    sheet = Image.new('RGBA', (pad * 3 + SIZE * 2, pad * 3 + SIZE + 48), (9, 16, 35, 255))
    for col, variant in enumerate((True, False)):
        icon = draw_icon(threshold=variant)
        x = pad + col * (SIZE + pad)
        sheet.alpha_composite(icon, (x, pad))
        sheet.alpha_composite(icon.resize((48, 48), Image.LANCZOS), (x, pad * 2 + SIZE))
    sheet.save(path)


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument('--preview', type=Path)
    ap.add_argument('--no-threshold', action='store_true')
    a = ap.parse_args()

    out = Path(__file__).resolve().parent.parent / 'icon.png'
    icon = draw_icon(threshold=not a.no_threshold)
    icon.save(out)
    print(f'wrote {out}')

    # The same art as the EXE and window icon. Windows picks the nearest size for the title bar,
    # taskbar and Alt+Tab, so every size it asks for is in the file rather than scaled at runtime.
    ico = out.with_suffix('.ico')
    icon.save(ico, sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (256, 256)])
    print(f'wrote {ico}')
    if a.preview:
        preview(a.preview)
        print(f'wrote {a.preview}')


if __name__ == '__main__':
    main()

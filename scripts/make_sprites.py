#!/usr/bin/env python3
"""Redraw the two Ghost Block Wand sprites as hand-placed pixel art at native scale."""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent

OUTLINE = (24, 18, 44, 255)
PURPLE_DARK = (88, 60, 156, 255)
PURPLE = (126, 88, 200, 255)
PURPLE_LIGHT = (176, 142, 240, 255)
GOLD = (255, 214, 108, 255)
GOLD_DARK = (198, 148, 64, 255)
BLUE_DARK = (48, 118, 190, 255)
BLUE = (72, 160, 224, 255)
CYAN = (144, 224, 255, 255)
ICE = (200, 244, 255, 255)
WHITE = (245, 252, 255, 255)


def blank(width, height):
    return [[(0, 0, 0, 0) for _ in range(width)] for _ in range(height)]


def put(grid, x, y, color):
    if 0 <= x < len(grid[0]) and 0 <= y < len(grid):
        grid[y][x] = color


def make_wand():
    grid = blank(32, 32)
    line = 31

    # Handle shaft, a diagonal band with a dark outline and two purple shades.
    for x in range(3, 14):
        y = line - x
        for d, color in ((-2, OUTLINE), (-1, PURPLE_LIGHT), (0, PURPLE), (1, PURPLE_DARK), (2, OUTLINE)):
            put(grid, x, y + d, color)
    for x in range(2, 4):
        y = line - x
        for d in range(-2, 3):
            put(grid, x, y + d, OUTLINE)
        for d in range(-1, 2):
            put(grid, x, y + d, GOLD_DARK if d == 1 else GOLD)

    # Gold ferrule where the handle meets the orb.
    for x in range(13, 17):
        y = line - x
        for d, color in ((-2, OUTLINE), (-1, GOLD), (0, GOLD), (1, GOLD_DARK), (2, OUTLINE)):
            put(grid, x, y + d, color)

    # Round orb with a dark rim, blue body and a hard pixel glint.
    cx, cy = 22, 8
    for y in range(1, 16):
        for x in range(15, 30):
            dx = x - cx
            dy = y - cy
            dist = (dx * dx + dy * dy) ** 0.5
            if dist > 6.4:
                continue
            if dist > 5.4:
                color = OUTLINE
            elif dist > 4.2:
                color = BLUE_DARK
            elif dist > 2.8:
                color = BLUE
            else:
                color = CYAN
            put(grid, x, y, color)
    for x, y, color in [
        (20, 6, ICE),
        (21, 6, WHITE),
        (20, 7, WHITE),
        (21, 7, WHITE),
        (19, 5, ICE),
        (22, 5, ICE),
        (19, 8, ICE),
        (23, 9, BLUE),
        (18, 10, BLUE_DARK),
    ]:
        put(grid, x, y, color)

    # Small crisp sparkles around the wand.
    for cx, cy, color in ((7, 5, ICE), (28, 20, CYAN), (18, 25, ICE)):
        put(grid, cx, cy, WHITE)
        put(grid, cx - 1, cy, color)
        put(grid, cx + 1, cy, color)
        put(grid, cx, cy - 1, color)
        put(grid, cx, cy + 1, color)
    return grid


GHOST_TILE_ROWS = [
    "oooooooooooooooo",
    "ollllllllllllllo",
    "olcccccccccccclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olcbbbbbbbbbbclo",
    "olbbbbbbbbbbddlo",
    "olldddddddddddlo",
    "oooooooooooooooo",
]

GHOST_PALETTE = {
    "o": (62, 104, 150, 255),
    "l": (200, 242, 255, 255),
    "c": (166, 224, 248, 255),
    "b": (128, 196, 232, 255),
    "d": (98, 164, 208, 255),
}


def save_grid(grid, path):
    height = len(grid)
    width = len(grid[0])
    image = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    pixels = image.load()
    for y in range(height):
        for x in range(width):
            pixels[x, y] = grid[y][x]
    image.save(path)


def save_rows(rows, palette, path):
    height = len(rows)
    width = len(rows[0])
    image = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    pixels = image.load()
    for y, row in enumerate(rows):
        if len(row) != width:
            raise ValueError(f"{path.name}: row {y} is {len(row)} wide, expected {width}")
        for x, key in enumerate(row):
            pixels[x, y] = palette[key]
    image.save(path)


def main():
    save_grid(make_wand(), ROOT / "BuildersKit" / "Content" / "Items" / "GhostBlockWand.png")
    save_rows(GHOST_TILE_ROWS, GHOST_PALETTE, ROOT / "BuildersKit" / "Content" / "Tiles" / "GhostBlock.png")


if __name__ == "__main__":
    main()

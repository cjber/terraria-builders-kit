#!/usr/bin/env python3
"""Draw the Creature Logic Sensor sprites at native scale: a two-frame tile (idle, triggered) and the item."""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent

CLEAR = (0, 0, 0, 0)
OUTLINE = (22, 16, 30, 255)
SHADOW = (58, 52, 78, 255)
BODY = (96, 88, 124, 255)
LIGHT = (146, 138, 176, 255)
SOCKET = (30, 22, 28, 255)
LENS_DARK = (122, 52, 36, 255)
LENS = (178, 84, 52, 255)
LENS_HOT = (232, 130, 78, 255)
GLOW = (255, 214, 120, 255)
GLINT = (255, 246, 214, 255)
PUPIL = (14, 8, 12, 255)
RIVET = (206, 150, 64, 255)


def housing():
    grid = [[CLEAR] * 16 for _ in range(16)]
    for y in range(16):
        for x in range(16):
            corner = (x in (0, 15) and y in (0, 15)) or (x in (0, 15) and y in (1, 14) and False)
            if corner:
                continue
            edge = x in (0, 15) or y in (0, 15)
            grid[y][x] = OUTLINE if edge else BODY
    # Rounded corners: clear the corner and its inner neighbours' outline stays.
    for x, y in ((1, 1), (14, 1), (1, 14), (14, 14)):
        grid[y][x] = OUTLINE
    # Bevel: light along the top and left, shadow along the bottom and right.
    for x in range(2, 14):
        grid[1][x] = LIGHT
        grid[14][x] = SHADOW
    for y in range(2, 14):
        grid[y][1] = LIGHT
        grid[y][14] = SHADOW
    # Four brass rivets in the corners.
    for x, y in ((3, 3), (12, 3), (3, 12), (12, 12)):
        grid[y][x] = RIVET
    return grid


def disc(grid, cx, cy, radius, color):
    for y in range(16):
        for x in range(16):
            if (x - cx) ** 2 + (y - cy) ** 2 <= radius * radius:
                grid[y][x] = color


def frame(active):
    grid = housing()
    cx = cy = 7.5
    disc(grid, cx, cy, 5.2, OUTLINE)
    disc(grid, cx, cy, 4.4, SOCKET)
    disc(grid, cx, cy, 3.6, LENS_HOT if active else LENS_DARK)
    disc(grid, cx, cy, 2.7, GLOW if active else LENS)
    # Pupil: a thin slit while idle, wide once a creature is in range.
    pupil = ((7, 5), (8, 5), (7, 6), (8, 6), (7, 7), (8, 7), (7, 8), (8, 8), (7, 9), (8, 9), (7, 10), (8, 10)) if not active else (
        (6, 6), (7, 6), (8, 6), (9, 6), (6, 7), (7, 7), (8, 7), (9, 7), (6, 8), (7, 8), (8, 8), (9, 8), (7, 9), (8, 9)
    )
    if not active:
        pupil = ((7, 6), (8, 6), (7, 7), (8, 7), (7, 8), (8, 8), (7, 9), (8, 9))
    for x, y in pupil:
        grid[y][x] = PUPIL
    for x, y in ((6, 5), (5, 6)):
        grid[y][x] = GLINT
    return grid


def paste(image, grid, ox, oy):
    for y, row in enumerate(grid):
        for x, color in enumerate(row):
            image.putpixel((ox + x, oy + y), color)


def main():
    tile = Image.new("RGBA", (36, 18), CLEAR)
    paste(tile, frame(False), 0, 0)
    paste(tile, frame(True), 18, 0)
    tile.save(ROOT / "BuildersKit/Content/Tiles/CreatureSensorTile.png")
    item = Image.new("RGBA", (16, 16), CLEAR)
    paste(item, frame(False), 0, 0)
    item.save(ROOT / "BuildersKit/Content/Items/CreatureSensorItem.png")


if __name__ == "__main__":
    main()

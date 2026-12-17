#!/usr/bin/env python3
"""Rebuild the mod icons from the Lodebreaker item sprite with nearest-neighbour scaling."""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SPRITE = ROOT / "BuildersKit" / "Content" / "Items" / "Lodebreaker.png"
BACKGROUND = (41, 57, 91, 255)


def base_icon(size: int) -> Image.Image:
    item = Image.open(SPRITE).convert("RGBA")
    sprite = item.crop(item.getbbox())
    canvas = Image.new("RGBA", (size, size), BACKGROUND)
    canvas.alpha_composite(sprite, ((size - sprite.width) // 2, (size - sprite.height) // 2))
    return canvas


def small_icon() -> Image.Image:
    item = Image.open(SPRITE).convert("RGBA")
    sprite = item.crop(item.getbbox()).resize((28, 28), Image.NEAREST)
    canvas = Image.new("RGBA", (30, 30), BACKGROUND)
    canvas.alpha_composite(sprite, (1, 1))
    return canvas


def main() -> None:
    icon = base_icon(40)
    icon.resize((80, 80), Image.NEAREST).save(ROOT / "BuildersKit" / "icon.png")
    small_icon().save(ROOT / "BuildersKit" / "icon_small.png")
    (ROOT / "media").mkdir(exist_ok=True)
    icon.resize((400, 400), Image.NEAREST).save(ROOT / "media" / "icon-400.png")


if __name__ == "__main__":
    main()

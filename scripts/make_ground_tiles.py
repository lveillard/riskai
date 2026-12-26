"""Make the ground atlas tiles wrap, so their repeat never prints a grid on the terrain.

Every quadrant of a painted ground atlas is sampled as frac(uv)*.46+.02 (ImportedGround,
Meadow). The painted quadrants do not match at opposite edges, which draws a faint straight
line every repeat. This crossfades each edge band with the same tile shifted half a period,
one axis at a time, and fills the gutter with wrapped texels so mipmaps do not bleed.

Tiles that already wrap are left untouched, so running it again is a no-op.
Requires Pillow and numpy: python scripts/make_ground_tiles.py [--check]
"""
import argparse
from pathlib import Path
import sys

import numpy as np
from PIL import Image

PAINTED = Path(__file__).resolve().parents[1] / 'RiskAI/Assets/RiskAI/Resources/Painted'
ATLASES = ('GroundAtlas.png', 'StrategicAtlas.png', 'CliffAtlas-v07.png', 'BiomeAtlas-v06.png')
GUTTER, WINDOW, BAND = .02, .46, .16


def seam_ratio(tile):
    """Step across the wrap relative to the average step inside the tile (1 = invisible)."""
    ratios = []
    for axis in (0, 1):
        t = np.moveaxis(tile[..., :3], axis, 0)
        ratios.append(np.abs(t[0] - t[-1]).mean() / np.abs(np.diff(t, axis=0)).mean())
    return max(ratios)


def wrap_axis(tile, axis):
    t = np.moveaxis(tile, axis, 0)
    n = t.shape[0]
    x = (np.arange(n) + .5) / n
    edge = np.clip(np.minimum(x, 1 - x) / BAND, 0, 1)
    w = (edge * edge * (3 - 2 * edge)).reshape((n,) + (1,) * (t.ndim - 1))
    shifted = np.roll(t, n // 2, axis=0)
    mean = t.mean(axis=(0, 1), keepdims=True)
    # Dividing by the blend's gain keeps the painted contrast inside the band.
    mixed = mean + ((t - mean) * w + (shifted - mean) * (1 - w)) / np.sqrt(w * w + (1 - w) ** 2)
    return np.moveaxis(mixed, 0, axis)


def quadrants(size):
    half = size // 2
    gutter, window = round(GUTTER * size), round(WINDOW * size)
    for y in (0, half):
        for x in (0, half):
            yield y, x, half, gutter, window


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--check', action='store_true', help='only report; exit 1 when a tile does not wrap')
    args = parser.parse_args()
    bad = 0
    for name in ATLASES:
        image = Image.open(PAINTED / name)
        pixels = np.asarray(image.convert('RGB')).astype(np.float64)
        if pixels.shape[0] != pixels.shape[1]:
            sys.exit(f'{name}: the atlas must be square')
        result, changed = pixels.copy(), False
        for y, x, half, gutter, window in quadrants(pixels.shape[0]):
            inner = slice(y + gutter, y + gutter + window), slice(x + gutter, x + gutter + window)
            tile = pixels[inner]
            before = seam_ratio(tile)
            if before <= 1.25:
                print(f'{name} [{y},{x}] wraps ({before:.2f})')
                continue
            bad += 1
            if args.check:
                print(f'{name} [{y},{x}] DOES NOT WRAP ({before:.2f})')
                continue
            tile = wrap_axis(wrap_axis(tile, 0), 1)
            index = (np.arange(half) - gutter) % window
            result[y:y + half, x:x + half] = tile[np.ix_(index, index)]
            changed = True
            print(f'{name} [{y},{x}] {before:.2f} -> {seam_ratio(tile):.2f}')
        if changed:
            rgb = Image.fromarray(np.clip(np.rint(result), 0, 255).astype(np.uint8))
            if image.mode == 'RGBA':
                rgb.putalpha(image.getchannel('A'))
            rgb.save(PAINTED / name, optimize=True)
    return 1 if args.check and bad else 0


if __name__ == '__main__':
    raise SystemExit(main())

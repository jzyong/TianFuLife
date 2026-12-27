"""Offline cross-check for the two continuous sidewalks near the garage.

Derive the test coverage from the road file, independently of the player's
branch and paving tables. All coordinates are in metres in the XZ plane.
"""
from collections import Counter
from math import ceil
from pathlib import Path
import re

ROADS = Path(__file__).resolve().parents[1] / 'Project/Assets/Resources/Roads.txt'
STREETS = ('万东北一路', '乐学巷')
GARAGE = complex(-98.84, 0)


def corners(source=ROADS):
    arms = Counter()
    incoming, outgoing = {}, {}
    for row in source.read_text().splitlines():
        a, b, width, one, name, _ = row.split('|')
        arms.update((a, b))
        if name in STREETS:
            if one != '0' or float(width) != 8:
                raise ValueError(f'Review changed road profile on {name}')
            start, end = (complex(*map(float, p.split(','))) for p in (a, b))
            incoming[b] = name, end - start
            outgoing[a] = name, end - start
    for node, (name, before) in incoming.items():
        if arms[node] != 2 or complex(*map(float, node.split(','))) == GARAGE:
            continue
        if node not in outgoing or outgoing[node][0] != name:
            raise ValueError(f'Check segment orientation at {node}')
        after = outgoing[node][1]
        # A turn by theta shortens the inside edge by offset * tan(theta/2).
        rotation = after / before
        tangent = abs(rotation.imag) / (abs(rotation) + rotation.real)
        edge = min(abs(v) / ceil(abs(v) / 1.6) for v in (before, after)) - 7.12 * tangent
        if edge <= .06:
            raise ValueError(f'Collapsed inner edge on {name} at {node} ({edge:.4f} m)')
        yield name, node, edge


def validate(log):
    bends = list(corners())
    counts = Counter(name for name, _, _ in bends)
    if counts != {'万东北一路': 6, '乐学巷': 9}:
        raise ValueError(f'Review changed road topology {counts}')
    # Four offsets, two sides, 29 longitudinal samples per bend.
    expected = len(bends) * 4 * 2 * 29
    results = re.findall(r'^DISTRICT bends restored (\d+) samples (\d+) gaps (\d+) drops (\d+)$', log, re.M)
    if results != [('32', str(expected), '0', '0')]:
        raise ValueError(f'Expected {expected} continuous walking samples, got {results}')
    return f'{len(bends)} bends, {expected} samples, shortest edge {min(b[2] for b in bends):.3f} m'


if __name__ == '__main__':
    print(validate((ROADS.parents[3] / 'Reports/test/district/player.log').read_text()))

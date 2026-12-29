"""Match OSM vehicle signals to Roads.txt. Run after Tools/map.py, from repo root.

Output: source node, shared controller, incoming edge start/end, setback (m),
opposing phase group. Coordinates are the game's local road coordinates.
© OpenStreetMap contributors, ODbL 1.0. Phase and setback are simulated.
"""
from collections import defaultdict
import math
from pathlib import Path

import osmium as osm

folder = Path("Project/Assets/Resources")
edges = defaultdict(dict)
for row in (folder / "Roads.txt").read_text().splitlines():
    a, b, width, one, name, way = row.split("|")
    a, b = (tuple(map(float, point.split(","))) for point in (a, b))
    # direction in the source way relative to travel toward this node
    edges[b][a] = (float(width), "forward")
    edges[a][b] = (float(width), "backward" if one == "0" else None)


def signals():
    nodes = osm.FileProcessor(".cache/sichuan.osm.pbf", osm.osm.NODE)
    for n in nodes.with_filter(osm.filter.TagFilter(("highway", "traffic_signals"))):
        x = round((n.location.lon - 104.0961) * 96000, 2)
        z = round((n.location.lat - 30.4946298) * 110865, 2)
        if not (-5600 < x < 2350 and -11550 < z < 13000) or (x, z) not in edges:
            continue
        if any(math.dist((x, z), c) < 45 for c in ((-181.06, 172.74), (102.2, 173))):
            continue  # authored junctions
        yield (x, z), (n.id, n.tags.get("traffic_signals:direction"))


def junction(before, node):
    # A mapped stop line can be upstream of a divided intersection.
    start = node
    while len(edges[node]) == 2:
        nxt = next(p for p in edges[node] if p != before)
        if nxt == start or math.dist(start, nxt) > 85 or not edges[nxt][node][1]:
            return start
        before, node = node, nxt
    return node if len(edges[node]) > 2 else start


def far_side(a, p):
    # Some signal heads are mapped beyond the crossing, facing the
    # approaching traffic. Walk back to the entry on the same carriageway.
    current, downstream = a, p
    heading = math.atan2(p[1]-a[1], p[0]-a[0])
    seen = set()
    while current not in seen and math.dist(p, current) <= 80:
        seen.add(current)
        possible = []
        for q, (_, incoming) in edges[current].items():
            if not incoming or q == downstream:
                continue
            angle = math.atan2(current[1]-q[1], current[0]-q[0])
            if math.cos(angle-heading) > .85:
                possible.append((math.cos(angle-heading), q))
        if not possible:
            break
        prev = max(possible)[1]
        if len(edges[current]) > 2 and (math.dist(current, prev) > 28 or len(edges[prev]) == 2):
            return prev, current
        downstream, current = current, prev
    return None


def coordinate(p):
    return "%.2f,%.2f" % p


def connected(a, b):
    # Merge internal road segments only. Do not join overlapping flyovers.
    stack, visited = [a], {a}
    while stack:
        p = stack.pop()
        for q in edges[p]:
            if q == b:
                return True
            if q not in visited and math.dist(q, a) < 42 and math.dist(q, b) < 42:
                stack.append(q)
                visited.add(q)
    return False


source = dict(signals())
arms = []
for p, (osm_id, direction) in source.items():
    for a, (width, travel) in edges[p].items():
        if not travel or direction in ("forward", "backward") and travel != direction:
            continue
        target = junction(a, p) if len(edges[p]) == 2 else p
        # A nearby upstream crossing takes precedence over a distant
        # downstream slip lane when the source gives a travel direction.
        if len(edges[p]) == 2 and direction and (target == p or
                len(edges[a]) > 2 and math.dist(a, p) < math.dist(p, target)):
            entry = far_side(a, p)
            if entry:
                start, end = entry
                arms.append((end, start, end, osm_id, edges[end][start][0]))
                continue
        arms.append((target, a, p, osm_id, width))

groups = []
for target in sorted({arm[0] for arm in arms}):
    adjacent = [g for g in groups if any(math.dist(target, q) < 42 and connected(q, target) for q in g)]
    merged = {target}
    for g in adjacent:
        merged.update(g)
        groups.remove(g)
    groups.append(merged)

lines = []
for group in groups:
    entries = [arm for arm in arms if arm[0] in group and arm[1] not in group]
    if not entries:
        continue
    controller = min(arm[3] for arm in entries)
    def bearing(arm):
        _, a, p, *_ = arm
        return math.atan2(p[1]-a[1], p[0]-a[0])
    axis = bearing(max(entries, key=lambda arm: arm[4]))
    used = []
    # Prefer an explicit incoming signal to a centre-node inference.
    for arm in sorted(entries, key=lambda arm: len(edges[arm[2]])):
        target, a, p, osm_id, width = arm
        angle = bearing(arm)
        if any(math.cos(angle - d) > .93 and math.dist(p, q) < 85
               for d, q in used):
            continue
        used.append((angle, p))
        cross = int(abs(math.cos(angle - axis)) < .7071)
        setback = 0
        if len(edges[p]) > 2:
            side = max(w for w, _ in edges[p].values())
            setback = min(side / 2 + 3, math.dist(a, p) * .75)
        lines.append(f"{osm_id}|{controller}|{coordinate(a)}|{coordinate(p)}|{setback:.2f}|{cross}")
assert lines and len(lines) == len(set(lines))
assert len({tuple(row.split("|")[2:4]) for row in lines}) == len(lines)
(folder / "TrafficSignals.txt").write_text("\n".join(sorted(lines)) + "\n")
print(len(source), "nodes,", len({r.split('|')[1] for r in lines}), "controllers,", len(lines), "approaches")

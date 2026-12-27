"""Extract Jinjiang and Wuchazi pedestrian decks from the same ODbL data as Roads."""

from pathlib import Path
import osmium as osm
import shapely as sh
from shapely.ops import linemerge
from shapely.geometry.polygon import orient
from shapely.affinity import rotate
import math

source = ".cache/sichuan.osm.pbf"
out = Path("Project/Assets/Resources")


def xy(p):
    return round((p.lon - 104.0961) * 96000, 2), round((p.lat - 30.4946298) * 110865, 2)


def pair(p):
    return "%.2f,%.2f" % tuple(p)


def coord(p):
    return tuple(map(float, p.split(",")))


rels = {}
for rel in osm.FileProcessor(source, osm.osm.RELATION).with_filter(
    osm.filter.IdFilter([3970340, 3970352])
):
    rels[rel.id] = {m.ref: m.role for m in rel.members if m.type == "w"}
paths = [
    830762028,
    839310748,
    1298131005,
    830762029,
    485158858,
    665762650,
    665762663,
    665762664,
    845754908,
    484509731,
    1065034161,
    845754909,
]
parts = {}
ids = set(paths).union(*rels.values())
for w in (
    osm.FileProcessor(source)
    .with_locations("sparse_mem_array")
    .with_filter(osm.filter.IdFilter(list(ids)))
):
    if w.is_way():
        parts[w.id] = sh.LineString([xy(p.location) for p in w.nodes])
assert ids == parts.keys()


def body(rel):
    def rings(key):
        lines = linemerge([parts[i] for i, v in rels[rel].items() if v == key])
        assert all(line.is_ring for line in sh.get_parts(lines))
        return sh.union_all([sh.Polygon(r).buffer(0) for r in sh.get_parts(lines)])

    return rings("outer").difference(rings("inner"))


water = body(3970340).intersection(sh.box(-5600, 6530, 2350, 13000)).simplify(0.55)
# The park lagoon is a separate polygon west of the river.
lagoon = body(3970352)
print(
    "river",
    water.area,
    "lagoon",
    lagoon.area,
    "overlap",
    lagoon.intersection(water).area,
)
water = water.union(lagoon.simplify(0.55))
rows = []
for i in [665762650, 665762663, 665762664]:
    for a, b in zip(parts[i].coords, parts[i].coords[1:]):
        rows.append("Trail|" + pair(a) + "|" + pair(b))
residential = sh.union_all(
    [
        sh.Polygon(parts[i]).buffer(0)
        for i in [845754908, 484509731, 1065034161, 845754909]
    ]
)
for line in (out / "Districts.txt").read_text().splitlines():
    kind, name, floors, path = line.split("|")
    if kind != "B":
        continue
    pts = path.split(";")
    if sh.Polygon(list(map(coord, pts))).representative_point().within(residential):
        rows.append("Home|" + pts[0])
roads = []
for line in (out / "Roads.txt").read_text().splitlines():
    a, b, w, *_ = line.split("|")
    if coord(a)[1] > 6300 and -2800 < coord(a)[0] < -500:
        roads.append(
            sh.LineString([coord(a), coord(b)]).buffer(float(w) / 2 + 3.2, quad_segs=3)
        )
road = sh.union_all(roads)
main = sh.LineString([*parts[830762028].coords[:-1], *parts[839310748].coords])
lower = sh.LineString([*parts[1298131005].coords[:-1], *parts[830762029].coords])
print("bridge", main.length, lower.length, main.intersection(lower))
for name, line in [("Main", main), ("Lower", lower)]:
    rows.append(name + "|" + ";".join(map(pair, line.coords)))
assert main.distance(sh.Point(lower.coords[0])) < 0.01
for poly in sh.get_parts(water):
    poly = orient(poly, sign=1)
    for ring in [poly.exterior, *poly.interiors]:
        for segment in sh.get_parts(sh.LineString(ring).difference(road)):
            coast = sh.segmentize(segment, 10)
            for a, b in zip(coast.coords, coast.coords[1:]):
                if math.dist(a, b) < 0.08 or min(a[1], b[1]) >= 12999:
                    continue
                rows.append("Bank|" + pair(a) + "|" + pair(b))
    for tri in sh.constrained_delaunay_triangles(poly).geoms:
        a, b, c = orient(tri, -1).exterior.coords[:3]
        rows.append("J|" + pair(a) + "|" + pair(b) + "|" + pair(c))
# Seed a mixed grove only on mapped western park land. Allow walkable approaches.
import random

rng = random.Random(485158858)
reserve = (
    sh.Polygon(parts[485158858])
    .buffer(-4)
    .difference(water.buffer(2))
    .difference(road)
    .difference(main.buffer(10))
    .intersection(sh.box(-1850, 6975, -1500, 7440))
)
trees = []
for i in range(550):
    x, z = rng.uniform(-1850, -1500), rng.uniform(6975, 7440)
    if reserve.contains(sh.Point(x, z)) and all(
        math.dist((x, z), q) > 5.7 for q in trees
    ):
        trees.append((x, z))
        rows.append("Grove|" + pair((x, z)))
keep = water.union(main.buffer(7)).union(lower.buffer(7))
for line in (out / "Urban.txt").read_text().splitlines():
    f = line.split("|")
    if f[0] != "I":
        continue
    x, z = coord(f[1])
    w, d = float(f[3]) / 2, float(f[4]) / 2
    if keep.intersects(rotate(sh.box(x - w, z - d, x + w, z + d), -float(f[6]))):
        rows.append("X|" + f[1])
    elif f[2] == "residential" and abs(x + 1592) < 540 and abs(z - 7384) < 540:
        rows.append("Home|" + f[1])
from collections import Counter

print(Counter(r.split("|")[0] for r in rows))
(out / "Jinjiang.txt").write_text("\n".join(rows) + "\n")

"""Regenerate the Global Center outline and locally tessellated architectural lettering."""

from pathlib import Path
import osmium as osm
import shapely as sh
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
from fontTools.varLib.instancer import instantiateVariableFont

src = ".cache/sichuan.osm.pbf"
output = Path("Project/Assets/Resources/GlobalCentre.txt")


# ID references and data source are documented in Reports/garden/GARDEN.md.
# Pyosmium buffers are valid only inside the iterator.
def outline():
    for r in osm.FileProcessor(src, osm.osm.RELATION).with_filter(
        osm.filter.IdFilter([9109042])
    ):
        assert {(m.ref, m.role) for m in r.members} == {
            (200371836, "outer"),
            (795476486, "inner"),
        }
        height = int(r.tags["height"])
    rows = [f"Height|{height}"]
    features = {
        655211240: "Lot", 656923480: "Meadow",
        1297586630: "Loop", 1297586631: "Link", 1297586632: "Link",
        **{k: "Aisle" for k in range(992967424, 992967430)},
        992969304: "Aisle",
        **{k: "Aisle" for k in range(1300802584, 1300802590)},
        1300802593: "Aisle",
    }
    records = {}
    for w in (
        osm.FileProcessor(src)
        .with_locations("sparse_mem_array")
        .with_filter(osm.filter.IdFilter([200371836, 795476486, *features]))
    ):
        if not w.is_way():
            continue
        pts = [
            ((n.lon - 104.0961) * 96000, (n.lat - 30.4946298) * 110865) for n in w.nodes
        ]
        if w.id in features:
            kind = features[w.id]
            if kind in ("Lot", "Meadow"):
                assert w.is_closed()
            else:
                assert w.tags["highway"] == ("service" if kind == "Aisle" else "footway")
            records[w.id] = pts
            continue
        if w.id == 200371836:
            assert len(pts) == 36 and w.nodes[15].ref == 3085278719
            assert 229000 < sh.Polygon(pts).area < 230000
        rows.append(
            ("Outer" if w.id == 200371836 else "Inner")
            + "|"
            + ";".join(f"{x:.2f},{z:.2f}" for x, z in pts)
        )
    assert len(rows) == 3
    assert set(records) == set(features)
    for key, kind in features.items():
        pts = records[key]
        rows.append(kind + "|" + ";".join(f"{x:.2f},{z:.2f}" for x,z in pts))
        if kind in ("Lot", "Meadow"):
            polygon = sh.Polygon(pts)
            assert polygon.is_valid
            for tri in sh.constrained_delaunay_triangles(polygon).geoms:
                corners = list(tri.exterior.coords)[:3]
                if sh.is_ccw(tri.exterior):
                    corners.reverse()
                rows.append(kind + "Face|" + ";".join(f"{x:.2f},{z:.2f}" for x,z in corners))
    return rows


class Shape(BasePen):
    def __init__(self, gs):
        super().__init__(gs)
        self.rings = []

    def _moveTo(self, p):
        self.rings.append([p])

    def _lineTo(self, p):
        self.rings[-1].append(p)

    def _curveToOne(self, a, b, c):
        p = self._getCurrentPoint()
        for t in (0.25, 0.5, 0.75, 1):
            u = 1 - t
            self._lineTo(
                tuple(
                    u**3 * i + 3 * t * u * u * j + 3 * u * t * t * k + t**3 * l
                    for i, j, k, l in zip(p, a, b, c)
                )
            )

    def _qCurveToOne(self, a, b):
        p = self._getCurrentPoint()
        for t in (0.333, 0.667, 1):
            self._lineTo(
                tuple(
                    (1 - t) ** 2 * i + 2 * t * (1 - t) * j + t * t * k
                    for i, j, k in zip(p, a, b)
                )
            )


def lettering():
    font = instantiateVariableFont(TTFont(".cache/Noto.ttf"), {"wght": 670})
    glyphs = font.getGlyphSet()
    rows = []
    for key, text, w, h, base in [
        ("Title", "环球中心", 117, 17.5, 57),
        ("Latin", "GLOBAL CENTER", 114, 6.8, 46),
        ("Retail", "环球购物中心    水上乐园", 68, 4.5, 17.6),
    ]:
        parts = []
        dx = 0
        for letter in text:
            g = glyphs[font.getBestCmap()[ord(letter)]]
            pen = Shape(glyphs)
            g.draw(pen)
            shape = sh.Polygon()
            for ring in pen.rings:
                if len(ring) > 2:
                    shape = shape.symmetric_difference(
                        sh.Polygon([(dx + x, y) for x, y in ring]).buffer(0)
                    )
            if not shape.is_empty:
                parts.append(shape)
            dx += g.width + 100
        geom = sh.union_all(parts).simplify(4)
        x0, y0, x1, y1 = geom.bounds
        for tri in sh.constrained_delaunay_triangles(geom).geoms:
            # Local sign right is +north, vertical up. Clockwise triangles face east.
            pts = [
                ((x - x0) * w / (x1 - x0) - w * 0.5, base + (y - y0) * h / (y1 - y0))
                for x, y in list(tri.exterior.coords)[:3]
            ]
            if sh.is_ccw(tri.exterior):
                pts.reverse()
            rows.append(key + "|" + ";".join(f"{x:.4f},{y:.4f}" for x, y in pts))
    return rows


if __name__ == "__main__":
    rows = outline() + lettering()
    output.write_text("\n".join(rows) + "\n")
    print(output, len(rows))

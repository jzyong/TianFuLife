"""Compile the three uncompressed RiverSUV game GLBs for Unity's SUVImporter.

Run from the repository root. This intentionally accepts only the source
asset's named nodes, interleaved or packed attributes and triangle lists.
"""

from argparse import ArgumentParser
from pathlib import Path
from tempfile import TemporaryDirectory
from filecmp import cmp
import numpy as np
import json
import struct

src = Path("ArtSource/RiverSUV/game")


def source(i):
    raw = (src / f"SUV_LOD{i}.glb").read_bytes()
    magic, version, length, size, kind = struct.unpack_from("<4sIII4s", raw)
    if (magic, version, length, kind) != (b"glTF", 2, len(raw), b"JSON") or raw[
        24 + size : 28 + size
    ] != b"BIN\0":
        raise ValueError(f"Invalid binary glTF in LOD{i}")
    g = json.loads(raw[20 : 20 + size])

    def get(k):
        a = g["accessors"][k]
        v = g["bufferViews"][a["bufferView"]]
        typ = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        n = {"VEC3": 3, "VEC2": 2, "SCALAR": 1, "VEC4": 4}[a["type"]]
        return np.ndarray(
            (a["count"], n),
            dtype=typ,
            buffer=raw,
            offset=28 + size + v.get("byteOffset", 0) + a.get("byteOffset", 0),
            strides=(
                v.get("byteStride", np.dtype(typ).itemsize * n),
                np.dtype(typ).itemsize,
            ),
        )

    if len(g["nodes"]) != 7 or {node["name"] for node in g["nodes"]} != {
        "SUV_" + n for n in ("Body", "Cabin", "Steering", "FL", "FR", "RL", "RR")
    }:
        raise ValueError(f"Unexpected nodes in LOD{i}")
    for node in g["nodes"]:
        if any(prop in node for prop in ("matrix", "rotation", "scale", "children")):
            raise ValueError("Bake node transforms before compiling " + node["name"])
        for p in g["meshes"][node["mesh"]]["primitives"]:
            if p.get("mode", 4) != 4:
                raise ValueError("Expected triangle lists")
            yield (
                node["name"][4:],
                np.array(node.get("translation", [0, 0, 0])),
                g["materials"][p["material"]]["name"],
                {k: get(v) for k, v in p["attributes"].items()},
                get(p["indices"]).reshape(-1, 3),
            )


# Input is the seven named glTF nodes from ArtSource/RiverSUV/game.
# glTF (rear, up, left) -> Unity (right, up, forward). The game pose is
# halfway between the axles. A V flip and reflection cancel for tangent.w.
def unity(x):
    return x[..., [2, 1, 0]] * np.array([-1, 1, -1], dtype=np.float32)


def groups(n, m, p, f):
    if n != "Body":
        yield n if n in ("Cabin", "Steering") else "Wheel" + n, f
    elif m in ("Glass", "Smoke"):
        yield "Glass", f
    elif m in ("DRL", "Stop"):
        centre = p[f].mean(axis=1)
        if m == "Stop":
            tail = abs(centre[:, 2]) > 0.651
            yield "TailLED", f[tail]
            f = f[~tail]
            centre = centre[~tail]
        for side, mask in [("L", centre[:, 2] > 0), ("R", centre[:, 2] <= 0)]:
            yield ("RearTurn" if m == "Stop" else "FrontTurn") + side, f[mask]
    elif m == "Trim":
        # Source rolling.py places the four caliper shells in the static body.
        # Separate whole faces only, keeping the wheel liners on the body.
        x, y, z = p.T
        used = np.zeros(len(f), dtype=bool)
        for axle, offset in [("F", 0), ("R", 2.779)]:
            for side, sgn in [("L", 1), ("R", -1)]:
                mask = (
                    (x - offset > 0.108)
                    & (x - offset < 0.21)
                    & (abs(y - 0.36425) < 0.085)
                    & (z * sgn > 0.844)
                    & (z * sgn < 0.91)
                )
                assert not (mask[f].any(1) ^ mask[f].all(1)).any(), (
                    "caliper cut an adjacent panel"
                )
                good = mask[f].all(1)
                used |= good
                yield "Caliper" + axle + side, f[good]
        yield "Body", f[~used]
    else:
        yield "Body", f


def compile_car(out):
    from hashlib import sha256

    tmp = out.with_suffix(".tmp~")
    with tmp.open("wb") as file:

        def integer(x):
            file.write(struct.pack("<I", x))

        def blob(b):
            integer(len(b))
            file.write(b)

        def string(s):
            blob(s.encode("utf8"))

        file.write(b"SUV1")
        for channel in ("Color", "MR", "Normal"):
            blob((src / f"SUV_{channel}.png").read_bytes())
        for tier in range(3):
            data = list(source(tier))
            pivots = {"Wheel" + n: t for n, t, *rest in data if len(n) == 2}
            total = 0
            rows = []
            for n, t, m, attrs, f in data:
                p = attrs["POSITION"]
                for key, faces in groups(n, m, p, f):
                    assert len(faces) > 0 and "NORMAL" in attrs
                    ids, idx = np.unique(
                        faces[:, [0, 2, 1]].reshape(-1), return_inverse=True
                    )
                    pivot = (
                        pivots["Wheel" + key[-2:]] if key.startswith("Caliper") else t
                    )
                    origin = (
                        unity(pivot) + [0, 0, 1.3895] if np.any(pivot) else np.zeros(3)
                    )
                    pos = unity(p[ids] + t) - origin + [0, 0, 1.3895]
                    normal = unity(attrs["NORMAL"][ids])
                    vertices = np.zeros((len(ids), 12), dtype="<f4")
                    vertices[:, :3] = pos
                    vertices[:, 3:6] = normal
                    if "TANGENT" in attrs:
                        tan = attrs["TANGENT"][ids]
                        vertices[:, 6:9] = unity(tan[:, :3])
                        vertices[:, 9] = tan[:, 3]
                    else:
                        assert m != "Trim"
                        axis = np.eye(3)[np.argmin(abs(normal), axis=1)]
                        a = np.cross(normal, axis)
                        vertices[:, 6:9] = a / np.maximum(
                            1e-8, np.linalg.norm(a, axis=1)[:, None]
                        )
                        vertices[:, 9] = 1
                    if "TEXCOORD_0" in attrs:
                        vertices[:, 10:] = attrs["TEXCOORD_0"][ids]
                        vertices[:, 11] = 1 - vertices[:, 11]
                    assert np.isfinite(vertices).all()
                    rows.append((key, m, origin, vertices, idx.astype("<u4")))
                    total += len(faces)
            if len(rows) != 21:
                raise ValueError(f"Unexpected primitive count in LOD{tier}")
            assert total == sum(len(row[-1]) for row in data)
            print(
                tier,
                total,
                len(rows),
                sha256((src / f"SUV_LOD{tier}.glb").read_bytes()).hexdigest(),
            )
            integer(len(rows))
            for key, m, origin, vertices, idx in rows:
                string(key)
                string(m)
                file.write(struct.pack("<fff", *origin))
                blob(vertices.tobytes())
                blob(idx.tobytes())
    tmp.replace(out)


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument(
        "--check",
        action="store_true",
        help="Rebuild to a temporary directory and compare every byte with the Unity asset",
    )
    target = Path("Project/Assets/Resources/RiverSUV.suvmesh")
    if parser.parse_args().check:
        with TemporaryDirectory() as temp:
            candidate = Path(temp) / target.name
            compile_car(candidate)
            if not target.is_file() or not cmp(candidate, target, shallow=False):
                raise SystemExit(
                    f"Missing or outdated {target}. Run Tools/suv.py to regenerate."
                )
            print("Verified", target)
    else:
        compile_car(target)

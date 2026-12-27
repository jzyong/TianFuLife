"""Read-only structural checks for TianfuLife Blender sources. Run via run_in_blender.py."""
import argparse
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector
import numpy as np


def values(items, field, size):
    buf = np.empty(len(items) * size, dtype=np.float32)
    items.foreach_get(field, buf)
    return buf.reshape((-1, size))


def check_face(obj, errors):
    mesh = obj.data
    eye = obj.name == "Cornea"
    names = [layer.name for layer in mesh.uv_layers]
    report = {"uv": names, "keys": {}}
    if (eye and names[:1] != ["UVMap"]) or (not eye and names != ["Atlas"]):
        errors.append(f"{obj.name}: unexpected UV layers {names}")
    if names:
        data = values(mesh.uv_layers[0].uv, "vector", 2)
        if not len(data) or not np.isfinite(data).all() or np.any(np.ptp(data, axis=0) < 1e-6):
            errors.append(f"{obj.name}: empty, invalid or collapsed UV0")
        else:
            # Same interior UV sample checks as Tools/art.py export().
            margin, limit = (0.01, 8500) if eye else (0.1, 10000)
            count = int(np.count_nonzero(((data > margin) & (data < 1 - margin)).all(axis=1)))
            report["interior_uv_loops"] = count
            if count <= limit:
                errors.append(f"{obj.name}: {count} interior loops, expected > {limit}")
    keys = mesh.shape_keys
    if not keys or not keys.use_relative or keys.reference_key.name != "Basis":
        errors.append(f"{obj.name}: missing relative Basis")
        return report
    basis = values(keys.reference_key.data, "co", 3)
    for name in (["Blink", "Smile", "LookLeft", "LookRight"] if eye else ["Blink", "Smile"]):
        key = keys.key_blocks.get(name)
        if key is None or key.relative_key != keys.reference_key or len(key.data) != len(basis):
            errors.append(f"{obj.name}.{name}: missing or incompatible with Basis")
            continue
        if key.mute or key.slider_max < 1 or key.slider_min > 0:
            errors.append(f"{obj.name}.{name}: muted or limited control")
        delta = values(key.data, "co", 3) - basis
        if not len(delta) or not np.isfinite(delta).all():
            errors.append(f"{obj.name}.{name}: invalid coordinates")
            continue
        dist = np.linalg.norm(delta, axis=1)
        count = int(np.count_nonzero(dist > 1e-7))
        report["keys"][name] = {"moving": count, "max_local": round(float(dist.max()), 8)}
        if not count:
            errors.append(f"{obj.name}.{name}: no displacement")
        if name.startswith("Look"):
            sign = -1 if name == "LookLeft" else 1
            for side in (-1, 1):
                shifts = delta[basis[:, 0] * side > 0, 0] * sign
                if not np.any(shifts > 1e-7) or np.any(shifts < -1e-7):
                    errors.append(f"{obj.name}.{name}: wrong or absent X movement on side {side}")
    return report


def run(variant=None):
    objects = bpy.context.scene.objects
    stem = Path(bpy.data.filepath).stem
    if variant is None:
        variant = {"Lin": "seat", "Xiao": "seat", "LinWalk": "walk", "XiaoWalk": "walk"}.get(stem)
    if variant not in {"seat", "walk"}:
        return {"ok": False, "pass": False, "error": "Supply --variant seat or walk for renamed files"}
    walk = variant == "walk"
    errors = []
    result = {"ok": True, "asset": stem, "variant": variant, "errors": errors,
              "scope": "TianfuLife source structure only", "face": {}, "mesh_vertices": {}}
    for name, point in {"Zero": (0, 0, 0), "Aim": (0, 1, 0), "UpRef": (0, 0, 1)}.items():
        obj = objects.get(name)
        if obj is None or obj.type != "EMPTY" or (obj.matrix_world.translation - Vector(point)).length > 1e-5:
            errors.append(f"{name}: missing or misplaced calibration marker")
    parents = {"Spine": None, "Head": "Spine"}
    for side in (".L", ".R"):
        parents.update({"Arm"+side: "Spine", "Forearm"+side: "Arm"+side,
                        "Thigh"+side: "Spine", "Leg"+side: "Thigh"+side})
        if walk:
            parents["Shoe"+side] = "Leg"+side
    rig = objects.get("SeatRig")
    if rig is None or rig.type != "ARMATURE":
        errors.append("SeatRig: missing armature")
    else:
        for name, parent in parents.items():
            bone = rig.data.bones.get(name)
            if not bone or (bone.parent.name if bone.parent else None) != parent or not bone.use_deform:
                errors.append(f"{name}: missing, nondeforming or incorrect parent (expected {parent})")
    meshes = [name for name in parents if not (walk and name.startswith("Leg."))]
    for name in meshes + ["Face", "Cornea"]:
        obj = objects.get(name)
        if obj is None or obj.type != "MESH" or not len(obj.data.vertices):
            errors.append(f"{name}: missing or empty mesh")
            continue
        result["mesh_vertices"][name] = len(obj.data.vertices)
        if not rig or not any(m.type == "ARMATURE" and m.object == rig and m.show_viewport
                              and m.use_vertex_groups for m in obj.modifiers):
            errors.append(f"{name}: missing active SeatRig modifier")
        if name in {"Face", "Cornea"}:
            result["face"][name] = check_face(obj, errors)
        expected = ["Head" if name in {"Face", "Cornea"} else name]
        if walk and name.startswith("Thigh."):
            expected.append("Leg" + name[-2:])
        allowed = {g.index for g in obj.vertex_groups if g.name in expected}
        extra = {g.index for g in obj.vertex_groups if g.name in parents and g.index not in allowed}
        bad = blended = 0
        for v in obj.data.vertices:
            weights = [g.weight for g in v.groups if g.group in allowed and g.weight > 0]
            if abs(sum(weights) - 1.0) > 1e-4 or any(
                    g.group in extra and g.weight > 1e-4 for g in v.groups):
                bad += 1
            if len(weights) == 2:
                blended += 1
        if bad:
            errors.append(f"{name}: {bad} vertices lack normalized weights for {expected}")
        if len(expected) == 2 and not blended:
            errors.append(f"{name}: no blended knee weights")
    result["pass"] = not errors
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--variant", choices=("seat", "walk"))
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    print("@@JSON@@" + json.dumps(run(args.variant), allow_nan=False))

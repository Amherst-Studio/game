"""Run in Blender from the project root to inspect the prop contact sections."""
from pathlib import Path
import subprocess
import tempfile

import bpy


def inspect(asset):
    with tempfile.TemporaryDirectory(dir="tools/grip77") as work:
        path = Path(work) / "read.fbx"
        path.write_bytes(subprocess.check_output(["git", "show", "HEAD:Assets/" + asset + ".fbx"]))
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete()
        bpy.ops.import_scene.fbx(filepath=str(path.resolve()))
        for obj in bpy.data.objects:
            if obj.type != "MESH":
                continue
            points = [obj.matrix_world @ v.co for v in obj.data.vertices]
            print(asset, obj.name, "XYZ bounds (mm)", bounds(points))
            if not asset.startswith("Shelter28"):
                continue
            # Tool shafts run up Blender Z. The game flips X on import.
            for h in sorted({round(p.z * 1000) for p in points if p.z < .05}):
                ring = [p for p in points if round(p.z * 1000) == h]
                print("shaft", h, bounds(ring))


def bounds(points):
    return [(round(min(v[i] for v in points) * 1000, 1),
             round(max(v[i] for v in points) * 1000, 1)) for i in range(3)]


for model in ("Shelter28/Model/axe", "Shelter28/Model/hammer", "Resources/Props32People/Pizza",
              "Resources/Props32People/Folder", "Resources/Props32People/Yarn", "Resources/Props32Town/Parcel"):
    inspect(model)

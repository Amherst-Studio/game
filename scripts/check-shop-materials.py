"""Check the URP shop finishes and recompute fade smoothness from the masks.

Run with Python 3 and Pillow from any directory. No Unity import is needed.
"""
from pathlib import Path
import re

from PIL import Image

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
RESOURCES = ASSETS / "Resources"
LIT = "933532a4fcc9baf4fa0491de14d08ed7"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def field(text, key):
    match = re.search(r"^\s*(?:- )?" + re.escape(key) + r": (.+)$", text, re.M)
    require(match, f"Missing {key}")
    return match[1].strip()


def check_finish(path, glowing):
    name = path.name
    mat = path.with_suffix(".mat").read_text()
    require(LIT in field(mat, "m_Shader"), f"{name} requires URP Lit")
    keywords = mat.split("m_InvalidKeywords:")[0]
    for flag in ("_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP"):
        require(flag in keywords, f"{name} lacks {flag}")
    for slot, value in (("_SmoothnessTextureChannel", 0), ("_Smoothness", 1),
                        ("_OcclusionStrength", 1), ("_WorkflowMode", 1)):
        require(float(field(mat, slot)) == value, f"{name} changed {slot}")

    bindings = dict(re.findall(r"- (_\w+):\s*m_Texture: \{fileID: 2800000, guid: (\w+)", mat))
    channels = {"Base": ["_BaseMap"], "Normal": ["_BumpMap"],
                "Mask": ["_MetallicGlossMap", "_OcclusionMap"]}
    if glowing:
        channels["Glow"] = []  # Assigned at runtime by FrontArt22.
    sizes = set()
    for suffix, slots in channels.items():
        texture, = [p for p in path.parent.glob(name + "_" + suffix + ".*")
                    if p.suffix in (".jpg", ".png")]
        meta = Path(str(texture) + ".meta").read_text()
        for slot in slots:
            require(bindings.get(slot) == field(meta, "guid"), f"{name} miswired {slot}")
        require(int(field(meta, "sRGBTexture")) == (suffix in ("Base", "Glow")),
                f"{texture.name} has incorrect colour space")
        with Image.open(texture) as image:
            sizes.add(image.size)
            if suffix == "Normal":
                require(field(meta, "textureType") == "1", f"{name} lost normal map import")
            if suffix == "Glow":
                require(image.convert("RGB").getbbox(), f"{name} has no luminous pixels")
            if suffix == "Mask":
                require(field(meta, "alphaUsage") == "1" and "A" in image.getbands(),
                        f"{name} lost smoothness alpha")
                counts = image.getchannel("A").histogram()
                require(sum(n > 0 for n in counts) > 1, f"{name} has uniform smoothness")
    require(len(sizes) == 1, f"{name} atlas dimensions differ")
    total = sum(counts)
    cumulative = 0
    for alpha, count in enumerate(counts):
        cumulative += count
        if 2 * cumulative >= total:
            return alpha


def main():
    source = (ASSETS / "Amherst/Front22Art.cs").read_text()
    fades = dict(re.findall(r"Street\(Part\.\w+,\s*KerbsideKit.Kind\.(\w+),\s*(\d+)\)", source))
    for name in ("AFrame", "CafeSet", "HoseReel"):
        median = check_finish(RESOURCES / "Props29" / name / name, False)
        require(fades.get(name) == str(median), f"{name} needs mask median {median}")
        print(f"{name} fade smoothness {median}/255 = {median / 255:.3f}")
    for name, material in (("Garage", "surface"), ("Shop", "enamel")):
        check_finish(RESOURCES / "Props32Town" / name, True)
        require(re.search(r"GlowingFinish\(\s*" + material + r",\s*glow,", source),
                f"{name} must retain its imported finish when lit")
    print("OK: 5 imported finishes, 2 emission maps and 3 fade proxies")


if __name__ == "__main__":
    main()

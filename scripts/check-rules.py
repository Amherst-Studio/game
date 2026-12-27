#!/usr/bin/env python3
"""Fail if a change brings back something the game now leaves to Unity.

  python3 scripts/check-rules.py            check the last commit
  python3 scripts/check-rules.py <commit>   check another commit or branch
  python3 scripts/check-rules.py --lower    after removing old code: write the lower numbers to scripts/rules.json

The rules are in AGENTS.md under "Unity first". scripts/rules.json holds what is still left of the old ways, per file.
Those numbers may only go down. Reads Git only, so it needs neither Unity nor the downloaded assets.
Exit code: 0 fine, 1 a rule is broken.
"""
import json
import re
import subprocess
import sys

STORE = "scripts/rules.json"
RULES = {
    "imgui": (r"\bvoid OnGUI\b|\bGUI\.[A-Z]|\bGUILayout\.", "Screens are UI Toolkit documents. See Assets/Amherst/Screens.cs."),
    "devices": (r"\b(Keyboard|Gamepad|Mouse)\.current\b|\bInput\.Get(Key|Axis|Button|Mouse)",
                "Ask for a command through Actions in Assets/Amherst/Input, so players can rebind it."),
    "saves": (r"\bPlayerPrefs\.(Set|Delete)", "Progress goes into ProgressFile in Assets/Amherst/Activities/Save.cs."),
    "physics": (r"\bPhysics\.Simulate\(|\bsimulationMode\s*=[^=]", "Unity steps the physics. Work in FixedUpdate."),
    "sound": (r"\bOnAudioFilterRead\b", "Play an AudioClip on an AudioSource."),
    "drawing": (r"\bGraphics\.(DrawMesh|RenderMesh|DrawProcedural|RenderPrimitives)|\bGL\.Begin\b",
                "Use a GameObject with a MeshRenderer, so light, shadows and culling work by themselves."),
    "switches": (r"\bValley\.Off\(\"", "No new switch for an old way. One way stays."),
}


def git(*args):
    return subprocess.run(["git", *args], check=True, capture_output=True).stdout


def count(commit):
    found = {name: {} for name in RULES}
    paths = [p for p in git("ls-tree", "-r", "-z", "--name-only", commit, "Assets/Amherst").decode().split("\0")
             if p.endswith(".cs") and not re.search(r"(Probe|Check|Bench|Tour|TestSeam)\.cs$", p)]
    feed = "".join(f"{commit}:{p}\n" for p in paths).encode()
    data = subprocess.run(["git", "cat-file", "--batch"], input=feed, check=True, capture_output=True).stdout
    at = 0
    for path in paths:
        end = data.index(b"\n", at)
        size = int(data[at:end].split()[-1])
        text = data[end + 1:end + 1 + size].decode("utf-8", "replace")
        at = end + size + 2
        text = re.sub(r"(?m)^\s*//.*$", "", text)
        for name, (pattern, _) in RULES.items():
            n = len(re.findall(pattern, text))
            if n:
                found[name][path] = n
    return found


def main():
    args = sys.argv[1:]
    lower = "--lower" in args
    commit = next((a for a in args if not a.startswith("-")), "HEAD")
    now = count(commit)
    if "--first" in args:
        left = now
    else:
        left = json.loads(git("show", f"{commit}:{STORE}"))
    broken = [(name, path, n, left.get(name, {}).get(path, 0)) for name, files in now.items()
              for path, n in files.items() if n > left.get(name, {}).get(path, 0)]
    if broken:
        for name, path, n, allowed in broken:
            print(f"{path}: {n} x {name}, allowed {allowed}. {RULES[name][1]}")
        print("\nThese are ways we removed on purpose. If Unity really has no answer, say so in the pull request and ask the owner first.")
        return 1
    if lower or "--first" in args:
        with open(STORE, "w", encoding="utf-8", newline="\n") as f:
            json.dump(now, f, indent=1, sort_keys=True)
            f.write("\n")
        print(f"wrote {STORE}")
    print("OK: " + ", ".join(f"{name} {sum(now[name].values())} left" for name in RULES))
    return 0


sys.exit(main())

#!/usr/bin/env python3
"""Verify that broken, partial and stale Play Mode reports cannot pass CI."""
import runpy
import sys
import unittest
from pathlib import Path

proof = runpy.run_path(str(Path(__file__).with_name("driving-evidence.py")))
tree = sys.argv.pop(1) if len(sys.argv) > 1 else "HEAD"
git = proof["git"]
paths = proof["manifest"](tree)
version = git("show", tree + ":ProjectSettings/ProjectVersion.txt").split()[1]
lines = git("show", f"{tree}:scripts/driving-evidence.txt").splitlines()


class DrivingEvidence(unittest.TestCase):
    def test_real_results(self):
        proof["validate"](lines, paths, version)

    def test_source_change(self):
        for name in ("Handling", "Vehicles13/DrivePedals", "VehicleWheelDrive", "Vehicles13/VehicleTables",
                     "NativeTyreSurface", "VehicleHandlingDrive", "DrivingSafetyCheck", "Burnout20", "Rally21Drive", "Crash8"):
            path = f"Assets/Amherst/{name}.cs"
            self.assertIn(path, paths)
            with self.assertRaises(ValueError):
                proof["validate"](lines, {**paths, path: "modified"}, version)

    def test_bad_results(self):
        for tag, field, value in [
            ("DRIVING PAVED ", 4, "0"), ("DRIVING PAVED ", 6, "1"),
            ("DRIVING HILL ", 5, "1"), ("DRIVING PAD ClubHatch,Arcade,2", 15, "0"),
            ("DRIVING PAD ", 17, "1"), ("CONTROL ", 1, "False"), ("DRIVING SERVICE ", 1, "0"),
            ("DRIVING GRID ", 2, "1"), ("DRIVING OVERLAP ", 6, "0"), ("DRIVING CORNER 1,counter", 13, "0"),
            ("DRIVING CORNER 0,release", 10, "nan"), ("DRIVING CORNER ", 12, "0"),
            ("TRIAL ", 12, "0"), ("TRIAL ", 3, "INVALID"), ("TRIAL ", 9, "nan"),
        ]:
            index = next(i for i, line in enumerate(lines) if line.startswith(tag))
            row = lines[index].split(",")
            row[field] = value
            for replacement in ([], [",".join(row)], [lines[index], lines[index]]):
                with self.subTest(tag=tag, field=field, replacement=replacement), self.assertRaises(ValueError):
                    proof["validate"](lines[:index] + replacement + lines[index+1:], paths, version)


if __name__ == "__main__":
    unittest.main()

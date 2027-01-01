#!/usr/bin/env python3
"""Verify that broken, partial and stale Play Mode reports cannot pass CI."""
import runpy
import sys
import unittest
from pathlib import Path

proof = runpy.run_path(str(Path(__file__).with_name("driving-evidence.py")))
tree = sys.argv.pop(1) if __name__ == "__main__" and len(sys.argv) > 1 and not sys.argv[1].startswith("-") else "HEAD"


class DrivingEvidence(unittest.TestCase):
    paths, version = proof["sources"](tree)
    lines = proof["report_lines"](tree)

    def test_source_change(self):
        for name in ("Handling", "Vehicles13/DrivePedals", "VehicleWheelDrive", "Vehicles13/VehicleTables",
                     "NativeTyreSurface", "VehicleHandlingDrive", "DrivingSafetyCheck", "Burnout20", "Rally21Drive", "Crash8"):
            path = f"Assets/Amherst/{name}.cs"
            self.assertIn(path, self.paths)
            with self.assertRaises(ValueError):
                proof["validate"](self.lines, {**self.paths, path: "modified"}, self.version)

    def test_simulator_source(self):
        path = "scripts/VehicleSim.cs"
        self.assertIn(path, self.paths)
        with self.assertRaises(ValueError):
            proof["validate"](self.lines, {**self.paths, path: "modified"}, self.version)

    def test_bad_results(self):
        lines = self.lines
        tested_rows = set()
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
            replacements = [[",".join(row)]]
            if index not in tested_rows:
                tested_rows.add(index)
                replacements.extend(([], [lines[index], lines[index]]))
            for replacement in replacements:
                with self.subTest(tag=tag, field=field, replacement=replacement), self.assertRaises(ValueError):
                    proof["validate"](lines[:index] + replacement + lines[index+1:], self.paths, self.version)


# Validate once before unittest selects the report corruption examples.
proof["validate"](DrivingEvidence.lines, DrivingEvidence.paths, DrivingEvidence.version)
proof["summary"](DrivingEvidence.lines)


if __name__ == "__main__":
    unittest.main()

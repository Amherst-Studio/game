#!/usr/bin/env python3
"""Run the full lint and its regressions together. Use --pull-request on a merge commit."""
import re
import runpy
import sys
import unittest
from pathlib import Path

lint = runpy.run_path(str(Path(__file__).with_name("check-rules.py")))
pull_request = "--pull-request" in sys.argv
if pull_request:
    sys.argv.remove("--pull-request")
tree = sys.argv.pop(1) if __name__ == "__main__" and len(sys.argv) > 1 and not sys.argv[1].startswith("-") else "HEAD"


class DrivingRules(unittest.TestCase):
    files = {}
    counts = lint["count"](tree, files)

    def flags(self, source):
        code = lint["driving_code"](source)
        return {name for name, (pat, _) in lint["DRIVING"].items() if lint["matches"](name, pat, code)}

    def test_disallowed(self):
        for example, rule in [
            ("chassis.angularVelocity += axis;", "chassisWrite"),
            ("chassis . transform . rotation = q;", "chassisWrite"),
            ("chassis.MovePosition(goal);", "chassisWrite"),
            ("var rb = chassis; rb.linearVelocity = cruise;", "chassisWrite"),
            ("chassis /*extra grip*/ .AddForceAtPosition(force, p);", "chassisForce"),
            ("chassis.AddRelativeTorque(assist);", "chassisForce"),
            ("w.forwardFriction = curve;", "wheelOverride"),
            ("wheel.sidewaysFriction = default;", "wheelDisabled"),
            ("var curve = w.forwardFriction; curve.stiffness = 0.0f;", "wheelDisabled"),
            ("WheelFrictionCurve curve; curve.stiffness *= boost;", "wheelDisabled"),
            ("Drive10Step(gas);", "tyreSolver"),
            ('Valley.Off("nodrive10")', "tyreSolver"),
            ('args.Contains("-NoDrive10")', "tyreSolver"),
            ("void Drive10Assist(float angle) {}", "tyreSolver"),
            ("bool vehicleNative = false;", "tyreSolver"),
            ("var rb = this.chassis; rb.AddTorque(yaw);", "handlingAssist"),
            ("Burnout20Body(turn, u);", "handlingAssist"),
            ("if(held) HeldDrive21(ref drive,ref brake);", "handlingAssist"),
            ("rearGrip *= 1 - vehicleSlide;", "handlingAssist"),
            ("var solver = new Drive10Pacejka();", "tyreSolver"),
        ]:
            with self.subTest(example=example):
                self.assertIn(rule, self.flags(example))

    def test_torn_panel(self):
        self.assertFalse(self.flags("/* WheelFrictionCurve */ link.stiffness=0; links[j]=link;"))

    def test_normal_tuning(self):
        self.assertFalse(self.flags("""
            if (chassis.linearVelocity == Vector3.zero) wheel.brakeTorque = hold;
            wheel.motorTorque = torque; wheel.steerAngle = rack;
            f.stiffness = 0.75f * grip; rb.AddForce(wind);
            // chassis.AddTorque(yaw); Valley.Off("nodrive10")
            Debug.Log("Drive10Step()"); /* f.stiffness=0; */
        """))

    def test_single_authority(self):
        for field in lint["CHANNELS"]:
            for op in ["=", "*=", "+=", "-=", "++"]:
                body = lint["driving_code"](f"tyres[i] /* contact */ .{field} {op} a;")
                self.assertTrue(list(lint["wheel_errors"]("Assets/Amherst/ExtraCheck.cs", body)))
        self.assertFalse(list(lint["wheel_errors"]("Input.cs", "if (wheel.brakeTorque == 0) return;")))
        for extra in ("p1Gas.Sample(1, false);", "p1MenuBrake += .2f;", "p1Turn.Sample(auto, false);"):
            self.assertTrue(list(lint["wheel_errors"]("Assets/RoadCheck.cs", extra)))
        self.assertTrue(list(lint["raised_limits"]({}, {"chassisForce": {"Tuning.cs": 1}})))
        self.assertFalse(list(lint["raised_limits"]({"chassisForce": {"Tuning.cs": 2}}, {})))
        for name, code in [
            ("Handling", "bool opposite = gas * u < -.12f;"),
            (lint["SIMULATOR"], "bool opposite = u * gas < 0;"),
            ("VehicleWheelDrive", "wheel.brakeTorque += hillHold;"),
            ("VehicleWheelDrive", "var rear = 1 - Mathf.Abs(steering);"),
            ("VehicleWheelDrive", "chassis.AddForceAtPosition(assist, point);"),
            ("Handling", "chassis.AddForce(forward * desiredSpeed);"),
            ("VehicleHandlingDrive", "public int stability;"),
            ("Burnout20", "chassis.linearVelocity = creep;"),
            ("Burnout20", "var yaw = chassis.angularVelocity.y;"),
            ("VehicleWheelDrive", "var rb = chassis; rb.angularDamping += 1;"),
            ("VehicleWheelDrive", "chassis.constraints |= RigidbodyConstraints.FreezeRotationY;"),
            ("Drive10", "pedals.Sample(gas,u,0,dt);"),
        ]:
            path = name if name == lint["SIMULATOR"] else "Assets/Amherst/" + name + ".cs"
            with self.subTest(name=name):
                self.assertTrue(list(lint["driving_errors"]({**self.files, path: self.files[path] + lint["driving_code"](code)})))

    def test_contract(self):
        for name, token in [
            ("VehicleWheelDrive", "NativeTyreSurface.Apply"),
            ("VehicleWheelDrive", "GetGroundHit"),
            ("VehicleWheelDrive", "motorTorque"),
            ("VehicleWheelDrive", "VehicleHandling.TryGet"),
            ("VehicleWheelDrive", "ServiceTorque"),
            ("VehicleWheelDrive", "GridHold21"),
            ("VehicleWheelDrive", "Burnout20Brake"),
            ("NativeTyreSurface", "sidewaysFriction"),
            ("Handling", "VehicleWheels"),
            ("VehicleHandlingDrive", "Profile.Simulation"),
            ("ClubWheelDrive", "VehicleHandling.Register"),
            ("Handling", "pedals.Sample"),
            ("Handling", "steerDegrees=limit*steering"),
            ("Handling", "Mathf.Abs(hit.forwardSlip)"),
            ("Handling", "braking=pedals.Brake"),
            ("Rally21Drive", "gridConstraints21.Value"),
            ("Crash8", "grounded<2"),
            ("Handling", "if(pedals.Coasting)torque=0;"),
            (lint["SIMULATOR"], "pedals.Demand"),
            ("Drivetrain", "pedals.Coasting"),
        ]:
            with self.subTest(name=name, token=token):
                key = name if name == lint["SIMULATOR"] else "Assets/Amherst/" + name + ".cs"
                source = re.sub(r"\s+", "", self.files[key])
                self.assertIn(token, source)
                mutated = source.replace(token, "removed")
                self.assertTrue(list(lint["driving_errors"]({**self.files, key: mutated})))


# Validate the actual source even when unittest filters out mutation examples.
if lint["check"](tree, DrivingRules.counts, DrivingRules.files, pull_request=pull_request):
    raise SystemExit(1)


if __name__ == "__main__":
    unittest.main()

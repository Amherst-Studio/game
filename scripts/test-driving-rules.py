#!/usr/bin/env python3
"""Exercise the PR lint on regressions and ordinary tuning, without opening Unity."""
import re
import runpy
import sys
import unittest
from pathlib import Path

lint = runpy.run_path(str(Path(__file__).with_name("check-rules.py")))
files = {}
lint["count"](sys.argv.pop(1) if len(sys.argv) > 1 else "HEAD", files)


class DrivingRules(unittest.TestCase):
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
            // chassis.AddTorque(yaw);
            Debug.Log("Drive10Step()"); /* f.stiffness=0; */
        """))

    def test_contract(self):
        self.assertEqual([], list(lint["driving_errors"](files)))
        for name, token in [
            ("VehicleWheelDrive", "NativeTyreSurface.Apply"),
            ("VehicleWheelDrive", "GetGroundHit"),
            ("VehicleWheelDrive", "motorTorque"),
            ("VehicleWheelDrive", "vehicleNative=registered"),
            ("NativeTyreSurface", "sidewaysFriction"),
            ("Handling", "if(vehicleNative)VehicleWheels"),
            ("VehicleHandlingDrive", "Profile.Simulation"),
            ("ClubWheelDrive", "VehicleHandling.Register"),
        ]:
            with self.subTest(name=name, token=token):
                key = "Assets/Amherst/" + name + ".cs"
                source = re.sub(r"\s+", "", files[key])
                self.assertIn(token, source)
                mutated = source.replace(token, "removed")
                self.assertTrue(list(lint["driving_errors"]({**files, key: mutated})))


if __name__ == "__main__":
    unittest.main()

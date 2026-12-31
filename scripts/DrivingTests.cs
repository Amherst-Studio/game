using System;
using Amherst;

static class DrivingTests
{
    static int count;
    static void Require(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        count++;
    }

    static void Main()
    {
        const float dt = .01f;
        foreach (int sign in new[] { 1, -1 })
        foreach (float amount in new[] { .1f, .5f, 1f })
        {
            float axis = amount * sign;
            foreach (float roll in new[] { 0, .12f, .123f, .49f, .5f })
            {
                var launch = new DrivePedals();
                launch.Sample(axis, -sign * roll, 0, dt);
                Require(!launch.Service && launch.Brake == 0 && !launch.Coasting, "brake on launch");
                launch.Sample(axis, -sign * 2, 0, dt);
                Require(launch.Brake == 0, "gravity rearmed a held throttle");
            }

            var pedals = new DrivePedals();
            pedals.Sample(axis, -sign * 12, 0, dt);
            Require(pedals.Service && pedals.Brake == amount, "wrong-way brake");
            Require(pedals.Demand(12, 1000, true, 200) == amount * 1000, "analog pressure");
            Require(pedals.Demand(12, 1000, false, 200) == 1000, "digital pressure");
            for (int i = 0; i < 90; i++) pedals.Sample(axis, -sign * 2, 0, dt);
            Require(pedals.Service, "reverse engaged while moving");
            pedals.Sample(axis, 0, 0, dt);
            Require(!pedals.Service && pedals.Brake > 0, "no shift pause");
            for (int i = 0; i < 23; i++) pedals.Sample(axis, 0, 0, dt);
            Require(pedals.Brake == 0 && !pedals.Coasting, "stuck brake after stop");
            pedals.Sample(-axis, sign * 4, 0, dt);
            pedals.Sample(axis, sign * 3, 0, dt);
            Require(pedals.Brake == 0, "resuming travel retained the old brake");
            pedals.Sample(-axis, sign * 4, 0, dt);
            pedals.Sample(0, sign * 3, 0, dt);
            Require(pedals.Brake == 0 && pedals.Coasting, "release during shift");
            pedals.Sample(0, sign * 3, .75f, dt);
            Require(pedals.Service && !pedals.Coasting && pedals.Demand(3, 1000, true, 200) == 750,
                    "menu brake became engine braking");
            pedals.Sample(0, 0, 0, dt);
            Require(!pedals.Service && pedals.Demand(0, 1000, false, 200) == 200, "standstill hold");
        }
        var sim = new VehicleSim(VehicleTables.Hatchback, new FlatGround());
        foreach (int sign in new[] { 1, -1 })
        {
            sim.Push(-sign * .13f);
            sim.Step(sign, 0, false);
            Require(!sim.Drive.Braking, "sim braked during rollback");
            sim.Push(-sign * 8);
            sim.Step(sign, 0, false);
            Require(sim.Drive.Braking, "sim missed reversal");
            sim.Push(0);
            sim.Step(sign, 0, false);
            Require(!sim.Drive.Braking, "reset retained old pedal state");
            sim.Step(sign, 0, true);
            Require(sim.Drive.Braking, "handbrake lost priority");
        }
        Console.WriteLine($"Driving pedal checks passed: {count}");
    }
}

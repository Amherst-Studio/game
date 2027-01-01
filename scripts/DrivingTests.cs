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

    static void StreetRaces()
    {
        const float mph = .44704f;
        for (int slot = 0; slot < 3; slot++)
        {
            float top = StreetRaceRules.RivalTarget(slot, false, false);
            float night = StreetRaceRules.RivalTarget(slot, true, false, 25);
            float pleasant = StreetRaceRules.RivalTarget(slot, false, false, 35);
            Require(Math.Abs(night / mph - (40 + 2 * slot)) < .001f, "Night Lantern road pace");
            Require(night > 25 * mph * 1.05f, "old 26.25 mph bottleneck");
            Require(pleasant > 16f + 1.1f * slot && pleasant <= top, "Pleasant Street pace");
            Require(StreetRaceRules.RivalTarget(slot, false, false, 65) == top, "road cannot raise top speed");
            Require(StreetRaceRules.RivalTarget(slot, true, false) < top, "night margin");
            Require(StreetRaceRules.RivalTarget(slot, false, true) > top, "Russell Street dash");
        }

        var race = new StreetRaceRules.Recovery();
        Require(!race.Wrecked(5, 100, 0, false) && !race.Pending, "clean running");
        Require(!race.Wrecked(6, 139, 7.5f, false) && race.Pending, "Night Lantern contact");
        Require(!race.Wrecked(7, 137, 0, false) && race.Pending, "backing up is not recovery");
        Require(race.MetresLeft(137) == 10 && race.SecondsLeft(7) == 2, "recovery cue follows progress");
        Require(race.MetresLeft(149) == 0 && race.SecondsLeft(10) == 0, "no negative cue");
        Require(!race.Wrecked(9, 147, 0, false) && !race.Pending, "recover at deadline");
        Require(!race.Wrecked(14, 165, 0, false), "old timeout after recovery");
        Require(race.Wrecked(15, 180, 5.9f, false), "second impact after recovery");
        race = default;
        Require(!race.Wrecked(1, 50, 11.5f, false), "fresh start");
        Require(race.Wrecked(4, 57.9f, 0, false), "insufficient progress");
        race = default;
        race.Wrecked(1, 0, 6, false);
        Require(race.Wrecked(4.1f, 9, 0, false), "late progress");
        race = default;
        race.Wrecked(1, 0, 6, false);
        Require(race.Wrecked(2, 2, 6, false), "second hit cannot extend clock");
        race = default;
        Require(race.Wrecked(2, 0, 12, false), "severe impact");
        Require(race.Wrecked(2, 0, 0, true), "disabled car");
        race.Wrecked(3, 0, 6, false);
        Require(race.Wrecked(4, 9, 0, true), "wreck during recovery");
    }

    static void PinnedCars()
    {
        var car = new StreetRaceRules.PinnedCar();
        Require(!car.Stuck(60, 0, 0, false, true), "no contact");
        Require(!car.Stuck(61, 0, 0, true, true), "initial hit");
        Require(!car.Stuck(72, 1, 0, true, true), "second scrape");
        Require(car.Stuck(73, 1, 0, false, true), "still pinned after twelve seconds");
        Require(!car.Stuck(74, 1, 0, false, false), "released gas");
        Require(!car.Stuck(90, 1, 0, false, false), "waiting");
        Require(!car.Stuck(91, 1, 0, false, true), "fresh attempt");
        Require(!car.Stuck(92, 1, 3, false, true), "escaped");
        Require(!car.Stuck(120, 1, 3, false, true), "old contact cannot end race");

        car = default;
        Require(!car.Stuck(36.3f, -62.81f, -1088.13f, true, true), "Pleasant 5 traffic hit");
        Require(!car.Stuck(40, -65.5f, -1096.74f, false, true), "still rolling");
        Require(!car.Stuck(57, -65.94f, -1103.45f, false, true), "contact too old for a new stall");
        Require(!car.Stuck(72, -65.78f, -1104, false, true), "unrelated stop");

        car = default;
        Require(!car.Stuck(1, 0, 0, true, true), "touch");
        Require(!car.Stuck(3, 26, 0, false, true), "drove clear");
        Require(!car.Stuck(16, 26, 0, false, true), "distant stop");
        car = default;
        Require(!car.Stuck(36.3f, -62.81f, -1088.13f, true, true), "initial scrape");
        Require(!car.Stuck(46, -66, -1103, false, true), "delayed jam");
        Require(car.Stuck(58, -65.8f, -1104, false, true), "pinned beyond impact point");
        Require(!car.Stuck(59, -65, -1107, false, true), "free after jam");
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
        count = 0;
        StreetRaces();
        Console.WriteLine($"Street race checks passed: {count}");
        count = 0;
        PinnedCars();
        Console.WriteLine($"Pinned car checks passed: {count}");
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using NightCourier.Core;
using NUnit.Framework;

namespace NightCourier.Core.Tests
{
    /// <summary>
    /// dotnet only: Unity's Mono doesn't report per-thread allocations. The frame-time numbers that matter
    /// come from the phone; this guards the "0 B of garbage per frame" rule and logs a desktop baseline.
    /// </summary>
    public class SwarmBudgetTests
    {
        private const float Dt = 1f / 120f;

        /// <summary>The shipped waves from the start to a minute past the boss: every enemy kind and event.</summary>
        [TestCase(MapKind.MarketStreet)]
        [TestCase(MapKind.HarborRing)]
        public void AWholeShiftAllocatesNothing(MapKind map)
        {
            var t = RideTuning.Default();
            t.map = map;
            t.maxHp = 1e9f;
            var ride = new Ride(t, 9);
            var events = new List<RideEvent>(4096);
            long allocated = 0;
            float firstAt = -1f;

            int steps = (int)((t.shiftSeconds + 60f) / Dt);
            for (int i = 0; i < steps && !ride.Over; i++)
            {
                var stick = RideBot.Steer(ride);
                long before = GC.GetAllocatedBytesForCurrentThread();
                events.Clear();
                ride.Step(Dt, stick, events);
                while (ride.PendingLevelUps > 0)
                {
                    ride.Choose(0);
                }

                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (i >= 120 && bytes > 0) // the first second warms up, as below
                {
                    allocated += bytes;
                    firstAt = firstAt < 0f ? ride.Time : firstAt;
                }
            }

            Assert.That(ride.Time, Is.GreaterThan(t.shiftSeconds), "the ride reached the boss");
            Assert.That(allocated, Is.EqualTo(0), $"first allocation at {firstAt:0.0} s");
        }

        [TestCase(100)]
        [TestCase(300)]
        [TestCase(500)]
        public void SteppingTheRideAllocatesNothing(int drones)
        {
            var t = RideTuning.Default();
            t.waves = WaveDirector.Flat(drones);
            t.maxHp = 1e9f;
            var ride = new Ride(t, 9);
            var events = new List<RideEvent>(1024); // roomy: a bell can kill dozens in one step
            var stick = new Vector2(0.3f, 1f);

            for (int i = 0; i < 120; i++)
            {
                events.Clear();
                ride.Step(Dt, stick, events);
                while (ride.PendingLevelUps > 0)
                {
                    ride.Choose(0);
                }
            }

            var clock = new Stopwatch(); // allocated before the count starts
            long before = GC.GetAllocatedBytesForCurrentThread();
            clock.Start();
            const int steps = 1200;
            for (int i = 0; i < steps; i++)
            {
                events.Clear();
                ride.Step(Dt, stick, events);
                while (ride.PendingLevelUps > 0)
                {
                    ride.Choose(0); // level-ups roll cards into preallocated buffers: still nothing allocated
                }
            }

            clock.Stop();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            TestContext.WriteLine($"{drones} drones: {clock.Elapsed.TotalMilliseconds * 1000.0 / steps:0.0} µs per step, {allocated} B allocated");
            Assert.That(ride.Swarm.Count, Is.EqualTo(drones));
            Assert.That(allocated, Is.EqualTo(0));
        }
    }
}

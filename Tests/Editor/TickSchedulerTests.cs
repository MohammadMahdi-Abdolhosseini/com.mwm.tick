using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Mwm.Tick.Tests
{
    public sealed class TickSchedulerTests
    {
        private const float FixedStep = 0.02f;

        [Test]
        public void ExhaustedBudgetDefersOnlyDeferrableWorkAndAccumulatesDelta()
        {
            var scheduler = new TickScheduler(FixedStep);
            var deferredDeltas = new List<float>();
            var criticalDeltas = new List<float>();
            scheduler.Register(new Tickable(deferredDeltas.Add), 0, TickPriority.Deferrable);
            scheduler.Register(new Tickable(criticalDeltas.Add), 40, TickPriority.Critical);

            scheduler.Advance(FixedStep, () => false);
            scheduler.Advance(FixedStep, () => false);
            Assert.IsEmpty(deferredDeltas);
            Assert.AreEqual(1, criticalDeltas.Count);
            Assert.AreEqual(0.04f, criticalDeltas[0], 1e-6f);

            scheduler.Advance(FixedStep, () => true);
            Assert.AreEqual(1, deferredDeltas.Count);
            Assert.AreEqual(0.06f, deferredDeltas[0], 1e-6f);
        }

        [Test]
        public void ZeroIntervalDeferrableWorkRespectsTheBudgetWithoutConsumingTheIntervalCap()
        {
            var scheduler = new TickScheduler(FixedStep) { MaxIntervalCallbacksPerStep = 1 };
            int zeroIntervalCalls = 0;
            int intervalCalls = 0;
            scheduler.Register(new Tickable(_ => zeroIntervalCalls++), 0, TickPriority.Deferrable);
            scheduler.Register(new Tickable(_ => intervalCalls++), 1, TickPriority.Deferrable);

            scheduler.Advance(FixedStep, () => true);

            Assert.AreEqual(1, zeroIntervalCalls);
            Assert.AreEqual(1, intervalCalls);
            Assert.AreEqual(1, scheduler.LastStepIntervalCallbackAttempts);
        }

        [Test]
        public void EqualIntervalsSpreadAcrossTheFirstPeriod()
        {
            var scheduler = new TickScheduler(FixedStep);
            var callbacksPerStep = new int[10];
            int step = 0;
            for (int i = 0; i < 10; i++)
                scheduler.Register(new Tickable(_ => callbacksPerStep[step]++), 100);

            for (; step < callbacksPerStep.Length; step++)
                scheduler.Advance(FixedStep);

            CollectionAssert.AreEqual(new[] { 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 }, callbacksPerStep);
        }

        [Test]
        public void EqualIntervalsStaySpreadWhenRegisteredOnSuccessiveSteps()
        {
            var scheduler = new TickScheduler(FixedStep);
            var callbacksPerStep = new int[6];
            int step = 0;
            for (; step < 4; step++)
            {
                scheduler.Register(new Tickable(_ => callbacksPerStep[step]++), 40);
                scheduler.Advance(FixedStep);
            }

            for (; step < callbacksPerStep.Length; step++)
                scheduler.Advance(FixedStep);

            CollectionAssert.AreEqual(new[] { 1, 1, 2, 2, 2, 2 }, callbacksPerStep);
        }

        [Test]
        public void FractionalStepIntervalsKeepTheirLongTermCadence()
        {
            var scheduler = new TickScheduler(FixedStep);
            var runSteps = new List<int>();
            int step = 0;
            scheduler.Register(new Tickable(_ => runSteps.Add(step)), 50, stagger: false);

            for (step = 1; step <= 12; step++)
                scheduler.Advance(FixedStep);

            CollectionAssert.AreEqual(new[] { 3, 5, 8, 10 }, runSteps);
        }

        [Test]
        public void CapDefersScheduledWorkAndPreservesElapsedTime()
        {
            var scheduler = new TickScheduler(FixedStep) { MaxIntervalCallbacksPerStep = 1 };
            var scheduledDeltas = new List<float>();
            int fixedCalls = 0;
            scheduler.Register(new Tickable(_ => fixedCalls++));
            scheduler.Register(new Tickable(scheduledDeltas.Add), 40, stagger: false);
            scheduler.Register(new Tickable(scheduledDeltas.Add), 40, stagger: false);

            scheduler.Advance(FixedStep);
            scheduler.Advance(FixedStep);
            Assert.IsTrue(scheduler.HasIntervalBacklog);
            scheduler.Advance(FixedStep);

            Assert.IsFalse(scheduler.HasIntervalBacklog);
            Assert.AreEqual(3, fixedCalls);
            Assert.AreEqual(2, scheduledDeltas.Count);
            Assert.AreEqual(0.04f, scheduledDeltas[0], 1e-6f);
            Assert.AreEqual(0.06f, scheduledDeltas[1], 1e-6f);
        }

        [Test]
        public void SustainedOverloadLetsOldestWorkRunWithoutCatchUpBursts()
        {
            var scheduler = new TickScheduler(FixedStep) { MaxIntervalCallbacksPerStep = 1 };
            var calls = new List<int>();
            scheduler.Register(new Tickable(_ => calls.Add(1)), 1);
            scheduler.Register(new Tickable(_ => calls.Add(2)), 1);
            scheduler.Register(new Tickable(_ => calls.Add(3)), 1);

            for (int i = 0; i < 6; i++)
                scheduler.Advance(FixedStep);

            CollectionAssert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, calls);
        }

        [Test]
        public void SubStepIntervalsRunAtMostOncePerFixedStep()
        {
            var scheduler = new TickScheduler(FixedStep);
            var deltas = new List<float>();
            scheduler.Register(new Tickable(deltas.Add), 5);

            scheduler.Advance(FixedStep);
            scheduler.Advance(0.01);
            scheduler.Advance(0.01);
            scheduler.Advance(0.01);

            Assert.AreEqual(4, deltas.Count);
            Assert.AreEqual(0.02f, deltas[0], 1e-6f);
            Assert.AreEqual(0.01f, deltas[1], 1e-6f);
            Assert.AreEqual(0.01f, deltas[2], 1e-6f);
        }

        [Test]
        public void RegistrationDuringDispatchStartsOnALaterStep()
        {
            var scheduler = new TickScheduler(FixedStep);
            var calls = new List<string>();
            var removed = new Tickable(_ => calls.Add("removed"));
            var added = new Tickable(_ => calls.Add("added"));
            Tickable mutator = null;
            mutator = new Tickable(_ =>
            {
                calls.Add("mutator");
                scheduler.Unregister(removed);
                scheduler.Unregister(mutator);
                scheduler.Register(added, 1);
            });
            scheduler.Register(mutator, 1);
            scheduler.Register(removed, 1);

            scheduler.Advance(FixedStep);
            CollectionAssert.AreEqual(new[] { "mutator" }, calls);
            scheduler.Advance(FixedStep);
            CollectionAssert.AreEqual(new[] { "mutator", "added" }, calls);
        }

        [Test]
        public void InactiveWorkDoesNotConsumeTheCallbackCap()
        {
            var scheduler = new TickScheduler(FixedStep) { MaxIntervalCallbacksPerStep = 1 };
            int calls = 0;
            scheduler.Register(new Tickable(_ => Assert.Fail()) { IsActive = false }, 1);
            scheduler.Register(new Tickable(_ => calls++), 1);

            scheduler.Advance(FixedStep);

            Assert.AreEqual(1, calls);
            Assert.AreEqual(1, scheduler.RegisteredCount);
        }

        [Test]
        public void CallbackErrorHandlerLetsOtherDueWorkRun()
        {
            var errors = new List<Exception>();
            var scheduler = new TickScheduler(FixedStep, errors.Add);
            int calls = 0;
            scheduler.Register(new Tickable(_ => throw new InvalidOperationException()), 1);
            scheduler.Register(new Tickable(_ => calls++), 1);

            scheduler.Advance(FixedStep);

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(2, scheduler.LastStepIntervalCallbackAttempts);
        }

        [Test]
        public void UnsupportedStepIsRejectedBeforeChangingTheSchedule()
        {
            var scheduler = new TickScheduler(FixedStep);
            int calls = 0;
            scheduler.Register(new Tickable(_ => calls++), 40, stagger: false);

            Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.Advance(double.MaxValue));
            scheduler.Advance(FixedStep);

            Assert.AreEqual(0, calls);
        }

        private sealed class Tickable : ITickable
        {
            private readonly Action<float> _onTick;

            public Tickable(Action<float> onTick) => _onTick = onTick;
            public bool IsActive { get; set; } = true;
            public void Tick(float deltaTime) => _onTick(deltaTime);
        }
    }
}

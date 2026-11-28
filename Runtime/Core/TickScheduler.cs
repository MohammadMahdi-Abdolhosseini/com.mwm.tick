using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Mwm.Tick
{
    /// <summary>Dispatches callbacks on a simulation thread from explicitly supplied fixed steps.</summary>
    public sealed partial class TickScheduler
    {
        private const double StepTolerance = 1e-6;
        private const double DoubleRelativePrecision = 2.220446049250313e-16;

        private readonly Dictionary<ITickable, Entry> _entries = new Dictionary<ITickable, Entry>(new TickableComparer());
        private readonly Dictionary<double, PhaseGroup> _phaseGroups = new Dictionary<double, PhaseGroup>();
        private readonly Queue<Entry> _fixedEntries = new Queue<Entry>();
        private readonly DueQueue _dueEntries = new DueQueue();
        private readonly Action<Exception> _onCallbackException;
        private double _elapsed;
        private double _fixedStep;
        private double _dueThrough;
        private double _firstFutureDeadline;
        private long _stepIndex;
        private long _nextOrder;
        private int _maxIntervalCallbacksPerStep;
        private bool _advancing;

        public TickScheduler(double fixedStepSeconds, Action<Exception> onCallbackException = null)
        {
            ValidateFixedStep(fixedStepSeconds);
            _fixedStep = fixedStepSeconds;
            _onCallbackException = onCallbackException;
        }

        /// <summary>Limits callback attempts per step for positive intervals. Zero allows all due work.</summary>
        public int MaxIntervalCallbacksPerStep
        {
            get => _maxIntervalCallbacksPerStep;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value));

                _maxIntervalCallbacksPerStep = value;
            }
        }

        public int RegisteredCount => _entries.Count;

        /// <summary>Counts interval callbacks started on the last step, including those that threw.</summary>
        public int LastStepIntervalCallbackAttempts { get; private set; }

        /// <summary>Indicates whether any interval callbacks are due and still waiting.</summary>
        public bool HasIntervalBacklog => _dueEntries.Count > 0 && _dueEntries.First.Due <= _dueThrough;

        /// <summary>Registers an every-step callback outside the scheduled callback cap.</summary>
        public bool Register(ITickable tickable) => Register(tickable, 0);

        /// <summary>
        /// Registers an interval in milliseconds. Staggering spreads equal intervals across their first period.
        /// Zero selects every-step dispatch. Duplicate registrations preserve the existing schedule.
        /// </summary>
        public bool Register(ITickable tickable, double intervalMilliseconds, bool stagger = true)
        {
            if (tickable == null)
                throw new ArgumentNullException(nameof(tickable));
            if (double.IsNaN(intervalMilliseconds) || double.IsInfinity(intervalMilliseconds) || intervalMilliseconds < 0)
                throw new ArgumentOutOfRangeException(nameof(intervalMilliseconds));
            if (_entries.ContainsKey(tickable))
                return false;

            double intervalSeconds = intervalMilliseconds == 0 ? 0 : Math.Max(intervalMilliseconds / 1000, double.Epsilon);
            var entry = new Entry(tickable, intervalSeconds, _elapsed, _nextOrder++);
            _entries.Add(tickable, entry);
            if (intervalMilliseconds == 0)
            {
                _fixedEntries.Enqueue(entry);
                return true;
            }

            double delay = entry.Interval;
            if (stagger)
            {
                if (!_phaseGroups.TryGetValue(entry.Interval, out var group))
                {
                    group = new PhaseGroup(_stepIndex);
                    _phaseGroups.Add(entry.Interval, group);
                }

                entry.PhaseGroup = group;
                group.Count++;
                // The tolerance accommodates the float representation of Unity's fixed step.
                var slots = (long)Math.Min(int.MaxValue, Math.Max(1, Math.Floor(delay / _fixedStep + StepTolerance)));
                long currentSlot = (_stepIndex - group.StartStep) % slots;
                long nextSlot = ++group.NextSlot % slots;
                long stepsUntilNextSlot = nextSlot - currentSlot;
                if (stepsUntilNextSlot <= 0)
                    stepsUntilNextSlot += slots;

                delay = stepsUntilNextSlot * _fixedStep;
            }

            entry.Due = Math.Max(_elapsed + delay, _firstFutureDeadline);
            _dueEntries.Add(entry);
            return true;
        }

        public bool Unregister(ITickable tickable)
        {
            if (tickable == null || !_entries.TryGetValue(tickable, out var entry))
                return false;

            _entries.Remove(tickable);
            entry.Registered = false;
            if (entry.HeapIndex >= 0)
                _dueEntries.Remove(entry);
            if (entry.PhaseGroup != null && --entry.PhaseGroup.Count == 0)
                _phaseGroups.Remove(entry.Interval);

            return true;
        }

        /// <summary>Advances game time and runs the work eligible for this fixed step.</summary>
        public void Advance(double fixedStepSeconds)
        {
            ValidateFixedStep(fixedStepSeconds);
            if (_advancing)
                throw new InvalidOperationException("A tick callback cannot advance the scheduler.");

            double nextTime = _elapsed + fixedStepSeconds;
            if (nextTime <= _elapsed || nextTime > float.MaxValue)
                throw new InvalidOperationException("The fixed step cannot advance simulation time within the supported range.");

            _advancing = true;
            _fixedStep = fixedStepSeconds;
            _elapsed = nextTime;
            _stepIndex++;
            double tolerance = Math.Max(fixedStepSeconds * StepTolerance, _elapsed * DoubleRelativePrecision);
            _dueThrough = _elapsed + tolerance;
            _firstFutureDeadline = _dueThrough + tolerance;
            LastStepIntervalCallbackAttempts = 0;
            int cap = _maxIntervalCallbacksPerStep;
            try
            {
                int fixedCount = _fixedEntries.Count;
                for (int i = 0; i < fixedCount; i++)
                {
                    var entry = _fixedEntries.Dequeue();
                    if (!entry.Registered)
                        continue;

                    _fixedEntries.Enqueue(entry);
                    Dispatch(entry, scheduled: false);
                }

                while ((cap == 0 || LastStepIntervalCallbackAttempts < cap) && HasIntervalBacklog)
                {
                    var entry = _dueEntries.First;
                    _dueEntries.Remove(entry);
                    try
                    {
                        Dispatch(entry, scheduled: true);
                    }
                    finally
                    {
                        if (entry.Registered)
                        {
                            // Keep fractional cadence. If overdue by a whole period, resume from now.
                            double nextDue = entry.Due + entry.Interval;
                            if (nextDue <= _dueThrough)
                                nextDue = Math.Max(_elapsed + entry.Interval, _firstFutureDeadline);

                            entry.Due = nextDue;
                            _dueEntries.Add(entry);
                        }
                    }
                }
            }
            finally
            {
                _advancing = false;
            }
        }

        private void Dispatch(Entry entry, bool scheduled)
        {
            try
            {
                if (!entry.Tickable.IsActive)
                {
                    if (entry.Registered)
                        Unregister(entry.Tickable);

                    return;
                }
            }
            catch (Exception exception) when (_onCallbackException != null)
            {
                if (entry.Registered)
                    Unregister(entry.Tickable);

                _onCallbackException(exception);
                return;
            }

            if (!entry.Registered)
                return;

            var deltaTime = (float)(_elapsed - entry.LastRun);
            entry.LastRun = _elapsed;
            if (scheduled)
                LastStepIntervalCallbackAttempts++;

            try
            {
                entry.Tickable.Tick(deltaTime);
            }
            catch (Exception exception) when (_onCallbackException != null)
            {
                _onCallbackException(exception);
            }
        }

        private static void ValidateFixedStep(double fixedStepSeconds)
        {
            if (double.IsNaN(fixedStepSeconds) || (float)fixedStepSeconds <= 0 || fixedStepSeconds > float.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(fixedStepSeconds));
        }

        private sealed class TickableComparer : IEqualityComparer<ITickable>
        {
            public bool Equals(ITickable x, ITickable y) => ReferenceEquals(x, y);
            public int GetHashCode(ITickable obj) => RuntimeHelpers.GetHashCode(obj);
        }

        private sealed class PhaseGroup
        {
            public readonly long StartStep;
            public long NextSlot;
            public int Count;

            public PhaseGroup(long startStep) => StartStep = startStep;
        }

        private sealed class Entry
        {
            public readonly ITickable Tickable;
            public readonly double Interval;
            public readonly long Order;
            public PhaseGroup PhaseGroup;
            public double Due;
            public double LastRun;
            public int HeapIndex = -1;
            public bool Registered = true;

            public Entry(ITickable tickable, double interval, double registeredAt, long order)
            {
                Tickable = tickable;
                Interval = interval;
                LastRun = registeredAt;
                Order = order;
            }
        }
    }
}

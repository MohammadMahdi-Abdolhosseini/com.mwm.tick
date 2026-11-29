using System;
using UnityEngine;
using UnityEngine.Serialization;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Mwm.Tick
{
    /// <summary>Drives a scene-owned scheduler from Unity's FixedUpdate.</summary>
    [DisallowMultipleComponent]
    public sealed class FixedTickDriver : MonoBehaviour
    {
        private const float DefaultTargetFramesPerSecond = 50f;
        private const float DefaultMaximumBudgetMilliseconds = 2f;
        private const float DefaultMinimumBudgetMilliseconds = 0.25f;
        private const float FrameTimeSmoothing = 0.15f;
        private const double MillisecondsPerSecond = 1000d;

        [SerializeField, Min(1)]
        private float _targetFramesPerSecond = DefaultTargetFramesPerSecond;

        [SerializeField, Min(0)]
        private float _maximumBudgetMilliseconds = DefaultMaximumBudgetMilliseconds;

        [SerializeField, Min(0)]
        private float _minimumBudgetMilliseconds = DefaultMinimumBudgetMilliseconds;

        [SerializeField, Min(0)]
        [FormerlySerializedAs("_maxScheduledCallbacksPerStep")]
        [Tooltip("Maximum callbacks registered with a positive interval per fixed step. Zero allows all due work.")]
        private int _maxIntervalCallbacksPerStep;

        private TickScheduler _scheduler;
        private Func<bool> _canRunDeferrable;
        private int _budgetFrame = -1;
        private long _stepStart;
        private long _spentFrameTicks;
        private double _allowedFrameTicks;
        private float _smoothedFrameSeconds;
        private bool _madeProgress;

        public TickScheduler Scheduler => _scheduler ??= new TickScheduler(Time.fixedDeltaTime, Debug.LogException)
        {
            MaxIntervalCallbacksPerStep = Mathf.Max(0, _maxIntervalCallbacksPerStep)
        };

        public int MaxIntervalCallbacksPerStep
        {
            get => Scheduler.MaxIntervalCallbacksPerStep;
            set
            {
                Scheduler.MaxIntervalCallbacksPerStep = value;
                _maxIntervalCallbacksPerStep = value;
            }
        }

        public void ConfigureFrameBudget(float targetFramesPerSecond, float maximumMilliseconds, float minimumMilliseconds)
        {
            if (float.IsNaN(targetFramesPerSecond) || float.IsInfinity(targetFramesPerSecond) || targetFramesPerSecond < 1f)
                throw new ArgumentOutOfRangeException(nameof(targetFramesPerSecond));
            if (float.IsNaN(maximumMilliseconds) || float.IsInfinity(maximumMilliseconds) || maximumMilliseconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(maximumMilliseconds));
            if (float.IsNaN(minimumMilliseconds) || minimumMilliseconds < 0f || minimumMilliseconds > maximumMilliseconds)
                throw new ArgumentOutOfRangeException(nameof(minimumMilliseconds));

            _targetFramesPerSecond = targetFramesPerSecond;
            _maximumBudgetMilliseconds = maximumMilliseconds;
            _minimumBudgetMilliseconds = minimumMilliseconds;
        }

        private void OnEnable() => _budgetFrame = -1;

        private void Update()
        {
            float frameSeconds = Time.unscaledDeltaTime;
            if (frameSeconds > 0)
                _smoothedFrameSeconds = _smoothedFrameSeconds > 0
                    ? Mathf.Lerp(_smoothedFrameSeconds, frameSeconds, FrameTimeSmoothing)
                    : frameSeconds;
        }

        private void FixedUpdate()
        {
            int frame = Time.frameCount;
            if (_budgetFrame != frame)
            {
                _budgetFrame = frame;
                _spentFrameTicks = 0;
                _madeProgress = false;
                float target = Mathf.Max(1f, _targetFramesPerSecond);
                float pressure = Mathf.Clamp01(_smoothedFrameSeconds * target - 1f);
                float max = Mathf.Max(0f, _maximumBudgetMilliseconds);
                float min = Mathf.Clamp(_minimumBudgetMilliseconds, 0f, max);
                _allowedFrameTicks = Mathf.Lerp(max, min, pressure) * (Stopwatch.Frequency / MillisecondsPerSecond);
            }

            _canRunDeferrable ??= CanRunDeferrable;
            _stepStart = Stopwatch.GetTimestamp();
            try
            {
                Scheduler.Advance(Time.fixedDeltaTime, _canRunDeferrable);
            }
            finally
            {
                _spentFrameTicks += Stopwatch.GetTimestamp() - _stepStart;
            }
        }

        private bool CanRunDeferrable()
        {
            // Give the oldest due registration one attempt even when critical work spent the budget.
            if (!_madeProgress)
            {
                _madeProgress = true;
                return true;
            }

            return _spentFrameTicks + (Stopwatch.GetTimestamp() - _stepStart) < _allowedFrameTicks;
        }
    }
}

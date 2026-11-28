using UnityEngine;
using UnityEngine.Serialization;

namespace Mwm.Tick
{
    /// <summary>Drives a scene-owned scheduler from Unity's FixedUpdate.</summary>
    [DisallowMultipleComponent]
    public sealed class FixedTickDriver : MonoBehaviour
    {
        [SerializeField, Min(0)]
        [FormerlySerializedAs("_maxScheduledCallbacksPerStep")]
        [Tooltip("Maximum callbacks registered with a positive interval per fixed step. Zero allows all due work.")]
        private int _maxIntervalCallbacksPerStep;

        private TickScheduler _scheduler;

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

        private void FixedUpdate() => Scheduler.Advance(Time.fixedDeltaTime);
    }
}

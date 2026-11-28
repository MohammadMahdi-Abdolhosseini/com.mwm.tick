using UnityEngine;

namespace Mwm.Tick
{
    /// <summary>Drives a scene-owned scheduler from Unity's FixedUpdate.</summary>
    [DisallowMultipleComponent]
    public sealed class FixedTickDriver : MonoBehaviour
    {
        [SerializeField, Min(0)]
        [Tooltip("Maximum millisecond-scheduled callbacks per fixed step. Zero allows all due work.")]
        private int _maxScheduledCallbacksPerStep;

        private TickScheduler _scheduler;

        public TickScheduler Scheduler => _scheduler ??= new TickScheduler(Time.fixedDeltaTime, Debug.LogException)
        {
            MaxScheduledCallbacksPerStep = Mathf.Max(0, _maxScheduledCallbacksPerStep)
        };

        public int MaxScheduledCallbacksPerStep
        {
            get => Scheduler.MaxScheduledCallbacksPerStep;
            set
            {
                Scheduler.MaxScheduledCallbacksPerStep = value;
                _maxScheduledCallbacksPerStep = value;
            }
        }

        private void FixedUpdate() => Scheduler.Advance(Time.fixedDeltaTime);
    }
}

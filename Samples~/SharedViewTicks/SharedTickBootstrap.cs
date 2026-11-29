using UnityEngine;

namespace Mwm.Tick.Samples
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FixedTickDriver))]
    public sealed class SharedTickBootstrap : MonoBehaviour
    {
        private TickScheduler _ownedScheduler;

        private void Awake()
        {
            var driver = GetComponent<FixedTickDriver>();
            if (transform.parent != null || !driver.enabled)
            {
                Debug.LogError("SharedTickBootstrap requires a root GameObject and an enabled FixedTickDriver.", this);
                return;
            }

            var scheduler = driver.Scheduler;
            if (!ViewTicks.TryBind(scheduler))
            {
                driver.enabled = false;
                Debug.LogError("ViewTicks already has a bootstrap. Add it once in the startup scene.", this);
                return;
            }

            _ownedScheduler = scheduler;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_ownedScheduler != null)
                ViewTicks.Unbind(_ownedScheduler);
        }
    }
}

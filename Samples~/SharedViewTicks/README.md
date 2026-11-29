# Shared View Ticks

1. Add `SharedTickBootstrap` to an active root GameObject in the startup scene. Unity adds the required `FixedTickDriver` to the same object.
2. Configure **Max Interval Callbacks Per Step** on the driver. The bootstrap keeps this GameObject across scene loads.
3. Register views from `OnEnable` and unregister them from `OnDisable`. If the view uses an assembly definition, reference `Mwm.Tick` and `Mwm.Tick.Samples.SharedViewTicks`. After importing, you can put these sample scripts in your game's namespace and assembly.

```csharp
using Mwm.Tick;
using Mwm.Tick.Samples;
using UnityEngine;

public sealed class StatusDisplay : MonoBehaviour, ITickable
{
    private const float DefaultRefreshIntervalMilliseconds = 100f;
    [SerializeField, Min(0)] private float _intervalMilliseconds = DefaultRefreshIntervalMilliseconds;

    public bool IsActive => isActiveAndEnabled;

    private void OnEnable() => ViewTicks.Register(this, _intervalMilliseconds);
    private void OnDisable() => ViewTicks.Unregister(this);

    public void Tick(float deltaTime)
    {
        // Refresh the display using elapsed game time in seconds.
    }
}
```

Keep the bootstrap and its driver enabled for the lifetime of shared views. Load the startup scene before enabling consumers. If you open another scene directly during development, start the bootstrap first. For scene-local scheduling, pass a separate driver's `Scheduler` to the consumers from their scene bootstrap or prefab factory before activation.

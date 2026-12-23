using UnityEngine;

/// <summary>
/// Registers a station's snap target while it is active in the scene.
/// </summary>
public abstract class StationSnapTargetBase : MonoBehaviour, IStationSnapTarget
{
    public abstract Transform AttachPoint { get; }
    public abstract bool CanAccept(DraggableItem item);
    public abstract bool TryAttach(DraggableItem item);

    protected virtual void OnEnable()
    {
        StationSnapResolver.Register(this);
    }

    protected virtual void OnDisable()
    {
        StationSnapResolver.Unregister(this);
    }
}

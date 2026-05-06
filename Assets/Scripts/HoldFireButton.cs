using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hold-to-fire UI button. Routes press/release to the active ship's <see cref="ShipLoadout"/>,
/// which knows how to start/stop continuous fire for whatever weapon system that ship uses.
/// Bootstrap calls <see cref="SetLoadout"/> at scene start so this button is ship-agnostic.
/// </summary>
public class HoldFireButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private ShipLoadout activeLoadout;

    private bool isHolding = false;
    private int  activePointerId = int.MinValue;

    /// <summary>Called by GameplaySceneBootstrap when the active ship is resolved.</summary>
    public void SetLoadout(ShipLoadout loadout)
    {
        // If a fire was in flight when we swap loadouts, stop the old one first.
        if (isHolding && activeLoadout != null) activeLoadout.SetFiring(false);
        activeLoadout = loadout;
        isHolding = false;
        activePointerId = int.MinValue;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activeLoadout == null) return;
        if (isHolding) return;

        isHolding = true;
        activePointerId = eventData.pointerId;
        activeLoadout.SetFiring(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (activeLoadout == null || !isHolding) return;
        if (eventData.pointerId != activePointerId) return;

        isHolding = false;
        activePointerId = int.MinValue;
        activeLoadout.SetFiring(false);
    }

    private void OnDisable()
    {
        isHolding = false;
        activePointerId = int.MinValue;
        if (activeLoadout != null) activeLoadout.SetFiring(false);
    }
}

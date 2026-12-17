using UnityEngine;
using UnityEngine.Events;

public sealed class UnitCommandAbility : MonoBehaviour
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private UnityEvent onUse = new UnityEvent();

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public Sprite Icon => icon;

    public void Use()
    {
        if (isActiveAndEnabled)
            onUse.Invoke();
    }
}

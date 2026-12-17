using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(Graphic))]
public class UIPaletteColor : MonoBehaviour
{
    [SerializeField] private UIColorPalette palette;
    [SerializeField] private UIColorPalette.Category category;
    [SerializeField, Min(0)] private int index;

    private Graphic graphic;
    private UIColorPalette subscribedPalette;

    public UIColorPalette Palette => palette;
    public UIColorPalette.Category Category => category;
    public int Index => index;

    public void Assign(UIColorPalette source, UIColorPalette.Category type, int swatch)
    {
        palette = source;
        category = type;
        index = swatch;
        if (isActiveAndEnabled)
            Bind();
        else
            Apply();
    }

    private void OnEnable()
    {
        graphic = GetComponent<Graphic>();
        Bind();
    }

    private void Bind()
    {
        Unbind();
        subscribedPalette = palette;
        if (subscribedPalette != null)
            subscribedPalette.Changed += Apply;

        Apply();
    }

    private void OnDisable() => Unbind();

    private void Unbind()
    {
        if (subscribedPalette != null)
            subscribedPalette.Changed -= Apply;

        subscribedPalette = null;
    }

    public void Apply()
    {
        if (!graphic) graphic = GetComponent<Graphic>();
        if (palette != null && graphic != null && palette.TryGetColor(category, index, out Color color))
            graphic.color = color;
    }

#if UNITY_EDITOR
    // Inspector edits bypass property setters. Refresh only when the selection or swatch changes.
    private Color lastColor;
    private bool hadColor;

    private void Update()
    {
        if (palette != subscribedPalette)
            Bind();

        Color color = default;
        bool valid = palette != null && palette.TryGetColor(category, index, out color);
        if (valid && graphic && (!hadColor || !lastColor.Equals(color) ||
            (!Application.IsPlaying(gameObject) && !graphic.color.Equals(color))))
            graphic.color = color;

        lastColor = color;
        hadColor = valid;
    }
#endif
}

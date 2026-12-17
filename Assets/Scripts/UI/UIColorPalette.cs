using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "UI/Color Palette", fileName = "UIColorPalette")]
public class UIColorPalette : ScriptableObject
{
    public enum Category
    {
        Letters,
        PanelBorders,
        PanelBackground,
        ButtonColors,
        ButtonBackground,
        ButtonBorder,
        MainColors
    }

    [SerializeField] private bool grayscale;

    [SerializeField] private List<Color> letters = new() { new Color(1f, 1f, 1f) };
    [SerializeField] private List<Color> panelBorders = new() { new Color(0.65f, 0.65f, 0.65f) };
    [SerializeField] private List<Color> panelBackground = new() { new Color(0.12f, 0.12f, 0.12f) };
    [SerializeField] private List<Color> buttonColors = new() { new Color(1f, 1f, 1f) };
    [SerializeField] private List<Color> buttonBackground = new() { new Color(0.3f, 0.3f, 0.3f) };
    [SerializeField] private List<Color> buttonBorder = new() { new Color(0.85f, 0.85f, 0.85f) };
    [SerializeField] private List<Color> mainColors = new() { Color.white };

    public event System.Action Changed;

    public bool Grayscale
    {
        get => grayscale;
        set
        {
            if (grayscale == value) return;
            grayscale = value;
            Changed?.Invoke();
        }
    }

    private List<Color> GetColors(Category category)
    {
        return category switch
        {
            Category.Letters => letters,
            Category.PanelBorders => panelBorders,
            Category.PanelBackground => panelBackground,
            Category.ButtonColors => buttonColors,
            Category.ButtonBackground => buttonBackground,
            Category.ButtonBorder => buttonBorder,
            Category.MainColors => mainColors,
            _ => null
        };

    }

    public int Count(Category category) => GetColors(category)?.Count ?? 0;

    public bool TryGetColor(Category category, int index, out Color color)
    {
        var colors = GetColors(category);
        color = default;
        if (colors == null || index < 0 || index >= colors.Count)
            return false;

        color = colors[index];
        if (grayscale)
        {
            float gray = color.grayscale;
            color = new Color(gray, gray, gray, color.a);
        }

        return true;
    }
}

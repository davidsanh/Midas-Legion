using UnityEngine;

public enum ChapterTimeOfDay
{
    Day,
    Dawn,
    Night
}

[RequireComponent(typeof(Light))]
public sealed class ChapterLighting : MonoBehaviour
{
    [SerializeField] private Color dayColor = Color.white;
    [SerializeField] private Color dawnColor = new Color(1f, 0.68f, 0.41f);
    [SerializeField] private Color nightColor = new Color(0.25f, 0.35f, 0.6f);

    public void Apply(ChapterTimeOfDay timeOfDay)
    {
        GetComponent<Light>().color = timeOfDay switch
        {
            ChapterTimeOfDay.Dawn => dawnColor,
            ChapterTimeOfDay.Night => nightColor,
            _ => dayColor
        };
    }
}

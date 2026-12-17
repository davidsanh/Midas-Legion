using TMPro;
using UnityEngine;

public class DayNightController : MonoBehaviour
{
    [Header("Transition Positions")]

    [SerializeField]
    private Transform dayPosition;

    [SerializeField]
    private Transform nightPosition;

    [SerializeField]
    private Material worldLandMaterial;

    [Header("Directional Light")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private float dayLightX = 90f;
    [SerializeField] private float nightLightX = 180f;

    [Header("Longitude Positions")]

    [SerializeField]
    private Transform westLongitudePosition;

    [SerializeField]
    private Transform eastLongitudePosition;


    [Header("Longitude UI")]

    [SerializeField]
    private TMP_Text longitudeText;


    private static readonly int DayNightPositionID =
        Shader.PropertyToID("_DayNightPositionWS");

    private static readonly int DayNightDirectionID =
        Shader.PropertyToID("_DayNightDirectionWS");

    private static readonly int ChapterNightModeID =
        Shader.PropertyToID("_ChapterNightMode");

    private static readonly int DayNightTransitionID =
        Shader.PropertyToID("_DayNightTransition");

    private static readonly int WorldDayNightFeatherID =
        Shader.PropertyToID("_WorldDayNightFeather");

    private float dayNightValue;
    private ChapterTimeOfDay? chapterPreview;
    private Transform chapterLocation;
    private Vector3? initialLightAngles;


    public event System.Action<float> DayNightValueChanged;

    public float DayNightValue => chapterPreview switch
    {
        ChapterTimeOfDay.Day => 100f,
        ChapterTimeOfDay.Night => 0f,
        ChapterTimeOfDay.Dawn => GetChapterDawnSliderValue(),
        _ => dayNightValue
    };

    private float GetChapterDawnSliderValue()
    {
        if (dayPosition == null || nightPosition == null || chapterLocation == null)
            return dayNightValue;

        Vector3 axis = nightPosition.position - dayPosition.position;
        axis.y = 0f;
        float lengthSquared = axis.sqrMagnitude;
        if (lengthSquared <= 0.0001f)
            return dayNightValue;

        Vector3 offset = chapterLocation.position - dayPosition.position;
        return 100f * Mathf.Clamp01(Vector3.Dot(offset, axis) / lengthSquared);
    }

    public ChapterTimeOfDay GetTimeAt(Vector3 worldPosition)
    {
        float nightMode = Shader.GetGlobalFloat(ChapterNightModeID);
        if (nightMode < 0f)
            return ChapterTimeOfDay.Day;
        if (nightMode > 0f)
            return ChapterTimeOfDay.Night;

        Vector3 direction = Shader.GetGlobalVector(DayNightDirectionID);
        if (direction.sqrMagnitude <= 0.0001f)
            return ChapterTimeOfDay.Day;

        Vector3 transitionPosition = Shader.GetGlobalVector(DayNightPositionID);
        float distance = Vector3.Dot(worldPosition - transitionPosition, direction.normalized);
        float feather = DayNightFeather;

        if (distance <= -feather)
            return ChapterTimeOfDay.Day;
        if (distance >= feather)
            return ChapterTimeOfDay.Night;
        return ChapterTimeOfDay.Dawn;
    }

    public void SetChapterPreview(ChapterTimeOfDay timeOfDay, Transform location)
    {
        chapterPreview = timeOfDay;
        chapterLocation = location;
        UpdateLighting();
        DayNightValueChanged?.Invoke(DayNightValue);
    }

    private void ClearChapterPreview()
    {
        chapterPreview = null;
        chapterLocation = null;
        UpdateLighting();
        DayNightValueChanged?.Invoke(DayNightValue);
    }

    private void OnDisable() => ClearChapterPreview();

    public void SetDayNightValue(float value)
    {
        dayNightValue =
            Mathf.Clamp(
                value,
                0f,
                100f
            );


        ClearChapterPreview();
    }


    private float DayNightFeather =>
        worldLandMaterial != null && worldLandMaterial.HasProperty(DayNightTransitionID)
            ? Mathf.Max(worldLandMaterial.GetFloat(DayNightTransitionID), 0.0001f)
            : 0.0001f;

    private void UpdateLighting()
    {
        float nightMode = chapterPreview switch
        {
            ChapterTimeOfDay.Day => -1f,
            ChapterTimeOfDay.Night => 1f,
            _ => 0f
        };
        Shader.SetGlobalFloat(ChapterNightModeID, nightMode);
        Shader.SetGlobalFloat(WorldDayNightFeatherID, DayNightFeather);

        float normalizedValue = DayNightValue / 100f;
        if (directionalLight != null)
        {
            // Moving the map boundary forward increases the daylight side.
            float nightFraction = chapterPreview switch
            {
                ChapterTimeOfDay.Day => 0f,
                ChapterTimeOfDay.Dawn => 0.5f,
                ChapterTimeOfDay.Night => 1f,
                _ => 1f - normalizedValue
            };

            Transform lightTransform = directionalLight.transform;
            initialLightAngles ??= lightTransform.localEulerAngles;
            Vector3 angles = initialLightAngles.Value;
            angles.x = Mathf.Lerp(dayLightX, nightLightX, nightFraction);
            lightTransform.localRotation = Quaternion.Euler(angles);
        }

        if (dayPosition == null || nightPosition == null)
        {
            return;
        }


        Vector3 transitionPosition =
            Vector3.Lerp(
                dayPosition.position,
                nightPosition.position,
                normalizedValue
            );

        if (chapterPreview == ChapterTimeOfDay.Dawn && chapterLocation != null)
            transitionPosition = chapterLocation.position;

        Vector3 direction =
            nightPosition.position -
            dayPosition.position;


        direction.y = 0f;


        if (direction.sqrMagnitude <= 0.0001f)
        {
            direction = Vector3.forward;
        }
        else
        {
            direction.Normalize();
        }


        Shader.SetGlobalVector(
            DayNightPositionID,
            transitionPosition
        );


        Shader.SetGlobalVector(
            DayNightDirectionID,
            direction
        );

        UpdateLongitude(transitionPosition);
    }


    private void UpdateLongitude(Vector3 transitionPosition)
    {
        if (
            longitudeText == null ||
            westLongitudePosition == null ||
            eastLongitudePosition == null
        )
        {
            return;
        }


        Vector3 longitudeLine =
            eastLongitudePosition.position -
            westLongitudePosition.position;


        longitudeLine.y = 0f;


        float longitudeLineLength =
            longitudeLine.magnitude;


        if (longitudeLineLength <= 0.0001f)
        {
            return;
        }


        Vector3 longitudeDirection =
            longitudeLine /
            longitudeLineLength;


        Vector3 positionFromWest =
            transitionPosition -
            westLongitudePosition.position;


        positionFromWest.y = 0f;


        float distanceFromWest =
            Vector3.Dot(
                positionFromWest,
                longitudeDirection
            );


        float longitudeNormalized =
            Mathf.Clamp01(
                distanceFromWest /
                longitudeLineLength
            );


        float longitude =
            Mathf.Lerp(
                -180f,
                180f,
                longitudeNormalized
            );


        longitudeText.text =
            longitude.ToString("0.0") + "°";
    }
}

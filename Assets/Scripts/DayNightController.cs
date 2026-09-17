using TMPro;
using UnityEngine;

public class DayNightController : MonoBehaviour
{
    [Header("Transition Positions")]

    [SerializeField]
    private Transform dayPosition;

    [SerializeField]
    private Transform nightPosition;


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


    private float dayNightValue;


    public float DayNightValue => dayNightValue;


    public void SetDayNightValue(float value)
    {
        dayNightValue =
            Mathf.Clamp(
                value,
                0f,
                100f
            );


        UpdateShader();
        UpdateLongitude();
    }


    private void UpdateShader()
    {
        if (dayPosition == null || nightPosition == null)
        {
            return;
        }


        float normalizedValue =
            dayNightValue /
            100f;


        Vector3 transitionPosition =
            Vector3.Lerp(
                dayPosition.position,
                nightPosition.position,
                normalizedValue
            );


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
    }


    private void UpdateLongitude()
    {
        if (
            longitudeText == null ||
            westLongitudePosition == null ||
            eastLongitudePosition == null ||
            dayPosition == null ||
            nightPosition == null
        )
        {
            return;
        }


        float normalizedValue =
            dayNightValue /
            100f;


        Vector3 transitionPosition =
            Vector3.Lerp(
                dayPosition.position,
                nightPosition.position,
                normalizedValue
            );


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
using UnityEngine;

public class CelestialController : MonoBehaviour
{
    [Header("Celestial Objects")]

    [SerializeField]
    private CelestialBody sun;

    [SerializeField]
    private CelestialBody moon;


    [Header("Orbit")]

    [SerializeField]
    private float orbitSpeed = 10f;

    [SerializeField]
    private float orbitDistance = 20f;


    [Header("Repulsion")]

    [SerializeField]
    private float minimumDistance = 10f;

    [SerializeField]
    private float repulsionSpeed = 25f;

    [SerializeField]
    private float repulsionSmoothness = 8f;


    [Header("Mouse Escape")]

    [SerializeField]
    private float warningDistance = 12f;

    [SerializeField]
    private float panicDistance = 5f;

    [SerializeField]
    private float escapeSpeed = 25f;

    [SerializeField]
    private float panicSpeed = 60f;


    [Header("Movement Smoothing")]

    [SerializeField]
    private float movementSmoothness = 8f;


    private static readonly int SunPositionID =
        Shader.PropertyToID("_SunPositionWS");

    private static readonly int MoonPositionID =
        Shader.PropertyToID("_MoonPositionWS");


    private Camera mainCamera;

    private Vector3 orbitCenter;

    private float orbitAngle;

    private bool initialized;


    private void Awake()
    {
        mainCamera =
            Camera.main;

        InitializeOrbit();
    }


    private void LateUpdate()
    {
        if (sun == null || moon == null)
        {
            return;
        }


        UpdateOrbit();

        UpdateRepulsion();

        UpdateShaderPositions();
    }


    private void InitializeOrbit()
    {
        if (sun == null || moon == null)
        {
            return;
        }


        orbitCenter =
            (
                sun.transform.position +
                moon.transform.position
            ) *
            0.5f;


        Vector3 direction =
            sun.transform.position -
            orbitCenter;


        if (direction.sqrMagnitude <= 0.001f)
        {
            direction =
                Vector3.right;
        }


        orbitAngle =
            Mathf.Atan2(
                direction.z,
                direction.x
            );


        orbitDistance =
            Mathf.Max(
                Vector3.Distance(
                    sun.transform.position,
                    moon.transform.position
                ) *
                0.5f,
                0.1f
            );


        initialized = true;
    }


    private void UpdateOrbit()
    {
        if (!initialized)
        {
            InitializeOrbit();

            return;
        }


        Vector3 mousePosition =
            GetMouseWorldPosition();


        float sunEscape = 0f;

        float moonEscape = 0f;


        if (!sun.IsDragging)
        {
            sunEscape =
                GetEscapeStrength(
                    sun.transform.position,
                    mousePosition
                );
        }


        if (!moon.IsDragging)
        {
            moonEscape =
                GetEscapeStrength(
                    moon.transform.position,
                    mousePosition
                );
        }


        float strongestEscape =
            Mathf.Max(
                sunEscape,
                moonEscape
            );


        float currentSpeed =
            Mathf.Lerp(
                orbitSpeed,
                panicSpeed,
                strongestEscape
            );


        orbitAngle +=
            currentSpeed *
            Time.deltaTime *
            Mathf.Deg2Rad;


        Vector3 orbitDirection =
            new Vector3(
                Mathf.Cos(orbitAngle),
                0f,
                Mathf.Sin(orbitAngle)
            );


        Vector3 targetSunPosition =
            orbitCenter +
            orbitDirection *
            orbitDistance;


        Vector3 targetMoonPosition =
            orbitCenter -
            orbitDirection *
            orbitDistance;


        if (!sun.IsDragging)
        {
            targetSunPosition =
                ApplyMouseEscape(
                    targetSunPosition,
                    mousePosition,
                    sunEscape
                );


            sun.transform.position =
                Vector3.Lerp(
                    sun.transform.position,
                    targetSunPosition,
                    1f -
                    Mathf.Exp(
                        -movementSmoothness *
                        Time.deltaTime
                    )
                );
        }


        if (!moon.IsDragging)
        {
            targetMoonPosition =
                ApplyMouseEscape(
                    targetMoonPosition,
                    mousePosition,
                    moonEscape
                );


            moon.transform.position =
                Vector3.Lerp(
                    moon.transform.position,
                    targetMoonPosition,
                    1f -
                    Mathf.Exp(
                        -movementSmoothness *
                        Time.deltaTime
                    )
                );
        }
    }


    private void UpdateRepulsion()
    {
        bool sunDragging =
            sun.IsDragging;

        bool moonDragging =
            moon.IsDragging;


        if (sunDragging && moonDragging)
        {
            return;
        }


        Vector3 sunPosition =
            sun.transform.position;

        Vector3 moonPosition =
            moon.transform.position;


        Vector3 separation =
            moonPosition -
            sunPosition;

        separation.y = 0f;


        float distance =
            separation.magnitude;


        if (distance >= minimumDistance)
        {
            return;
        }


        Vector3 direction;


        if (distance > 0.001f)
        {
            direction =
                separation.normalized;
        }
        else
        {
            direction =
                Vector3.right;
        }


        float penetration =
            minimumDistance -
            distance;


        float repulsionAmount =
            penetration *
            repulsionSpeed;


        float smoothing =
            1f -
            Mathf.Exp(
                -repulsionSmoothness *
                Time.deltaTime
            );


        if (!sunDragging)
        {
            Vector3 sunTarget =
                sunPosition -
                direction *
                repulsionAmount *
                Time.deltaTime;


            sun.transform.position =
                Vector3.Lerp(
                    sun.transform.position,
                    sunTarget,
                    smoothing
                );
        }


        if (!moonDragging)
        {
            Vector3 moonTarget =
                moonPosition +
                direction *
                repulsionAmount *
                Time.deltaTime;


            moon.transform.position =
                Vector3.Lerp(
                    moon.transform.position,
                    moonTarget,
                    smoothing
                );
        }
    }


    private float GetEscapeStrength(
        Vector3 bodyPosition,
        Vector3 mousePosition
    )
    {
        float distance =
            Vector3.Distance(
                bodyPosition,
                mousePosition
            );


        if (distance >= warningDistance)
        {
            return 0f;
        }


        if (distance <= panicDistance)
        {
            return 1f;
        }


        float normalizedDistance =
            Mathf.InverseLerp(
                warningDistance,
                panicDistance,
                distance
            );


        return Mathf.SmoothStep(
            1f,
            0f,
            normalizedDistance
        );
    }


    private Vector3 ApplyMouseEscape(
        Vector3 targetPosition,
        Vector3 mousePosition,
        float escapeStrength
    )
    {
        if (escapeStrength <= 0.001f)
        {
            return targetPosition;
        }


        Vector3 escapeDirection =
            targetPosition -
            mousePosition;

        escapeDirection.y = 0f;


        if (escapeDirection.sqrMagnitude <= 0.001f)
        {
            return targetPosition;
        }


        escapeDirection.Normalize();


        float escapeAmount =
            Mathf.Lerp(
                0f,
                escapeSpeed,
                escapeStrength
            );


        return targetPosition +
               escapeDirection *
               escapeAmount *
               Time.deltaTime;
    }


    private Vector3 GetMouseWorldPosition()
    {
        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }


        if (mainCamera == null)
        {
            return orbitCenter;
        }


        Ray ray =
            mainCamera.ScreenPointToRay(
                Input.mousePosition
            );


        Plane plane =
            new Plane(
                Vector3.up,
                orbitCenter
            );


        if (
            plane.Raycast(
                ray,
                out float distance
            )
        )
        {
            return ray.GetPoint(distance);
        }


        return orbitCenter;
    }


    public void RebuildOrbit()
    {
        if (sun == null || moon == null)
        {
            return;
        }


        orbitCenter =
            (
                sun.transform.position +
                moon.transform.position
            ) *
            0.5f;


        Vector3 direction =
            sun.transform.position -
            orbitCenter;


        if (direction.sqrMagnitude <= 0.001f)
        {
            direction =
                Vector3.right;
        }


        orbitDistance =
            Mathf.Max(
                direction.magnitude,
                0.1f
            );


        orbitAngle =
            Mathf.Atan2(
                direction.z,
                direction.x
            );
    }


    private void UpdateShaderPositions()
    {
        Shader.SetGlobalVector(
            SunPositionID,
            sun.transform.position
        );


        Shader.SetGlobalVector(
            MoonPositionID,
            moon.transform.position
        );
    }
}

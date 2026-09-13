using UnityEngine;

public class CelestialBody : MonoBehaviour
{
    [Header("Interaction")]

    [SerializeField]
    private LayerMask interactionLayers = ~0;


    [Header("Dragging")]

    [SerializeField]
    private float dragHeight = 10f;

    [SerializeField]
    private float dragSpeed = 20f;


    [Header("Visuals")]

    [SerializeField]
    private Transform visualRoot;

    [SerializeField]
    private ParticleSystem particleSystem;


    [Header("Looking")]

    [SerializeField]
    private float lookSpeed = 4f;

    [SerializeField]
    private Vector3 cameraRotationOffset;


    [Header("Mouse Reaction")]

    [SerializeField]
    private float warningDistance = 12f;

    [SerializeField]
    private float panicDistance = 5f;

    [SerializeField]
    private float panicTurnSpeed = 8f;


    [Header("Scale Reaction")]

    [SerializeField]
    private float normalScale = 1f;

    [SerializeField]
    private float panicScale = 1.35f;

    [SerializeField]
    private float scaleSpeed = 5f;


    [Header("Particle Reaction")]

    [SerializeField]
    private float normalParticleSpeed = 1f;

    [SerializeField]
    private float panicParticleSpeed = 4f;

    [SerializeField]
    private float particleSpeed = 5f;


    private Camera mainCamera;

    private CelestialController controller;

    private bool hovering;
    private bool dragging;

    private Vector3 originalScale;

    private Vector3 dragOffset;

    private Vector3 previousPosition;

    private Vector3 orbitDirection;

    private float currentEscapeStrength;


    public bool IsDragging
    {
        get
        {
            return dragging;
        }
    }


    private void Awake()
    {
        mainCamera =
            Camera.main;

        controller =
            FindFirstObjectByType<CelestialController>();

        if (visualRoot == null)
        {
            visualRoot =
                transform;
        }

        originalScale =
            visualRoot.localScale;

        previousPosition =
            transform.position;

        orbitDirection =
            transform.forward;
    }


    private void Update()
    {
        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }


        UpdateOrbitDirection();

        UpdateHover();


        if (!dragging)
        {
            if (
                Input.GetMouseButtonDown(0) &&
                hovering
            )
            {
                StartDragging();
            }
        }
        else
        {
            UpdateDragging();

            if (
                Input.GetMouseButtonUp(0)
            )
            {
                StopDragging();
            }
        }


        UpdateVisuals();
    }


    private void UpdateOrbitDirection()
    {
        if (dragging)
        {
            previousPosition =
                transform.position;

            return;
        }


        Vector3 movement =
            transform.position -
            previousPosition;


        movement.y = 0f;


        if (movement.sqrMagnitude > 0.000001f)
        {
            orbitDirection =
                movement.normalized;
        }


        previousPosition =
            transform.position;
    }


    private void UpdateHover()
    {
        if (mainCamera == null)
        {
            hovering = false;

            return;
        }


        Ray ray =
            mainCamera.ScreenPointToRay(
                Input.mousePosition
            );


        if (
            Physics.Raycast(
                ray,
                out RaycastHit hit,
                Mathf.Infinity,
                interactionLayers
            )
        )
        {
            hovering =
                hit.transform == transform ||
                hit.transform.IsChildOf(transform);

            return;
        }


        hovering = false;
    }


    private void StartDragging()
    {
        dragging = true;


        Vector3 mouseWorldPosition =
            GetMouseWorldPosition();


        dragOffset =
            transform.position -
            mouseWorldPosition;
    }


    private void StopDragging()
    {
        dragging = false;


        if (controller != null)
        {
            controller.RebuildOrbit();
        }
    }


    private void UpdateDragging()
    {
        Vector3 mouseWorldPosition =
            GetMouseWorldPosition();


        Vector3 targetPosition =
            mouseWorldPosition +
            dragOffset;


        transform.position =
            Vector3.Lerp(
                transform.position,
                targetPosition,
                1f -
                Mathf.Exp(
                    -dragSpeed *
                    Time.deltaTime
                )
            );
    }


    private void UpdateVisuals()
    {
        if (dragging)
        {
            currentEscapeStrength =
                0f;

            UpdateLooking();

            UpdateScale();

            UpdateParticles();

            return;
        }


        Vector3 mousePosition =
            GetMouseWorldPosition();


        float distance =
            Vector3.Distance(
                transform.position,
                mousePosition
            );


        currentEscapeStrength =
            GetEscapeStrength(distance);


        UpdateLooking();

        UpdateScale();

        UpdateParticles();
    }


    private float GetEscapeStrength(
        float distance
    )
    {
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


    private void UpdateLooking()
    {
        if (visualRoot == null)
        {
            return;
        }


        Vector3 targetDirection;


        if (dragging)
        {
            targetDirection =
                GetCameraLookDirection();
        }
        else
        {
            targetDirection =
                GetReactionLookDirection();
        }


        if (targetDirection.sqrMagnitude <= 0.001f)
        {
            return;
        }


        Quaternion targetRotation =
            Quaternion.LookRotation(
                targetDirection,
                Vector3.up
            );


        targetRotation *=
            Quaternion.Euler(
                cameraRotationOffset
            );


        float rotationSpeed =
            Mathf.Lerp(
                lookSpeed,
                panicTurnSpeed,
                currentEscapeStrength
            );


        visualRoot.rotation =
            Quaternion.Slerp(
                visualRoot.rotation,
                targetRotation,
                1f -
                Mathf.Exp(
                    -rotationSpeed *
                    Time.deltaTime
                )
            );
    }


    private Vector3 GetReactionLookDirection()
    {
        Vector3 cameraDirection =
            GetCameraLookDirection();


        Vector3 mouseDirection =
            GetMouseLookDirection();


        Vector3 fleeDirection =
            GetOrbitDirection();


        if (currentEscapeStrength <= 0f)
        {
            return cameraDirection;
        }


        if (currentEscapeStrength < 0.5f)
        {
            float mouseBlend =
                currentEscapeStrength *
                2f;


            return Vector3.Slerp(
                cameraDirection,
                mouseDirection,
                mouseBlend
            ).normalized;
        }


        float fleeBlend =
            (currentEscapeStrength - 0.5f) *
            2f;


        return Vector3.Slerp(
            mouseDirection,
            fleeDirection,
            fleeBlend
        ).normalized;
    }


    private Vector3 GetCameraLookDirection()
    {
        if (mainCamera == null)
        {
            return transform.forward;
        }


        Vector3 direction =
            mainCamera.transform.position -
            visualRoot.position;


        if (direction.sqrMagnitude <= 0.001f)
        {
            return transform.forward;
        }


        return direction.normalized;
    }


    private Vector3 GetMouseLookDirection()
    {
        Vector3 mousePosition =
            GetMouseWorldPosition();


        Vector3 direction =
            mousePosition -
            transform.position;


        if (direction.sqrMagnitude <= 0.001f)
        {
            return transform.forward;
        }


        return direction.normalized;
    }


    private Vector3 GetOrbitDirection()
    {
        if (orbitDirection.sqrMagnitude <= 0.001f)
        {
            return transform.forward;
        }


        return orbitDirection.normalized;
    }


    private void UpdateScale()
    {
        float targetScale =
            Mathf.Lerp(
                normalScale,
                panicScale,
                currentEscapeStrength
            );


        Vector3 target =
            originalScale *
            targetScale;


        visualRoot.localScale =
            Vector3.Lerp(
                visualRoot.localScale,
                target,
                1f -
                Mathf.Exp(
                    -scaleSpeed *
                    Time.deltaTime
                )
            );
    }


    private void UpdateParticles()
    {
        if (particleSystem == null)
        {
            return;
        }


        var main =
            particleSystem.main;


        float targetSpeed =
            Mathf.Lerp(
                normalParticleSpeed,
                panicParticleSpeed,
                currentEscapeStrength
            );


        main.simulationSpeed =
            Mathf.Lerp(
                main.simulationSpeed,
                targetSpeed,
                1f -
                Mathf.Exp(
                    -particleSpeed *
                    Time.deltaTime
                )
            );
    }


    private Vector3 GetMouseWorldPosition()
    {
        if (mainCamera == null)
        {
            return transform.position;
        }


        Ray ray =
            mainCamera.ScreenPointToRay(
                Input.mousePosition
            );


        Plane plane =
            new Plane(
                Vector3.up,
                new Vector3(
                    0f,
                    dragHeight,
                    0f
                )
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


        return transform.position;
    }
}
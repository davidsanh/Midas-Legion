using UnityEngine;
using static Coffee.UIExtensions.UIParticleAttractor;

public class FloatingSkull : MonoBehaviour
{
    [Header("Floating")]

    [SerializeField]
    private float movementRadius = 0.5f;

    [SerializeField]
    private float movementSpeed = 0.5f;

    [SerializeField]
    private float movementIntervalMin = 1f;

    [SerializeField]
    private float movementIntervalMax = 3f;


    [Header("Idle Look")]

    [SerializeField]
    private float lookAngle = 8f;

    [SerializeField]
    private float lookSpeed = 30f;

    [SerializeField]
    private float lookIntervalMin = 1f;

    [SerializeField]
    private float lookIntervalMax = 3f;


    private Vector3 startPosition;
    private Quaternion startRotation;

    private Vector3 movementTarget;
    private float movementTimer;
    private float movementInterval;

    private Vector3 currentLookOffset;
    private Vector3 targetLookOffset;
    private float lookTimer;
    private float lookInterval;


    private void Start()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;

        PickMovementTarget();
        PickLookTarget();
    }


    private void Update()
    {
        UpdateMovement();
        UpdateLook();
    }


    private void UpdateMovement()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            movementTarget,
            movementSpeed * Time.deltaTime
        );

        movementTimer += Time.deltaTime;

        if (
            Vector3.Distance(
                transform.position,
                movementTarget
            ) < 0.01f ||
            movementTimer >= movementInterval
        )
        {
            movementTimer = 0f;
            PickMovementTarget();
        }
    }


    private void PickMovementTarget()
    {
        Vector3 randomDirection =
            Random.onUnitSphere;

        float randomDistance =
            Random.Range(
                movementRadius * 0.4f,
                movementRadius
            );

        movementTarget =
            startPosition +
            randomDirection *
            randomDistance;

        movementInterval =
            Random.Range(
                movementIntervalMin,
                movementIntervalMax
            );
    }


    private void UpdateLook()
    {
        lookTimer += Time.deltaTime;

        if (lookTimer >= lookInterval)
        {
            lookTimer = 0f;
            PickLookTarget();
        }

        currentLookOffset = Vector3.MoveTowards(
            currentLookOffset,
            targetLookOffset,
            lookSpeed * Time.deltaTime
        );

        transform.rotation =
            startRotation *
            Quaternion.Euler(
                currentLookOffset
            );
    }


    private void PickLookTarget()
    {
        targetLookOffset = new Vector3(
            Random.Range(-lookAngle, lookAngle),
            Random.Range(-lookAngle, lookAngle),
            Random.Range(-lookAngle, lookAngle)
        );

        lookInterval =
            Random.Range(
                lookIntervalMin,
                lookIntervalMax
            );
    }
}
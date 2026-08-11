using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private LayerMask groundMask;

    #endregion


    #region Rotation

    [Header("Rotation")]
    [SerializeField] private float mouseRotationSpeed = 2f;
    [SerializeField] private Vector2 pitchLimits = new Vector2(20f, 85f);

    private float yaw;
    private float pitch;

    #endregion

    #region Camera Shake

    private Vector3 originalCameraLocalPosition;

    private float shakeIntensity;
    private float shakeDuration;
    private float shakeTimer;

    #endregion

    #region Pan

    [Header("Pan")]
    [SerializeField] private float keyboardPanSpeed = 35f;
    [SerializeField] private float screenEdgePanSpeed = 45f;
    [SerializeField] private float screenEdgeBorderSize = 25f;

    [Header("Pan Smoothing")]
    [SerializeField] private float moveAcceleration = 10f;
    [SerializeField] private float moveDeceleration = 15f;

    [Header("Mouse Drag")]
    [SerializeField] private float dragPanSpeed = 200f;
    [SerializeField] private float dragAcceleration = 15f;
    [SerializeField] private float dragDeceleration = 20f;

    [SerializeField] private Vector2 zoomSpeedMultiplierRange = new Vector2(0.4f, 1.25f);

    private Vector3 moveVelocity;
    private Vector3 dragVelocity;

    #endregion


    #region Zoom

    [Header("Zoom")]
    [Range(0f, 1f)]
    [SerializeField] private float zoomValue = 0.5f;

    [SerializeField] private float minHeight = 8f;
    [SerializeField] private float maxHeight = 60f;

    [SerializeField] private float zoomSensitivity = 10f;
    [SerializeField] private float zoomSmoothing = 10f;

    #endregion

    #region CAMERA SHAKE

    public void ShakeCamera(float intensity, float duration)
    {
        shakeIntensity = intensity;
        shakeDuration = duration;
        shakeTimer = duration;
    }


    private void HandleCameraShake()
    {
        if (shakeTimer <= 0f)
        {
            cameraTransform.localPosition = originalCameraLocalPosition;
            return;
        }


        shakeTimer -= Time.deltaTime;


        float currentIntensity =
            shakeIntensity *
            (shakeTimer / shakeDuration);


        Vector3 shakeOffset =
            Random.insideUnitSphere *
            currentIntensity;


        cameraTransform.localPosition =
            originalCameraLocalPosition + shakeOffset;
    }

    #endregion

    #region Input

    private Mouse mouse;
    private Keyboard keyboard;

    private bool ignoreFirstFrame = true;

    #endregion


    private void Awake()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;
    }


    private void Start()
    {
        if (!cameraTransform)
        {
            cameraTransform = transform.Find("Camera");
        }

        if (!cameraTransform)
        {
            Debug.LogError("RTSController: Missing camera transform.");
            enabled = false;
            return;
        }

        originalCameraLocalPosition = cameraTransform.localPosition;

        if (!cameraPivot)
            cameraPivot = cameraTransform;


        yaw = transform.eulerAngles.y;

        pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
        pitch = Mathf.Clamp(
            pitch,
            pitchLimits.x,
            pitchLimits.y
        );

        cameraPivot.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);


        zoomValue = Mathf.Clamp01(zoomValue);


        if (groundMask.value == 0)
            groundMask = LayerMask.GetMask("Ground");
    }


    private void Update()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;


        if (ignoreFirstFrame)
        {
            ignoreFirstFrame = false;
            return;
        }

        HandleCameraShake();
        HandlePan();
        HandleRotation();
        HandleZoom();
    }


    #region PAN

    private void HandlePan()
    {
        float dt = Time.deltaTime;


        bool dragging =
            mouse != null &&
            mouse.middleButton.isPressed;


        if (dragging)
        {
            HandleDragPan(dt);
            return;
        }


        Vector3 input = Vector3.zero;


        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
                input.z++;

            if (keyboard.sKey.isPressed)
                input.z--;

            if (keyboard.dKey.isPressed)
                input.x++;

            if (keyboard.aKey.isPressed)
                input.x--;
        }


        if (input.sqrMagnitude > 1)
            input.Normalize();


        Vector3 edge = Vector3.zero;


        if (mouse != null)
        {
            Vector2 pos = mouse.position.ReadValue();


            if (pos.x <= screenEdgeBorderSize)
                edge.x--;

            else if (pos.x >= Screen.width - screenEdgeBorderSize)
                edge.x++;


            if (pos.y <= screenEdgeBorderSize)
                edge.z--;

            else if (pos.y >= Screen.height - screenEdgeBorderSize)
                edge.z++;
        }


        if (edge.sqrMagnitude > 1)
            edge.Normalize();



        Vector3 direction =
            transform.TransformDirection(input + edge);


        float speed = 0f;


        if (input != Vector3.zero)
            speed = keyboardPanSpeed;


        if (edge != Vector3.zero)
            speed = Mathf.Max(speed, screenEdgePanSpeed);



        speed *= Mathf.Lerp(
            zoomSpeedMultiplierRange.x,
            zoomSpeedMultiplierRange.y,
            zoomValue
        );


        Vector3 targetVelocity =
            direction * speed;


        float accel =
            targetVelocity.sqrMagnitude >
            moveVelocity.sqrMagnitude
            ? moveAcceleration
            : moveDeceleration;



        moveVelocity = Vector3.Lerp(
            moveVelocity,
            targetVelocity,
            1f - Mathf.Exp(-accel * dt)
        );


        transform.position += moveVelocity * dt;


        dragVelocity = Vector3.Lerp(
            dragVelocity,
            Vector3.zero,
            1f - Mathf.Exp(-dragDeceleration * dt)
        );
    }



    private void HandleDragPan(float dt)
    {
        Vector2 delta = mouse.delta.ReadValue();


        Vector3 direction =
            transform.TransformDirection(
                new Vector3(-delta.x, 0f, -delta.y)
            );


        Vector3 target =
            direction * dragPanSpeed;



        dragVelocity = Vector3.Lerp(
            dragVelocity,
            target,
            1f - Mathf.Exp(-dragAcceleration * dt)
        );


        transform.position += dragVelocity * dt;

        moveVelocity = Vector3.zero;
    }

    #endregion


    #region ROTATION

    private void HandleRotation()
    {
        if (mouse == null ||
            !mouse.rightButton.isPressed)
            return;


        Vector2 delta =
            mouse.delta.ReadValue();


        yaw += delta.x * mouseRotationSpeed;

        pitch -= delta.y * mouseRotationSpeed;


        pitch =
            Mathf.Clamp(
                pitch,
                pitchLimits.x,
                pitchLimits.y
            );


        transform.rotation =
            Quaternion.Euler(0f, yaw, 0f);


        cameraPivot.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);
    }

    #endregion


    #region ZOOM

    private void HandleZoom()
    {
        if (mouse == null)
            return;


        float scroll =
            mouse.scroll.ReadValue().y;


        if (Mathf.Abs(scroll) > 0.01f)
        {
            zoomValue =
                Mathf.Clamp01(
                    zoomValue -
                    scroll *
                    (zoomSensitivity / 10f)
                );
        }


        float targetHeight =
            Mathf.Lerp(
                minHeight,
                maxHeight,
                zoomValue
            );


        float ground =
            GetGroundHeight();


        Vector3 pos =
            transform.position;


        pos.y =
            Mathf.Lerp(
                pos.y,
                ground + targetHeight,
                Time.deltaTime * zoomSmoothing
            );


        transform.position = pos;
    }



    private float GetGroundHeight()
    {
        Ray ray =
            new Ray(
                transform.position + Vector3.up * 50f,
                Vector3.down
            );


        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            200f,
            groundMask))
        {
            return hit.point.y;
        }


        return 0f;
    }

    #endregion


    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;

        if (angle > 180f)
            angle -= 360f;

        return angle;
    }
}
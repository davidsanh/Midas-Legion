using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private WorldMinimap movementBounds;

    #endregion


    #region Rotation

    [Header("Rotation")]
    [SerializeField] private Vector2 pitchLimits = new Vector2(20f, 85f);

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


    [SerializeField] private Vector2 zoomSpeedMultiplierRange = new Vector2(0.4f, 1.25f);

    private Vector3 moveVelocity;
    private Camera panCamera;
    private Plane dragPlane;
    private Vector3 dragAnchor;
    private bool hasDragAnchor;

    #endregion


    #region Zoom

    [Header("Zoom")]
    [Tooltip("Fixed world-space ground reference for camera height and drag panning. Terrain and objects do not change it.")]
    [SerializeField] private float baseHeight = 0f;
    [Range(0f, 1f)]
    [SerializeField] private float zoomValue = 0.5f;

    [Tooltip("Camera height above Base Height when fully zoomed in.")]
    [SerializeField] private float minHeight = 8f;
    [Tooltip("Camera height above Base Height when fully zoomed out.")]
    [SerializeField] private float maxHeight = 60f;

    [Tooltip("Distance moved along the camera view per scroll unit, matching MainMenuCamera.")]
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float zoomSmoothing = 10f;
    private float targetZoomHeight;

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

        panCamera = cameraTransform.GetComponentInChildren<Camera>();
        if (panCamera == null)
            panCamera = Camera.main;

        originalCameraLocalPosition = cameraTransform.localPosition;

        if (!cameraPivot)
            cameraPivot = cameraTransform;



        pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
        pitch = Mathf.Clamp(
            pitch,
            pitchLimits.x,
            pitchLimits.y
        );

        cameraPivot.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);


        zoomValue = Mathf.Clamp01(zoomValue);
        targetZoomHeight = baseHeight + Mathf.Lerp(minHeight, maxHeight, zoomValue);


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

        var ui = UIManager.Instance;
        if (ui != null && ui.BlocksCameraInput)
        {
            hasDragAnchor = false;
            moveVelocity = Vector3.zero;
            HandleCameraShake();
            return;
        }

        // Solve zoom and dragging with an unshaken camera.
        cameraTransform.localPosition = originalCameraLocalPosition;
        HandleZoom();
        HandlePan();
        ConstrainPan();
        HandleCameraShake();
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
            HandleDragPan();
            return;
        }


        hasDragAnchor = false;

        Vector3 input = Vector3.zero;


        if (keyboard != null)
        {
            if (keyboard.upArrowKey.isPressed)
                input.z++;

            if (keyboard.downArrowKey.isPressed)
                input.z--;

            if (keyboard.rightArrowKey.isPressed)
                input.x++;

            if (keyboard.leftArrowKey.isPressed)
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
        direction.y = 0f;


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


    }



    public void PanOnGround(Vector3 displacement)
    {
        displacement.y = 0f;
        transform.position += displacement;
        moveVelocity = Vector3.zero;
        hasDragAnchor = false;
        ConstrainPan();
    }

    private void ConstrainPan()
    {
        if (movementBounds == null)
            return;

        Vector3 correction = movementBounds.GetCameraBoundaryCorrection(panCamera, zoomValue);
        if (correction == Vector3.zero)
            return;

        transform.position += correction;
        if (hasDragAnchor)
            dragAnchor += correction;

        Vector3 inward = correction.normalized;
        float alongInward = Vector3.Dot(moveVelocity, inward);
        if (alongInward < 0f)
            moveVelocity -= inward * alongInward;
    }

    private void HandleDragPan()
    {
        moveVelocity = Vector3.zero;
        if (panCamera == null)
            return;

        Ray ray = panCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!hasDragAnchor)
        {
            dragPlane = new Plane(Vector3.up, Vector3.up * baseHeight);
            if (!dragPlane.Raycast(ray, out float anchorDistance))
                return;

            dragAnchor = ray.GetPoint(anchorDistance);
            hasDragAnchor = true;
        }

        if (!dragPlane.Raycast(ray, out float distance))
            return;

        Vector3 displacement = dragAnchor - ray.GetPoint(distance);
        displacement.y = 0f;
        transform.position += displacement;
    }

    private void OnDisable()
    {
        hasDragAnchor = false;
        moveVelocity = Vector3.zero;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            hasDragAnchor = false;
            moveVelocity = Vector3.zero;
        }
    }
    #endregion





    #region ZOOM

    private void HandleZoom()
    {
        Vector3 forward = panCamera != null ? panCamera.transform.forward : cameraTransform.forward;
        if (forward.y >= -0.001f) return;

        float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
        if (Mathf.Abs(scroll) > 0.01f)
            targetZoomHeight += scroll * Mathf.Max(0f, zoomSpeed) * forward.y;

        targetZoomHeight = Mathf.Clamp(targetZoomHeight, baseHeight + minHeight, baseHeight + maxHeight);
        float height = Mathf.Lerp(transform.position.y, targetZoomHeight,
            1f - Mathf.Exp(-Mathf.Max(0f, zoomSmoothing) * Time.deltaTime));

        // Dolly along the view like the menu camera. This keeps the ground
        // focus stationary instead of sliding it as a vertical-only zoom does.
        transform.position += forward * ((height - transform.position.y) / forward.y);
        zoomValue = Mathf.InverseLerp(minHeight, maxHeight, height - baseHeight);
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

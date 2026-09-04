using UnityEngine;
using UnityEngine.InputSystem;

public class MainMenuCamera : MonoBehaviour
{
    // ============================================================
    // CAMERA STATE
    // ============================================================

    public enum CameraState
    {
        Idle,
        Play
    }

    // Choose exactly two axes for right-mouse camera rotation.
    public enum RotationAxisPair
    {
        XY,
        XZ,
        YZ
    }


    // ============================================================
    // REFERENCES
    // ============================================================

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform cameraTransform;

    private Camera cameraComponent;


    // ============================================================
    // CAMERA STATE
    // ============================================================

    [Header("Camera State")]
    [SerializeField] private CameraState currentState = CameraState.Idle;

    [SerializeField] private float idleTimeout = 60f;

    [Tooltip("How long after game start before player input can trigger Play.")]
    [SerializeField] private float inputStartDelay = 1.5f;

    private float inactivityTimer;
    private float inputStartTimer;

    private bool isTransitioning;

    private Vector3 transitionStartPosition;
    private Quaternion transitionStartRotation;

    private Vector3 transitionTargetPosition;
    private Quaternion transitionTargetRotation;

    private float transitionTimer;


    // ============================================================
    // PLAY CAMERA TARGET
    // ============================================================

    [Header("Play Camera Target")]
    [Tooltip(
        "Defines the X/Z position and rotation the camera transitions to when entering Play. " +
        "The Y position is ignored because zoom controls camera height."
    )]
    [SerializeField] private Transform playCameraTarget;


    // ============================================================
    // STATE TRANSITION
    // ============================================================

    [Header("State Transition")]
    [SerializeField] private float transitionDuration = 1.5f;

    [SerializeField]
    private AnimationCurve transitionCurve =
        AnimationCurve.EaseInOut(
            0f,
            0f,
            1f,
            1f
        );


    // ============================================================
    // MAP LIMITS
    // ============================================================

    [Header("Map Limits")]
    [Tooltip(
        "Transforms defining a closed polygon around the playable camera area. " +
        "Only X/Z positions are used. Points should be ordered around the boundary."
    )]
    [SerializeField] private Transform[] mapLimitPoints;

    [Tooltip(
        "Optional inward padding from the map boundary. " +
        "Positive values keep the camera farther inside the map."
    )]
    [SerializeField] private float mapLimitPadding = 0f;


    // ============================================================
    // INITIAL ANIMATION
    // ============================================================

    [Header("Initial Animation")]
    [SerializeField] private bool playInitialAnimation = true;

    [SerializeField] private Transform initialCameraTarget;

    [SerializeField] private float initialAnimationDuration = 2.5f;

    [Tooltip(
        "Controls how quickly the camera catches up to the moving swayer during initialization."
    )]
    [SerializeField]
    private AnimationCurve initializationPositionSpeedCurve =
        AnimationCurve.EaseInOut(
            0f,
            0.25f,
            1f,
            1f
        );

    [Tooltip(
        "Controls how quickly the camera locks its rotation onto the look target."
    )]
    [SerializeField]
    private AnimationCurve initializationLookSpeedCurve =
        new AnimationCurve(
            new Keyframe(0f, 8f),
            new Keyframe(0.35f, 5f),
            new Keyframe(0.7f, 2.5f),
            new Keyframe(1f, 1f)
        );

    private bool isPlayingInitialAnimation;
    private float initialAnimationTimer;


    // ============================================================
    // PAN
    // ============================================================

    [Header("Pan")]
    [SerializeField] private float keyboardPanSpeed = 35f;

    [SerializeField] private float screenEdgePanSpeed = 45f;

    [SerializeField] private float screenEdgeBorderSize = 25f;


    // ============================================================
    // PAN SMOOTHING
    // ============================================================

    [Header("Pan Smoothing")]
    [SerializeField] private float moveAcceleration = 10f;

    [SerializeField] private float moveDeceleration = 15f;

    private Vector3 moveVelocity;


    // ============================================================
    // ZOOM
    // ============================================================

    [Header("Zoom")]
    [SerializeField] private float minHeight = 8f;

    [SerializeField] private float maxHeight = 60f;

    [SerializeField] private float zoomSensitivity = 10f;

    [SerializeField] private float zoomSmoothing = 10f;

    [SerializeField]
    private Vector2 zoomSpeedMultiplierRange =
        new Vector2(0.4f, 1.25f);

    [Range(0f, 1f)]
    [SerializeField]
    private float zoomValue = 0.5f;


    // ============================================================
    // RIGHT MOUSE ROTATION
    // ============================================================

    [Header("Right Mouse Rotation")]

    [Tooltip("Which two rotation axes are allowed while holding RMB.")]
    [SerializeField]
    private RotationAxisPair rotationAxes = RotationAxisPair.XY;

    [Tooltip("Mouse rotation sensitivity.")]
    [SerializeField]
    private float rotationSensitivity = 0.15f;

    [Tooltip(
        "Maximum amount the camera can rotate away from its default rotation " +
        "on the selected axes."
    )]
    [SerializeField]
    private Vector2 rotationCone = new Vector2(20f, 15f);

    [Tooltip(
        "How quickly the camera returns to its default rotation after releasing RMB."
    )]
    [SerializeField]
    private float rotationReturnSpeed = 8f;

    [Tooltip(
        "How quickly the camera follows the mouse while RMB is held."
    )]
    [SerializeField]
    private float rotationSmoothness = 15f;

    private bool isRotating;

    private Vector2 rotationInput;

    private Vector3 defaultRotationEuler;

    private Vector3 currentRotationOffset;

    private Vector3 targetRotationOffset;


    // ============================================================
    // MENU SWAY
    // ============================================================

    [Header("Menu Sway")]
    [Tooltip("The swayer moves independently between these two points.")]
    [SerializeField] private Transform menuSwayPointA;

    [SerializeField] private Transform menuSwayPointB;

    [SerializeField] private Transform menuSwayer;

    [SerializeField] private float swaySpeed = 0.15f;


    // ============================================================
    // MENU LOOK TARGET
    // ============================================================

    [Header("Menu Look Target")]
    [SerializeField] private Transform menuLookTarget;

    [SerializeField] private float menuLookSmoothness = 2f;


    // ============================================================
    // INITIAL ROTATION
    // ============================================================

    [Header("Initial Rotation")]
    [SerializeField] private Vector3 initialCameraRotation;

    private float swayTime;


    // ============================================================
    // FOV
    // ============================================================

    [Header("FOV")]
    [SerializeField] private float initializationFOV = 35f;

    [SerializeField] private float normalFOV = 55f;

    [SerializeField]
    private AnimationCurve fovInitializationCurve =
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 1f)
        );


    // ============================================================
    // CAMERA SHAKE
    // ============================================================

    [Header("Camera Shake")]
    private Vector3 originalCameraLocalPosition;

    private float shakeIntensity;
    private float shakeDuration;
    private float shakeTimer;


    // ============================================================
    // INPUT
    // ============================================================

    private Mouse mouse;
    private Keyboard keyboard;


    // ============================================================
    // CAMERA SHAKE
    // ============================================================

    public void ShakeCamera(
        float intensity,
        float duration)
    {
        shakeIntensity = intensity;
        shakeDuration = duration;
        shakeTimer = duration;
    }


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;
    }


    // ============================================================
    // START
    // ============================================================

    private void Start()
    {
        if (!cameraTransform)
            cameraTransform = transform.Find("Camera");


        if (!cameraTransform)
        {
            Debug.LogError(
                "MainMenuCamera: Missing Camera Transform."
            );

            enabled = false;
            return;
        }


        cameraComponent =
            cameraTransform.GetComponent<Camera>();


        if (!cameraComponent)
        {
            Debug.LogError(
                "MainMenuCamera: Camera Transform has no Camera component."
            );

            enabled = false;
            return;
        }


        if (!cameraPivot)
            cameraPivot = cameraTransform;


        if (!menuSwayer)
        {
            Debug.LogError(
                "MainMenuCamera: Missing Menu Swayer Transform."
            );

            enabled = false;
            return;
        }


        if (!playCameraTarget)
        {
            Debug.LogError(
                "MainMenuCamera: Missing Play Camera Target."
            );

            enabled = false;
            return;
        }


        originalCameraLocalPosition =
            cameraTransform.localPosition;


        zoomValue =
            Mathf.Clamp01(zoomValue);


        swayTime =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );


        UpdateSwayer();


        inactivityTimer = 0f;
        inputStartTimer = 0f;


        SetInitialIdleState();


        if (playInitialAnimation &&
            initialCameraTarget != null)
        {
            PrepareInitialAnimation();
        }
        else
        {
            cameraComponent.fieldOfView =
                normalFOV;
        }
    }


    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;


        HandleCameraShake();

        UpdateSwayer();


        if (inputStartTimer <
            inputStartDelay)
        {
            inputStartTimer +=
                Time.deltaTime;
        }


        if (isPlayingInitialAnimation)
        {
            HandleInitialAnimation();
            return;
        }


        bool hasInput =
            HasPlayerInput();


        HandleInactivity(hasInput);


        if (isTransitioning)
        {
            HandleTransition();
            return;
        }


        switch (currentState)
        {
            case CameraState.Idle:

                HandleIdle();

                break;


            case CameraState.Play:

                HandlePlay();

                break;
        }
    }


    // ============================================================
    // INPUT DETECTION
    // ============================================================

    private bool HasPlayerInput()
    {
        if (keyboard != null)
        {
            if (keyboard.anyKey.wasPressedThisFrame)
                return true;
        }


        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame ||
                mouse.rightButton.wasPressedThisFrame ||
                mouse.middleButton.wasPressedThisFrame)
            {
                return true;
            }


            Vector2 mouseDelta =
                mouse.delta.ReadValue();


            if (mouseDelta.sqrMagnitude > 0.01f)
                return true;


            Vector2 scroll =
                mouse.scroll.ReadValue();


            if (scroll.sqrMagnitude > 0.01f)
                return true;
        }


        return false;
    }


    // ============================================================
    // INACTIVITY
    // ============================================================

    private void HandleInactivity(
        bool hasInput)
    {
        if (hasInput)
        {
            inactivityTimer = 0f;


            if (currentState == CameraState.Idle &&
                !isTransitioning &&
                inputStartTimer >= inputStartDelay)
            {
                EnterPlayState();
            }


            return;
        }


        inactivityTimer +=
            Time.deltaTime;


        if (currentState == CameraState.Play &&
            !isTransitioning &&
            inactivityTimer >= idleTimeout)
        {
            EnterIdleState();
        }
    }


    // ============================================================
    // ENTER PLAY
    // ============================================================

    private void EnterPlayState()
    {
        if (currentState == CameraState.Play)
            return;


        currentState =
            CameraState.Play;


        StartTransitionToPlay();


        moveVelocity =
            Vector3.zero;


        ResetRotationOffsets();
    }


    // ============================================================
    // ENTER IDLE
    // ============================================================

    private void EnterIdleState()
    {
        if (currentState == CameraState.Idle)
            return;


        currentState =
            CameraState.Idle;


        StartTransitionToIdle();


        moveVelocity =
            Vector3.zero;


        ResetRotationOffsets();
    }


    // ============================================================
    // TRANSITION TO PLAY
    // ============================================================

    private void StartTransitionToPlay()
    {
        isTransitioning = true;
        transitionTimer = 0f;


        transitionStartPosition =
            transform.position;

        transitionStartRotation =
            cameraPivot.rotation;


        float targetHeight =
            Mathf.Lerp(
                minHeight,
                maxHeight,
                zoomValue
            );


        Vector3 targetPosition =
            new Vector3(
                playCameraTarget.position.x,
                targetHeight,
                playCameraTarget.position.z
            );


        targetPosition =
            ClampToMapLimits(
                targetPosition
            );


        transitionTargetPosition =
            targetPosition;


        transitionTargetRotation =
            playCameraTarget.rotation;
    }


    // ============================================================
    // TRANSITION TO IDLE
    // ============================================================

    private void StartTransitionToIdle()
    {
        isTransitioning = true;
        transitionTimer = 0f;


        transitionStartPosition =
            transform.position;

        transitionStartRotation =
            cameraPivot.rotation;


        transitionTargetPosition =
            menuSwayer.position;


        transitionTargetRotation =
            GetMenuLookRotation(
                menuSwayer.position
            );
    }


    // ============================================================
    // HANDLE TRANSITION
    // ============================================================

    private void HandleTransition()
    {
        transitionTimer +=
            Time.deltaTime;


        float t =
            Mathf.Clamp01(
                transitionTimer /
                transitionDuration
            );


        float smoothT =
            transitionCurve.Evaluate(t);


        transform.position =
            Vector3.Lerp(
                transitionStartPosition,
                transitionTargetPosition,
                smoothT
            );


        cameraPivot.rotation =
            Quaternion.Slerp(
                transitionStartRotation,
                transitionTargetRotation,
                smoothT
            );


        if (t >= 1f)
        {
            isTransitioning = false;


            transform.position =
                transitionTargetPosition;


            cameraPivot.rotation =
                transitionTargetRotation;


            moveVelocity =
                Vector3.zero;


            ResetRotationOffsets();
        }
    }


    // ============================================================
    // INITIAL IDLE STATE
    // ============================================================

    private void SetInitialIdleState()
    {
        currentState =
            CameraState.Idle;


        if (menuSwayer != null)
        {
            transform.position =
                menuSwayer.position;
        }


        HandleMenuLookImmediate();


        defaultRotationEuler =
            cameraPivot.localEulerAngles;


        currentRotationOffset =
            Vector3.zero;

        targetRotationOffset =
            Vector3.zero;
    }


    // ============================================================
    // INITIAL ANIMATION PREPARE
    // ============================================================

    private void PrepareInitialAnimation()
    {
        isPlayingInitialAnimation = false;

        initialAnimationTimer = 0f;


        transform.position =
            initialCameraTarget.position;


        cameraPivot.rotation =
            Quaternion.Euler(
                initialCameraRotation
            );


        cameraComponent.fieldOfView =
            initializationFOV;


        defaultRotationEuler =
            cameraPivot.localEulerAngles;
    }


    // ============================================================
    // START INITIAL ANIMATION
    // ============================================================

    public void StartInitialCameraAnimation()
    {
        if (!playInitialAnimation ||
            initialCameraTarget == null)
        {
            return;
        }


        StartInitialAnimation();
    }


    private void StartInitialAnimation()
    {
        isPlayingInitialAnimation = true;

        initialAnimationTimer = 0f;


        transform.position =
            initialCameraTarget.position;


        cameraPivot.rotation =
            Quaternion.Euler(
                initialCameraRotation
            );


        cameraComponent.fieldOfView =
            initializationFOV;
    }


    // ============================================================
    // INITIAL ANIMATION
    // ============================================================

    private void HandleInitialAnimation()
    {
        initialAnimationTimer +=
            Time.deltaTime;


        float t =
            Mathf.Clamp01(
                initialAnimationTimer /
                initialAnimationDuration
            );


        float fovT =
            fovInitializationCurve.Evaluate(t);


        cameraComponent.fieldOfView =
            Mathf.Lerp(
                initializationFOV,
                normalFOV,
                fovT
            );


        float positionFollow =
            initializationPositionSpeedCurve.Evaluate(t);


        float positionLerp =
            1f -
            Mathf.Exp(
                -positionFollow *
                10f *
                Time.deltaTime
            );


        transform.position =
            Vector3.Lerp(
                transform.position,
                menuSwayer.position,
                positionLerp
            );


        HandleInitializationLook(t);


        if (t >= 1f)
        {
            isPlayingInitialAnimation = false;

            inactivityTimer = 0f;

            moveVelocity =
                Vector3.zero;

            currentState =
                CameraState.Idle;


            cameraComponent.fieldOfView =
                normalFOV;


            HandleMenuLookImmediate();


            defaultRotationEuler =
                cameraPivot.localEulerAngles;


            ResetRotationOffsets();
        }
    }


    // ============================================================
    // INITIALIZATION LOOK
    // ============================================================

    private void HandleInitializationLook(
        float normalizedTime)
    {
        if (menuLookTarget == null)
            return;


        Vector3 direction =
            menuLookTarget.position -
            cameraPivot.position;


        if (direction.sqrMagnitude <= 0.001f)
            return;


        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );


        float initializationSpeed =
            initializationLookSpeedCurve.Evaluate(
                normalizedTime
            );


        float lookSpeed =
            menuLookSmoothness *
            initializationSpeed;


        float rotationLerp =
            1f -
            Mathf.Exp(
                -lookSpeed *
                Time.deltaTime
            );


        cameraPivot.rotation =
            Quaternion.Slerp(
                cameraPivot.rotation,
                targetRotation,
                rotationLerp
            );
    }


    // ============================================================
    // IDLE
    // ============================================================

    private void HandleIdle()
    {
        if (menuSwayer == null)
            return;


        float positionLerp =
            1f -
            Mathf.Exp(
                -10f *
                Time.deltaTime
            );


        transform.position =
            Vector3.Lerp(
                transform.position,
                menuSwayer.position,
                positionLerp
            );


        HandleMenuLook();
    }


    // ============================================================
    // PLAY
    // ============================================================

    private void HandlePlay()
    {
        HandlePan();

        HandleZoom();

        HandleRotation();


        // Do NOT directly force the rotation here.
        // Rotation is now controlled by HandleRotation().
    }


    // ============================================================
    // PAN
    // ============================================================

    private void HandlePan()
    {
        float dt =
            Time.deltaTime;


        Vector3 input =
            Vector3.zero;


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


        if (input.sqrMagnitude > 1f)
            input.Normalize();


        Vector3 edge =
            Vector3.zero;


        if (mouse != null)
        {
            Vector2 mousePosition =
                mouse.position.ReadValue();


            if (mousePosition.x <=
                screenEdgeBorderSize)
            {
                edge.x--;
            }
            else if (
                mousePosition.x >=
                Screen.width -
                screenEdgeBorderSize)
            {
                edge.x++;
            }


            if (mousePosition.y <=
                screenEdgeBorderSize)
            {
                edge.z--;
            }
            else if (
                mousePosition.y >=
                Screen.height -
                screenEdgeBorderSize)
            {
                edge.z++;
            }
        }


        if (edge.sqrMagnitude > 1f)
            edge.Normalize();


        Vector3 forward =
            cameraPivot.forward;

        forward.y = 0f;


        if (forward.sqrMagnitude > 0.001f)
            forward.Normalize();


        Vector3 right =
            cameraPivot.right;

        right.y = 0f;


        if (right.sqrMagnitude > 0.001f)
            right.Normalize();


        Vector3 direction =
            forward *
            (input.z + edge.z) +
            right *
            (input.x + edge.x);


        if (direction.sqrMagnitude > 1f)
            direction.Normalize();


        float speed = 0f;


        if (input != Vector3.zero)
        {
            speed =
                keyboardPanSpeed;
        }


        if (edge != Vector3.zero)
        {
            speed =
                Mathf.Max(
                    speed,
                    screenEdgePanSpeed
                );
        }


        speed *=
            Mathf.Lerp(
                zoomSpeedMultiplierRange.x,
                zoomSpeedMultiplierRange.y,
                zoomValue
            );


        Vector3 targetVelocity =
            direction *
            speed;


        float acceleration =
            targetVelocity.sqrMagnitude >
            moveVelocity.sqrMagnitude
            ? moveAcceleration
            : moveDeceleration;


        moveVelocity =
            Vector3.Lerp(
                moveVelocity,
                targetVelocity,
                1f -
                Mathf.Exp(
                    -acceleration *
                    dt
                )
            );


        Vector3 newPosition =
            transform.position;


        newPosition +=
            moveVelocity *
            dt;


        newPosition =
            ClampToMapLimits(
                newPosition
            );


        if (!IsPointInsideMap(newPosition))
        {
            moveVelocity =
                Vector3.zero;
        }


        transform.position =
            newPosition;
    }


    // ============================================================
    // ZOOM
    // ============================================================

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


        Vector3 position =
            transform.position;


        float heightLerp =
            1f -
            Mathf.Exp(
                -zoomSmoothing *
                Time.deltaTime
            );


        position.y =
            Mathf.Lerp(
                position.y,
                targetHeight,
                heightLerp
            );


        transform.position =
            position;
    }


    // ============================================================
    // ROTATION
    // ============================================================

    private void HandleRotation()
    {
        if (mouse == null)
            return;


        bool rightMouseHeld =
            mouse.rightButton.isPressed;


        if (rightMouseHeld)
        {
            if (!isRotating)
            {
                BeginRotation();
            }


            Vector2 mouseDelta =
                mouse.delta.ReadValue();


            ApplyRotationInput(
                mouseDelta
            );
        }
        else
        {
            if (isRotating)
            {
                EndRotation();
            }


            targetRotationOffset =
                Vector3.zero;
        }


        float targetSpeed =
            isRotating
            ? rotationSmoothness
            : rotationReturnSpeed;


        float rotationLerp =
            1f -
            Mathf.Exp(
                -targetSpeed *
                Time.deltaTime
            );


        currentRotationOffset =
            Vector3.Lerp(
                currentRotationOffset,
                targetRotationOffset,
                rotationLerp
            );


        Quaternion baseRotation =
            playCameraTarget.rotation;


        Quaternion offsetRotation =
            Quaternion.Euler(
                currentRotationOffset
            );


        cameraPivot.rotation =
            baseRotation *
            offsetRotation;
    }


    // ============================================================
    // BEGIN ROTATION
    // ============================================================

    private void BeginRotation()
    {
        isRotating = true;


        // IMPORTANT:
        // We do not reposition the camera here.
        // We simply begin reading mouse movement from
        // wherever the camera currently is.

        targetRotationOffset =
            currentRotationOffset;
    }


    // ============================================================
    // END ROTATION
    // ============================================================

    private void EndRotation()
    {
        isRotating = false;

        targetRotationOffset =
            Vector3.zero;
    }


    // ============================================================
    // APPLY ROTATION INPUT
    // ============================================================

    private void ApplyRotationInput(
        Vector2 mouseDelta)
    {
        if (mouseDelta.sqrMagnitude <= 0.000001f)
            return;


        float horizontal =
            mouseDelta.x *
            rotationSensitivity;


        float vertical =
            mouseDelta.y *
            rotationSensitivity;


        switch (rotationAxes)
        {
            case RotationAxisPair.XY:

                targetRotationOffset.x -= vertical;
                targetRotationOffset.y += horizontal;

                targetRotationOffset.z = 0f;

                break;


            case RotationAxisPair.XZ:

                targetRotationOffset.x -= vertical;
                targetRotationOffset.z += horizontal;

                targetRotationOffset.y = 0f;

                break;


            case RotationAxisPair.YZ:

                targetRotationOffset.y += horizontal;
                targetRotationOffset.z += vertical;

                targetRotationOffset.x = 0f;

                break;
        }


        ClampRotationOffset();
    }


    // ============================================================
    // CLAMP ROTATION
    // ============================================================

    private void ClampRotationOffset()
    {
        switch (rotationAxes)
        {
            case RotationAxisPair.XY:

                targetRotationOffset.x =
                    Mathf.Clamp(
                        targetRotationOffset.x,
                        -rotationCone.x,
                        rotationCone.x
                    );

                targetRotationOffset.y =
                    Mathf.Clamp(
                        targetRotationOffset.y,
                        -rotationCone.y,
                        rotationCone.y
                    );

                targetRotationOffset.z =
                    0f;

                break;


            case RotationAxisPair.XZ:

                targetRotationOffset.x =
                    Mathf.Clamp(
                        targetRotationOffset.x,
                        -rotationCone.x,
                        rotationCone.x
                    );

                targetRotationOffset.z =
                    Mathf.Clamp(
                        targetRotationOffset.z,
                        -rotationCone.y,
                        rotationCone.y
                    );

                targetRotationOffset.y =
                    0f;

                break;


            case RotationAxisPair.YZ:

                targetRotationOffset.y =
                    Mathf.Clamp(
                        targetRotationOffset.y,
                        -rotationCone.x,
                        rotationCone.x
                    );

                targetRotationOffset.z =
                    Mathf.Clamp(
                        targetRotationOffset.z,
                        -rotationCone.y,
                        rotationCone.y
                    );

                targetRotationOffset.x =
                    0f;

                break;
        }
    }


    // ============================================================
    // RESET ROTATION
    // ============================================================

    private void ResetRotationOffsets()
    {
        isRotating = false;

        currentRotationOffset =
            Vector3.zero;

        targetRotationOffset =
            Vector3.zero;
    }


    // ============================================================
    // MAP LIMITS
    // ============================================================

    private Vector3 ClampToMapLimits(
        Vector3 position)
    {
        if (mapLimitPoints == null ||
            mapLimitPoints.Length < 3)
        {
            return position;
        }


        if (IsPointInsideMap(position))
            return position;


        Vector3 closestPoint =
            position;

        float closestDistance =
            float.MaxValue;


        for (int i = 0;
             i < mapLimitPoints.Length;
             i++)
        {
            Transform current =
                mapLimitPoints[i];

            Transform next =
                mapLimitPoints[
                    (i + 1) %
                    mapLimitPoints.Length
                ];


            if (current == null ||
                next == null)
            {
                continue;
            }


            Vector3 a =
                current.position;

            Vector3 b =
                next.position;


            Vector3 closest =
                ClosestPointOnSegment(
                    position,
                    a,
                    b
                );


            float distance =
                (position - closest)
                .sqrMagnitude;


            if (distance <
                closestDistance)
            {
                closestDistance =
                    distance;

                closestPoint =
                    closest;
            }
        }


        if (mapLimitPadding > 0f)
        {
            Vector3 center =
                GetMapCenter();


            Vector3 inwardDirection =
                center -
                closestPoint;


            inwardDirection.y = 0f;


            if (inwardDirection.sqrMagnitude >
                0.001f)
            {
                inwardDirection.Normalize();


                closestPoint +=
                    inwardDirection *
                    mapLimitPadding;
            }
        }


        closestPoint.y =
            position.y;


        return closestPoint;
    }


    // ============================================================
    // POINT INSIDE MAP
    // ============================================================

    private bool IsPointInsideMap(
        Vector3 position)
    {
        if (mapLimitPoints == null ||
            mapLimitPoints.Length < 3)
        {
            return true;
        }


        bool inside = false;


        float x =
            position.x;

        float z =
            position.z;


        for (int i = 0,
                 j = mapLimitPoints.Length - 1;
             i < mapLimitPoints.Length;
             j = i++)
        {
            Transform pointA =
                mapLimitPoints[i];

            Transform pointB =
                mapLimitPoints[j];


            if (pointA == null ||
                pointB == null)
            {
                continue;
            }


            float ax =
                pointA.position.x;

            float az =
                pointA.position.z;

            float bx =
                pointB.position.x;

            float bz =
                pointB.position.z;


            bool intersects =
                ((az > z) != (bz > z)) &&
                (
                    x <
                    (bx - ax) *
                    (z - az) /
                    (bz - az) +
                    ax
                );


            if (intersects)
                inside = !inside;
        }


        return inside;
    }


    // ============================================================
    // CLOSEST POINT ON SEGMENT
    // ============================================================

    private Vector3 ClosestPointOnSegment(
        Vector3 point,
        Vector3 segmentA,
        Vector3 segmentB)
    {
        Vector3 segment =
            segmentB -
            segmentA;


        segment.y = 0f;


        float lengthSquared =
            segment.sqrMagnitude;


        if (lengthSquared <= 0.0001f)
            return segmentA;


        Vector3 pointFlat =
            point;

        pointFlat.y = 0f;


        float t =
            Vector3.Dot(
                pointFlat - segmentA,
                segment
            ) /
            lengthSquared;


        t =
            Mathf.Clamp01(t);


        Vector3 result =
            segmentA +
            segment *
            t;


        result.y =
            point.y;


        return result;
    }


    // ============================================================
    // MAP CENTER
    // ============================================================

    private Vector3 GetMapCenter()
    {
        if (mapLimitPoints == null ||
            mapLimitPoints.Length == 0)
        {
            return transform.position;
        }


        Vector3 center =
            Vector3.zero;

        int validPoints = 0;


        foreach (Transform point
                 in mapLimitPoints)
        {
            if (point == null)
                continue;


            center +=
                point.position;

            validPoints++;
        }


        if (validPoints == 0)
            return transform.position;


        center /=
            validPoints;


        return center;
    }


    // ============================================================
    // MENU SWAYER
    // ============================================================

    private void UpdateSwayer()
    {
        if (menuSwayer == null ||
            menuSwayPointA == null ||
            menuSwayPointB == null)
        {
            return;
        }


        swayTime +=
            Time.deltaTime *
            swaySpeed;


        float swayT =
            (1f -
             Mathf.Cos(swayTime)) *
            0.5f;


        menuSwayer.position =
            Vector3.Lerp(
                menuSwayPointA.position,
                menuSwayPointB.position,
                swayT
            );
    }


    // ============================================================
    // MENU LOOK
    // ============================================================

    private void HandleMenuLook()
    {
        if (menuLookTarget == null)
            return;


        Vector3 direction =
            menuLookTarget.position -
            cameraPivot.position;


        if (direction.sqrMagnitude <= 0.001f)
            return;


        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );


        float rotationLerp =
            1f -
            Mathf.Exp(
                -menuLookSmoothness *
                Time.deltaTime
            );


        cameraPivot.rotation =
            Quaternion.Slerp(
                cameraPivot.rotation,
                targetRotation,
                rotationLerp
            );
    }


    // ============================================================
    // GET MENU LOOK ROTATION
    // ============================================================

    private Quaternion GetMenuLookRotation(
        Vector3 cameraPosition)
    {
        if (menuLookTarget == null)
            return cameraPivot.rotation;


        Vector3 direction =
            menuLookTarget.position -
            cameraPosition;


        if (direction.sqrMagnitude <= 0.001f)
            return cameraPivot.rotation;


        return Quaternion.LookRotation(
            direction.normalized,
            Vector3.up
        );
    }


    // ============================================================
    // IMMEDIATE MENU LOOK
    // ============================================================

    private void HandleMenuLookImmediate()
    {
        if (menuLookTarget == null)
            return;


        Vector3 direction =
            menuLookTarget.position -
            cameraPivot.position;


        if (direction.sqrMagnitude <= 0.001f)
            return;


        cameraPivot.rotation =
            Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );
    }


    // ============================================================
    // CAMERA SHAKE
    // ============================================================

    private void HandleCameraShake()
    {
        if (cameraTransform == null)
            return;


        if (shakeTimer <= 0f)
        {
            cameraTransform.localPosition =
                originalCameraLocalPosition;

            return;
        }


        shakeTimer -=
            Time.deltaTime;


        float currentIntensity =
            shakeIntensity *
            (shakeTimer / shakeDuration);


        Vector3 shakeOffset =
            Random.insideUnitSphere *
            currentIntensity;


        cameraTransform.localPosition =
            originalCameraLocalPosition +
            shakeOffset;
    }


    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        if (mapLimitPoints == null ||
            mapLimitPoints.Length < 2)
        {
            return;
        }


        Gizmos.color =
            Color.yellow;


        for (int i = 0;
             i < mapLimitPoints.Length;
             i++)
        {
            if (mapLimitPoints[i] == null)
                continue;


            Transform current =
                mapLimitPoints[i];

            Transform next =
                mapLimitPoints[
                    (i + 1) %
                    mapLimitPoints.Length
                ];


            if (next == null)
                continue;


            Gizmos.DrawLine(
                current.position,
                next.position
            );


            Gizmos.DrawSphere(
                current.position,
                0.5f
            );
        }
    }
}
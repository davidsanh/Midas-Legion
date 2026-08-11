using UnityEngine;
using UnityEngine.InputSystem;

public class MainMenuCamera : MonoBehaviour
{
    public enum CameraState
    {
        MainMenu,
        Play,
        MyLegion,
        Codex
    }


    #region References

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform cameraTransform;

    private Camera cameraComponent;

    [Header("Camera Targets")]
    [SerializeField] private Transform mainMenuTarget;
    [SerializeField] private Transform playCameraTarget;
    [SerializeField] private Transform legionCameraTarget;
    [SerializeField] private Transform codexCameraTarget;

    #endregion


    #region State

    [Header("Camera State")]
    [SerializeField]
    private CameraState currentState =
        CameraState.MainMenu;

    [SerializeField]
    private float transitionDuration = 1.5f;

    private bool isTransitioning;

    private Vector3 transitionStartPosition;
    private Quaternion transitionStartRotation;

    private float transitionTimer;

    #endregion


    #region Initial Animation

    [Header("Initial Animation")]
    [SerializeField]
    private bool playInitialAnimation = true;

    [SerializeField]
    private Transform initialCameraTarget;

    [SerializeField]
    private float initialAnimationDuration = 2.5f;

    [Tooltip(
        "Controls how quickly the camera catches up to the moving swayer during initialization. " +
        "Higher values = faster follow."
    )]
    [SerializeField]
    private AnimationCurve initializationPositionSpeedCurve =
        AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1f);

    [Tooltip(
        "Controls how quickly the camera locks its rotation onto the look target. " +
        "Starts fast and gradually settles toward normal menu look speed."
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

    #endregion


    #region Pan

    [Header("Pan")]
    [SerializeField] private float keyboardPanSpeed = 35f;
    [SerializeField] private float screenEdgePanSpeed = 45f;
    [SerializeField] private float screenEdgeBorderSize = 25f;

    [Header("Pan Smoothing")]
    [SerializeField] private float moveAcceleration = 10f;
    [SerializeField] private float moveDeceleration = 15f;

    private Vector3 moveVelocity;

    #endregion


    #region Zoom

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

    #endregion


    #region Menu Sway

    [Header("Menu Sway")]
    [Tooltip("The swayer moves independently between these two points.")]
    [SerializeField] private Transform menuSwayPointA;

    [SerializeField] private Transform menuSwayPointB;

    [SerializeField] private Transform menuSwayer;

    [SerializeField] private float swaySpeed = 0.15f;

    [Header("Menu Look Target")]
    [SerializeField] private Transform menuLookTarget;

    [SerializeField] private float menuLookSmoothness = 2f;


    [Header("Initial Rotation")]
    [SerializeField]
    private Vector3 initialCameraRotation;

    private float swayTime;

    [SerializeField] private float initializationFOV = 35f;
[SerializeField] private float normalFOV = 55f;
[SerializeField] private AnimationCurve fovInitializationCurve =
    new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(1f, 1f)
    );

    #endregion


    #region Camera Shake

    private Vector3 originalCameraLocalPosition;

    private float shakeIntensity;
    private float shakeDuration;
    private float shakeTimer;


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
            cameraTransform.localPosition =
                originalCameraLocalPosition;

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
            originalCameraLocalPosition +
            shakeOffset;
    }

    #endregion


    #region Input

    private Mouse mouse;
    private Keyboard keyboard;

    #endregion


    private void Awake()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;
    }


    private void Start()
    {
        if (!cameraTransform)
            cameraTransform = transform.Find("Camera");

        if (!cameraTransform)
        {
            Debug.LogError(
                "MidasCamera: Missing Camera Transform."
            );

            enabled = false;
            return;
        }

        cameraComponent =
    cameraTransform.GetComponent<Camera>();

        if (!cameraComponent)
        {
            Debug.LogError(
                "MidasCamera: Camera Transform has no Camera component."
            );

            enabled = false;
            return;
        }

        if (!cameraPivot)
            cameraPivot = cameraTransform;


        if (!menuSwayer)
        {
            Debug.LogError(
                "MidasCamera: Missing Menu Swayer Transform."
            );

            enabled = false;
            return;
        }


        originalCameraLocalPosition =
            cameraTransform.localPosition;


        zoomValue =
            Mathf.Clamp01(zoomValue);


        // Randomize the swayer's starting phase.
        swayTime =
            Random.Range(0f, Mathf.PI * 2f);


        // Make sure the swayer is initialized
        // independently from the camera.
        UpdateSwayer();

        SetInitialState();

        if (playInitialAnimation &&
            initialCameraTarget != null)
        {
            PrepareInitialAnimation();
        }
    }

    private void PrepareInitialAnimation()
    {
        isPlayingInitialAnimation = false;
        initialAnimationTimer = 0f;

        // -------------------------------------------------
        // INITIAL POSITION
        // -------------------------------------------------

        transform.position =
            initialCameraTarget.position;

        // -------------------------------------------------
        // INITIAL ROTATION
        // -------------------------------------------------

        cameraPivot.rotation =
            Quaternion.Euler(
                initialCameraRotation
            );

        // -------------------------------------------------
        // INITIAL FOV
        // -------------------------------------------------

        cameraComponent.fieldOfView =
            initializationFOV;
    }

    public void StartInitialCameraAnimation()
    {
        if (!playInitialAnimation ||
            initialCameraTarget == null)
        {
            return;
        }

        StartInitialAnimation();
    }


    private void Update()
    {
        mouse = Mouse.current;
        keyboard = Keyboard.current;


        HandleCameraShake();


        // -------------------------------------------------
        // THE SWAYER ALWAYS MOVES.
        //
        // It is completely independent from the camera.
        // -------------------------------------------------

        UpdateSwayer();


        // -------------------------------------------------
        // INITIALIZATION
        // -------------------------------------------------

        if (isPlayingInitialAnimation)
        {
            HandleInitialAnimation();
            return;
        }


        // -------------------------------------------------
        // STATE TRANSITION
        // -------------------------------------------------

        if (isTransitioning)
        {
            HandleTransition();
            return;
        }


        // -------------------------------------------------
        // CURRENT STATE
        // -------------------------------------------------

        switch (currentState)
        {
            case CameraState.MainMenu:
                HandleMenuSway();
                break;

            case CameraState.Play:
                HandlePlayerCamera();
                break;

            case CameraState.MyLegion:
                // Fixed camera.
                break;

            case CameraState.Codex:
                // Fixed camera.
                break;
        }
    }


    #region STATE CHANGES

    public void SetCameraState(CameraState newState)
    {
        if (currentState == newState)
            return;


        Transform target =
            GetTargetForState(newState);


        if (target == null)
        {
            Debug.LogWarning(
                $"MidasCamera: No camera target assigned for {newState}."
            );

            return;
        }


        currentState = newState;

        StartTransition(target);
    }


    private Transform GetTargetForState(CameraState state)
    {
        switch (state)
        {
            case CameraState.MainMenu:
                return mainMenuTarget;

            case CameraState.Play:
                return playCameraTarget;

            case CameraState.MyLegion:
                return legionCameraTarget;

            case CameraState.Codex:
                return codexCameraTarget;
        }

        return null;
    }


    private void StartTransition(Transform target)
    {
        isTransitioning = true;

        transitionTimer = 0f;

        // Main transform controls POSITION.
        transitionStartPosition =
            transform.position;

        // Pivot controls ROTATION.
        transitionStartRotation =
            cameraPivot.rotation;
    }


    private void HandleTransition()
    {
        Transform target =
            GetTargetForState(currentState);


        if (target == null)
        {
            isTransitioning = false;
            return;
        }


        transitionTimer +=
            Time.deltaTime;


        float t =
            Mathf.Clamp01(
                transitionTimer /
                transitionDuration
            );


        float smoothT =
            Mathf.SmoothStep(
                0f,
                1f,
                t
            );


        // POSITION
        transform.position =
            Vector3.Lerp(
                transitionStartPosition,
                target.position,
                smoothT
            );


        // ROTATION
        cameraPivot.rotation =
            Quaternion.Slerp(
                transitionStartRotation,
                target.rotation,
                smoothT
            );


        if (t >= 1f)
        {
            transform.position =
                target.position;

            cameraPivot.rotation =
                target.rotation;

            isTransitioning = false;

            moveVelocity = Vector3.zero;
        }
    }


    private void SetInitialState()
    {
        Transform target =
            GetTargetForState(currentState);


        if (target == null)
            return;


        if (currentState == CameraState.MainMenu)
        {
            // The camera follows the swayer.
            transform.position =
                menuSwayer.position;

            HandleMenuLookImmediate();
        }
        else
        {
            transform.position =
                target.position;

            cameraPivot.rotation =
                target.rotation;
        }
    }

    #endregion


    #region INITIAL ANIMATION

    private void StartInitialAnimation()
    {
        isPlayingInitialAnimation = true;

        initialAnimationTimer = 0f;


        // -------------------------------------------------
        // STARTING POSITION
        // -------------------------------------------------

        if (initialCameraTarget != null)
        {
            transform.position =
                initialCameraTarget.position;
        }
        else
        {
            transform.position =
                menuSwayer.position;
        }


        // -------------------------------------------------
        // STARTING ROTATION
        // -------------------------------------------------
        //
        // The camera begins at a deliberately chosen
        // rotation.
        //
        // We do NOT look at the menu target yet.
        // HandleInitialAnimation() will gradually lock
        // onto it.
        // -------------------------------------------------

        cameraPivot.rotation =
            Quaternion.Euler(initialCameraRotation);
    }


    private void HandleInitialAnimation()
    {
        initialAnimationTimer +=
            Time.deltaTime;


        float t =
            Mathf.Clamp01(
                initialAnimationTimer /
                initialAnimationDuration
            );

        // -------------------------------------------------
        // FOV
        // -------------------------------------------------

        float fovT =
            fovInitializationCurve.Evaluate(t);

        cameraComponent.fieldOfView =
            Mathf.Lerp(
                initializationFOV,
                normalFOV,
                fovT
            );

        // -------------------------------------------------
        // POSITION
        // -------------------------------------------------
        //
        // The target is ALWAYS the moving swayer.
        //
        // The curve controls how aggressively the camera
        // catches up to it.
        // -------------------------------------------------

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


        // -------------------------------------------------
        // ROTATION
        // -------------------------------------------------
        //
        // The camera is ALWAYS looking at the same target.
        //
        // At the beginning the curve can be very high,
        // meaning we lock on quickly.
        //
        // As initialization progresses the curve lowers
        // toward 1, which naturally approaches the normal
        // menu behavior.
        // -------------------------------------------------

        HandleInitializationLook(t);


        // -------------------------------------------------
        // FINISH
        // -------------------------------------------------

        if (t >= 1f)
        {
            isPlayingInitialAnimation = false;

            moveVelocity = Vector3.zero;


            // Do NOT snap position or rotation here.
            //
            // The camera is already following the swayer
            // and looking at the target. We simply switch
            // to normal menu-follow behavior.
        }
    }


    private void HandleInitializationLook(float normalizedTime)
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


        // Smoothly reduce toward normal menu speed.
        //
        // The curve should normally finish at 1.
        //
        // Example:
        // 0 seconds -> 8x speed
        // middle     -> 3x speed
        // end        -> 1x speed
        //
        // So the final frame behaves almost exactly like
        // normal menu tracking.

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

    #endregion


    #region MENU SWAYER

    private void UpdateSwayer()
    {
        if (menuSwayer == null ||
            menuSwayPointA == null ||
            menuSwayPointB == null)
            return;


        // The swayer ALWAYS advances.
        //
        // Nothing in the camera code changes this.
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


    private void HandleMenuSway()
    {
        if (menuSwayer == null)
            return;


        // -------------------------------------------------
        // POSITION
        // -------------------------------------------------
        //
        // Camera simply follows the swayer.
        // The swayer does not follow the camera.
        // -------------------------------------------------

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


        // -------------------------------------------------
        // ROTATION
        // -------------------------------------------------

        HandleMenuLook();
    }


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

    #endregion


    #region PLAYER CAMERA

    private void HandlePlayerCamera()
    {
        HandlePan();
        HandleZoom();
    }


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
            Vector2 pos =
                mouse.position.ReadValue();


            if (pos.x <= screenEdgeBorderSize)
                edge.x--;

            else if (
                pos.x >=
                Screen.width -
                screenEdgeBorderSize)
                edge.x++;


            if (pos.y <= screenEdgeBorderSize)
                edge.z--;

            else if (
                pos.y >=
                Screen.height -
                screenEdgeBorderSize)
                edge.z++;
        }


        if (edge.sqrMagnitude > 1f)
            edge.Normalize();


        Vector3 direction =
            transform.TransformDirection(
                input + edge
            );


        float speed = 0f;


        if (input != Vector3.zero)
            speed = keyboardPanSpeed;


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
            direction * speed;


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


        transform.position +=
            moveVelocity *
            dt;
    }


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


        position.y =
            Mathf.Lerp(
                position.y,
                targetHeight,
                Time.deltaTime *
                zoomSmoothing
            );


        transform.position =
            position;
    }

    #endregion
}
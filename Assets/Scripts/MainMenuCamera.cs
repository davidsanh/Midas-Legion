using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class MainMenuCamera : MonoBehaviour
{
    public enum CameraState
    {
        Normal,
        LevelPreview,
        ReturningFromPreview
    }

    [Header("Camera Rotation")]
    [SerializeField]
    private Vector3 cameraRotation =
        new Vector3(45f, 45f, 0f);

    [Header("Movement")]
    [SerializeField] private float movementSmoothing = 10f;

    [Header("Movement Speed By Zoom")]
    [SerializeField] private float minZoomMovementSpeed = 5f;
    [SerializeField] private float maxZoomMovementSpeed = 40f;

    [SerializeField] private float minZoomDragSpeed = 0.5f;
    [SerializeField] private float maxZoomDragSpeed = 3f;

    [Header("Screen Edge Movement")]
    [SerializeField] private bool useScreenEdgeMovement = true;
    [SerializeField] private float screenEdgeSize = 25f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 1f;
    [SerializeField] private float zoomSmoothing = 10f;
    [SerializeField] private float minZoom = 10f;
    [SerializeField] private float maxZoom = 50f;

    [Header("Camera Bounds")]
    [SerializeField] private Vector3 boundPointA;
    [SerializeField] private Vector3 boundPointB;
    [SerializeField] private Vector3 boundPointC;
    [SerializeField] private Vector3 boundPointD;

    [SerializeField] private float boundsReturnSpeed = 5f;
    [SerializeField] private float boundsReturnDistance = 0.5f;

    [Header("Level Preview")]
    [SerializeField] private RectTransform levelCameraAnchor;
    [SerializeField] private float previewMoveSpeed = 3f;
    [SerializeField] private float previewZoomSpeed = 3f;
    [SerializeField] private float previewPositionTolerance = 0.01f;

    private Camera cameraComponent;

    private CameraState currentState =
        CameraState.Normal;

    private Transform currentPreviewCameraTarget;

    private Vector3 panPosition;
    private Vector3 savedPanPosition;
    private Vector3 savedPosition;

    private Vector3 moveVelocity;

    private bool isDragging;

    private float zoomValue;
    private float targetZoomValue;

    private float previewZoom;
    private float targetPreviewZoom;

    private void Awake()
    {
        cameraComponent = Camera.main;

        if (cameraComponent == null)
        {
            Debug.LogError(
                "MainMenuCamera: No Main Camera found."
            );

            return;
        }

        transform.rotation =
            Quaternion.Euler(cameraRotation);

        zoomValue =
            Mathf.Clamp(
                Mathf.Abs(transform.localPosition.z),
                minZoom,
                maxZoom
            );

        targetZoomValue = zoomValue;

        panPosition =
            transform.position +
            transform.forward * zoomValue;

        panPosition =
            GetClosestPointInsideBounds(
                panPosition
            );

        ApplyCameraPosition();
    }

    private void Update()
    {
        if (cameraComponent == null)
            return;

        if (currentState == CameraState.LevelPreview)
        {
            HandleLevelPreviewCamera();
            return;
        }

        if (
            currentState ==
            CameraState.ReturningFromPreview
        )
        {
            HandleReturningFromPreview();
            return;
        }

        HandlePan();
        HandleZoom();
        HandleCameraBounds();

        transform.rotation =
            Quaternion.Euler(cameraRotation);

        ApplyCameraPosition();
    }

    // ============================================================
    // LEVEL PREVIEW
    // ============================================================

    public void EnterLevelPreview(
        Transform cameraTarget,
        float requestedZoom
    )
    {
        if (cameraTarget == null)
        {
            Debug.LogWarning(
                "MainMenuCamera: Level Preview Camera Target is missing."
            );

            return;
        }

        if (levelCameraAnchor == null)
        {
            Debug.LogWarning(
                "MainMenuCamera: Level Camera Anchor is missing."
            );

            return;
        }

        // Only save the camera position when
        // entering preview mode for the first time.
        if (currentState == CameraState.Normal)
        {
            savedPosition = transform.position;
            savedPanPosition = panPosition;

            moveVelocity = Vector3.zero;
            isDragging = false;
        }

        currentPreviewCameraTarget =
            cameraTarget;

        targetPreviewZoom =
            Mathf.Max(
                requestedZoom,
                0.01f
            );

        // If we are already previewing another level,
        // simply replace the target and zoom.
        if (currentState != CameraState.LevelPreview)
        {
            previewZoom =
                targetPreviewZoom;
        }

        currentState =
            CameraState.LevelPreview;
    }

    public void ExitLevelPreview()
    {
        if (
            currentState !=
            CameraState.LevelPreview
        )
        {
            return;
        }

        currentState =
            CameraState.ReturningFromPreview;
    }

    private void HandleLevelPreviewCamera()
    {
        if (currentPreviewCameraTarget == null)
            return;

        if (levelCameraAnchor == null)
            return;

        transform.rotation =
            Quaternion.Euler(cameraRotation);

        // --------------------------------------------------------
        // Smoothly move the preview zoom toward the requested zoom.
        // --------------------------------------------------------

        float zoomT =
            1f -
            Mathf.Exp(
                -previewZoomSpeed *
                Time.deltaTime
            );

        previewZoom =
            Mathf.Lerp(
                previewZoom,
                targetPreviewZoom,
                zoomT
            );

        // --------------------------------------------------------
        // Get the UI anchor's position on the screen.
        // --------------------------------------------------------

        Vector2 anchorScreenPosition =
            RectTransformUtility.WorldToScreenPoint(
                null,
                levelCameraAnchor.position
            );

        // --------------------------------------------------------
        // First place the camera at the requested distance
        // from the level target.
        // --------------------------------------------------------

        Vector3 targetPosition =
            currentPreviewCameraTarget.position;

        Vector3 cameraDirection =
            transform.forward;

        Vector3 desiredCameraPosition =
            targetPosition -
            cameraDirection *
            previewZoom;

        // --------------------------------------------------------
        // At this position, find where the target appears
        // on the screen.
        // --------------------------------------------------------

        Vector3 targetScreenPosition =
            cameraComponent.WorldToScreenPoint(
                targetPosition
            );

        Vector2 screenDifference =
            anchorScreenPosition -
            new Vector2(
                targetScreenPosition.x,
                targetScreenPosition.y
            );

        // --------------------------------------------------------
        // Convert the screen-space difference into world-space.
        //
        // Because the camera has a fixed rotation, we can move
        // along its right/up axes to shift the target toward
        // the UI anchor.
        // --------------------------------------------------------

        float distance =
            Mathf.Max(
                previewZoom,
                0.01f
            );

        float verticalWorldSize =
            2f *
            distance *
            Mathf.Tan(
                cameraComponent.fieldOfView *
                0.5f *
                Mathf.Deg2Rad
            );

        float worldUnitsPerPixel =
            verticalWorldSize /
            Mathf.Max(
                Screen.height,
                1
            );

        Vector3 screenOffset =
            cameraComponent.transform.right *
            screenDifference.x *
            worldUnitsPerPixel;

        screenOffset +=
            cameraComponent.transform.up *
            screenDifference.y *
            worldUnitsPerPixel;

        desiredCameraPosition -=
            screenOffset;

        // --------------------------------------------------------
        // Smoothly move toward the final calculated position.
        // --------------------------------------------------------

        float positionT =
            1f -
            Mathf.Exp(
                -previewMoveSpeed *
                Time.deltaTime
            );

        transform.position =
            Vector3.Lerp(
                transform.position,
                desiredCameraPosition,
                positionT
            );
    }

    private void HandleReturningFromPreview()
    {
        float positionT =
            1f -
            Mathf.Exp(
                -previewMoveSpeed *
                Time.deltaTime
            );

        transform.position =
            Vector3.Lerp(
                transform.position,
                savedPosition,
                positionT
            );

        transform.rotation =
            Quaternion.Euler(cameraRotation);

        bool positionFinished =
            Vector3.Distance(
                transform.position,
                savedPosition
            ) <
            previewPositionTolerance;

        if (positionFinished)
        {
            transform.position =
                savedPosition;

            transform.rotation =
                Quaternion.Euler(cameraRotation);

            panPosition =
                savedPanPosition;

            currentPreviewCameraTarget =
                null;

            currentState =
                CameraState.Normal;

            moveVelocity =
                Vector3.zero;
        }
    }

    // ============================================================
    // NORMAL CAMERA MOVEMENT
    // ============================================================

    private void HandlePan()
    {
        Vector3 inputDirection =
            Vector3.zero;

        Keyboard keyboard =
            Keyboard.current;

        if (keyboard != null)
        {
            if (
                keyboard.wKey.isPressed ||
                keyboard.upArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.forward;
            }

            if (
                keyboard.sKey.isPressed ||
                keyboard.downArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.back;
            }

            if (
                keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.left;
            }

            if (
                keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed
            )
            {
                inputDirection +=
                    Vector3.right;
            }
        }

        if (useScreenEdgeMovement)
        {
            Mouse mouse =
                Mouse.current;

            if (mouse != null)
            {
                Vector2 mousePosition =
                    mouse.position.ReadValue();

                if (
                    mousePosition.x <=
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.left;
                }

                if (
                    mousePosition.x >=
                    Screen.width -
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.right;
                }

                if (
                    mousePosition.y <=
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.back;
                }

                if (
                    mousePosition.y >=
                    Screen.height -
                    screenEdgeSize
                )
                {
                    inputDirection +=
                        Vector3.forward;
                }
            }
        }

        Mouse mouseInput =
            Mouse.current;

        if (
            mouseInput != null &&
            mouseInput.middleButton.wasPressedThisFrame
        )
        {
            isDragging = true;
        }

        if (
            mouseInput != null &&
            mouseInput.middleButton.wasReleasedThisFrame
        )
        {
            isDragging = false;
        }

        if (
            isDragging &&
            mouseInput != null
        )
        {
            Vector2 mouseDelta =
                mouseInput.delta.ReadValue();

            float dragSpeed =
                GetZoomAdjustedDragSpeed();

            inputDirection +=
                new Vector3(
                    -mouseDelta.x,
                    0f,
                    -mouseDelta.y
                ) *
                dragSpeed;
        }

        if (
            inputDirection.sqrMagnitude >
            1f
        )
        {
            inputDirection.Normalize();
        }

        float movementSpeed =
            GetZoomAdjustedMovementSpeed();

        Vector3 desiredMovement =
            inputDirection *
            movementSpeed;

        moveVelocity =
            Vector3.Lerp(
                moveVelocity,
                desiredMovement,
                1f -
                Mathf.Exp(
                    -movementSmoothing *
                    Time.deltaTime
                )
            );

        panPosition +=
            moveVelocity *
            Time.deltaTime;
    }

    // ============================================================
    // MOVEMENT SPEED
    // ============================================================

    private float GetZoomAdjustedMovementSpeed()
    {
        float zoomT =
            Mathf.InverseLerp(
                minZoom,
                maxZoom,
                zoomValue
            );

        return Mathf.Lerp(
            minZoomMovementSpeed,
            maxZoomMovementSpeed,
            zoomT
        );
    }

    private float GetZoomAdjustedDragSpeed()
    {
        float zoomT =
            Mathf.InverseLerp(
                minZoom,
                maxZoom,
                zoomValue
            );

        return Mathf.Lerp(
            minZoomDragSpeed,
            maxZoomDragSpeed,
            zoomT
        );
    }

    // ============================================================
    // NORMAL ZOOM
    // ============================================================

    private void HandleZoom()
    {
        Mouse mouse =
            Mouse.current;

        if (mouse == null)
            return;

        float scroll =
            mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) > 0.01f)
        {
            targetZoomValue -=
                scroll *
                zoomSpeed;

            targetZoomValue =
                Mathf.Clamp(
                    targetZoomValue,
                    minZoom,
                    maxZoom
                );
        }

        float t =
            1f -
            Mathf.Exp(
                -zoomSmoothing *
                Time.deltaTime
            );

        zoomValue =
            Mathf.Lerp(
                zoomValue,
                targetZoomValue,
                t
            );
    }

    // ============================================================
    // CAMERA BOUNDS
    // ============================================================

    private void HandleCameraBounds()
    {
        Vector3 closestPoint =
            GetClosestPointInsideBounds(
                panPosition
            );

        Vector3 difference =
            closestPoint -
            panPosition;

        difference.y = 0f;

        float distance =
            difference.magnitude;

        if (
            distance <=
            boundsReturnDistance
        )
        {
            return;
        }

        float t =
            1f -
            Mathf.Exp(
                -boundsReturnSpeed *
                Time.deltaTime
            );

        panPosition =
            Vector3.Lerp(
                panPosition,
                closestPoint,
                t
            );
    }

    // ============================================================
    // CAMERA POSITION
    // ============================================================

    private void ApplyCameraPosition()
    {
        transform.position =
            panPosition -
            transform.forward *
            zoomValue;
    }

    private Vector3 GetClosestPointInsideBounds(
        Vector3 position
    )
    {
        float minX =
            Mathf.Min(
                boundPointA.x,
                boundPointB.x,
                boundPointC.x,
                boundPointD.x
            );

        float maxX =
            Mathf.Max(
                boundPointA.x,
                boundPointB.x,
                boundPointC.x,
                boundPointD.x
            );

        float minZ =
            Mathf.Min(
                boundPointA.z,
                boundPointB.z,
                boundPointC.z,
                boundPointD.z
            );

        float maxZ =
            Mathf.Max(
                boundPointA.z,
                boundPointB.z,
                boundPointC.z,
                boundPointD.z
            );

        return new Vector3(
            Mathf.Clamp(
                position.x,
                minX,
                maxX
            ),
            position.y,
            Mathf.Clamp(
                position.z,
                minZ,
                maxZ
            )
        );
    }

    // ============================================================
    // STATE
    // ============================================================

    public CameraState GetCameraState()
    {
        return currentState;
    }

    public bool IsLevelPreviewActive()
    {
        return currentState ==
            CameraState.LevelPreview;
    }
}
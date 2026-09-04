using UnityEngine;
using UnityEngine.EventSystems;

public class UIMapObject :
    MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [System.Serializable]
    private class Stage
    {
        [Header("Stage")]
        public CanvasGroup canvasGroup;
        public Vector2 heightRange;
        public Vector2 scaleRange;
        public float fadeSpeed = 5f;

        [Header("Hover")]
        public CanvasGroup hoverGlowCanvasGroup;
        public GameObject hoverGameObject;
        public float hoverGlowFadeSpeed = 5f;

        [Header("Hover Scale")]
        public float hoverScale = 1.15f;
        public float hoverScaleSpeed = 8f;
    }

    // ============================================================
    // Target
    // ============================================================

    [Header("Target")]

    [SerializeField]
    private Transform target;

    [SerializeField]
    private Vector3 worldPositionOffset;


    // ============================================================
    // Stages
    // ============================================================

    [Header("Stages")]

    [SerializeField]
    private Stage stage1;

    [SerializeField]
    private Stage stage2;

    [SerializeField]
    private Stage stage3;


    // ============================================================
    // Runtime
    // ============================================================

    private Stage[] stages;

    private Camera mainCamera;

    private int currentStageIndex;

    private bool isPointerOver;


    // ============================================================
    // Initialization
    // ============================================================

    private void Awake()
    {
        BuildStageArray();

        mainCamera = Camera.main;

        currentStageIndex = 0;

        InitializeStages();
    }


    private void OnEnable()
    {
        BuildStageArray();

        if (mainCamera == null)
            mainCamera = Camera.main;

        InitializeStages();
    }


    private void BuildStageArray()
    {
        stages = new Stage[]
        {
            stage1,
            stage2,
            stage3
        };
    }


    private void InitializeStages()
    {
        if (stages == null)
            return;

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null)
                continue;

            if (stage.canvasGroup != null)
            {
                stage.canvasGroup.alpha =
                    i == currentStageIndex ? 1f : 0f;

                stage.canvasGroup.transform.localScale =
                    Vector3.one;
            }

            if (stage.hoverGlowCanvasGroup != null)
            {
                stage.hoverGlowCanvasGroup.alpha = 0f;
            }

            if (stage.hoverGameObject != null)
            {
                stage.hoverGameObject.SetActive(false);
            }
        }
    }


    // ============================================================
    // Update
    // ============================================================

    private void LateUpdate()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        UpdatePosition();
        UpdateStages(Time.deltaTime);
    }


    // ============================================================
    // Position
    // ============================================================

    private void UpdatePosition()
    {
        if (target == null)
            return;

        transform.position =
            mainCamera.WorldToScreenPoint(
                target.position + worldPositionOffset
            );
    }


    // ============================================================
    // Stage System
    // ============================================================

    private void UpdateStages(float deltaTime)
    {
        if (stages == null || stages.Length == 0)
            return;

        float cameraHeight =
            mainCamera.transform.position.y;

        int newStageIndex =
            GetStageIndex(cameraHeight);

        if (newStageIndex != currentStageIndex)
        {
            currentStageIndex = newStageIndex;
        }

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null || stage.canvasGroup == null)
                continue;

            float targetAlpha =
                i == currentStageIndex
                    ? 1f
                    : 0f;

            stage.canvasGroup.alpha =
                Mathf.MoveTowards(
                    stage.canvasGroup.alpha,
                    targetAlpha,
                    stage.fadeSpeed * deltaTime
                );
        }

        UpdateStageScale(cameraHeight, deltaTime);
        UpdateHoverStage(deltaTime);
        UpdateHoverScale(deltaTime);
    }


    private int GetStageIndex(float cameraHeight)
    {
        if (cameraHeight < stage2.heightRange.x)
            return 0;

        if (cameraHeight < stage3.heightRange.x)
            return 1;

        return 2;
    }


    // ============================================================
    // Stage Scale
    // ============================================================

    private void UpdateStageScale(
        float cameraHeight,
        float deltaTime)
    {
        float totalWeight = 0f;
        float targetScale = 0f;

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null || stage.canvasGroup == null)
                continue;

            float alpha =
                stage.canvasGroup.alpha;

            if (alpha <= 0f)
                continue;

            float t =
                Mathf.InverseLerp(
                    stage.heightRange.x,
                    stage.heightRange.y,
                    cameraHeight
                );

            float stageScale =
                Mathf.Lerp(
                    stage.scaleRange.x,
                    stage.scaleRange.y,
                    t
                );

            targetScale +=
                stageScale * alpha;

            totalWeight += alpha;
        }

        if (totalWeight > 0f)
        {
            targetScale /=
                totalWeight;
        }
        else
        {
            Stage stage =
                stages[currentStageIndex];

            if (stage == null)
                return;

            targetScale =
                Mathf.Lerp(
                    stage.scaleRange.x,
                    stage.scaleRange.y,
                    Mathf.InverseLerp(
                        stage.heightRange.x,
                        stage.heightRange.y,
                        cameraHeight
                    )
                );
        }

        Vector3 targetScaleVector =
            Vector3.one * targetScale;

        float scaleSpeed =
            stages[currentStageIndex] != null
                ? stages[currentStageIndex].fadeSpeed
                : 5f;

        transform.localScale =
            Vector3.MoveTowards(
                transform.localScale,
                targetScaleVector,
                scaleSpeed * deltaTime
            );
    }


    // ============================================================
    // Hover
    // ============================================================

    private void UpdateHoverStage(float deltaTime)
    {
        int dominantStage =
            GetDominantStageIndex();

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null)
                continue;

            bool shouldHover =
                isPointerOver &&
                i == dominantStage;

            if (stage.hoverGameObject != null)
            {
                if (shouldHover)
                {
                    if (!stage.hoverGameObject.activeSelf)
                        stage.hoverGameObject.SetActive(true);
                }
                else
                {
                    if (stage.hoverGameObject.activeSelf)
                        stage.hoverGameObject.SetActive(false);
                }
            }

            if (stage.hoverGlowCanvasGroup != null)
            {
                float targetAlpha =
                    shouldHover ? 1f : 0f;

                stage.hoverGlowCanvasGroup.alpha =
                    Mathf.MoveTowards(
                        stage.hoverGlowCanvasGroup.alpha,
                        targetAlpha,
                        stage.hoverGlowFadeSpeed * deltaTime
                    );
            }
        }
    }


    // ============================================================
    // Hover Scale
    // ============================================================

    private void UpdateHoverScale(float deltaTime)
    {
        int dominantStage =
            GetDominantStageIndex();

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null || stage.canvasGroup == null)
                continue;

            Transform stageTransform =
                stage.canvasGroup.transform;

            float targetScale =
                isPointerOver &&
                i == dominantStage
                    ? stage.hoverScale
                    : 1f;

            Vector3 targetScaleVector =
                Vector3.one * targetScale;

            stageTransform.localScale =
                Vector3.MoveTowards(
                    stageTransform.localScale,
                    targetScaleVector,
                    stage.hoverScaleSpeed * deltaTime
                );
        }
    }


    private int GetDominantStageIndex()
    {
        int dominantIndex =
            currentStageIndex;

        float highestAlpha = -1f;

        for (int i = 0; i < stages.Length; i++)
        {
            Stage stage = stages[i];

            if (stage == null || stage.canvasGroup == null)
                continue;

            if (stage.canvasGroup.alpha > highestAlpha)
            {
                highestAlpha =
                    stage.canvasGroup.alpha;

                dominantIndex = i;
            }
        }

        return dominantIndex;
    }


    // ============================================================
    // Pointer
    // ============================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;
    }


    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
    }
}
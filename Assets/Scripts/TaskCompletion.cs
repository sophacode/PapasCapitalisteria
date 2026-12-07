using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskCompletion : MonoBehaviour
{
    private const string CompletionScaleName = "CompletionScale";
    private const string CompletionTextName = "TaskCompleteText";

    [SerializeField, Min(0.1f)]
    private float secondsToCompleteWithOneSlot = 30f;

    [SerializeField, Min(0f)]
    private float moneyIncreasePerCompletedTask = 0.1f;

    [SerializeField, Min(0f)]
    private float moralsDecreasePerCompletedTask = 0.1f;

    [SerializeField, Min(0f)]
    private float destroyDelayAfterCompletion = 3f;

    private EmployeeSlot[] employeeSlots;
    private Slider progressSlider;
    private Image progressFillImage;
    private TextMeshProUGUI completionText;
    private Slider moneySlider;
    private Slider moralsSlider;
    private bool taskCompleted;

    public void ConfigureOutcomeSliders(Slider money, Slider morals)
    {
        moneySlider = money;
        moralsSlider = morals;
    }

    private void Awake()
    {
        if (secondsToCompleteWithOneSlot <= 0f)
        {
            Debug.LogError("Seconds to complete with one slot must be greater than zero.", this);
            enabled = false;
            return;
        }

        employeeSlots = GetComponentsInChildren<EmployeeSlot>(true);

        Transform completionScaleTransform = transform.Find(CompletionScaleName);
        Image completionScale = completionScaleTransform.GetComponent<Image>();
        Transform completionTextTransform = transform.Find(CompletionTextName);

        completionText = completionTextTransform.GetComponent<TextMeshProUGUI>();

        RectTransform taskRect = transform as RectTransform;

        CreateProgressSlider(completionScale);
        ConfigureCompletionText(taskRect, completionScale.rectTransform);
    }

    private void Update()
    {
        int occupiedSlots = 0;
        foreach (EmployeeSlot slot in employeeSlots)
        {
            if (slot != null && slot.GetComponentInChildren<DraggableCard>(true) != null)
            {
                occupiedSlots++;
            }
        }

        if (occupiedSlots > 0 && progressSlider.value < progressSlider.maxValue)
        {
            float progressPerSecond = occupiedSlots / secondsToCompleteWithOneSlot;
            progressSlider.value = Mathf.Min(
                progressSlider.maxValue,
                progressSlider.value + progressPerSecond * Time.deltaTime);
        }

        if (progressSlider.value >= progressSlider.maxValue && !taskCompleted)
        {
            if (moneySlider == null || moralsSlider == null)
            {
                Debug.LogError("TaskCompletion requires MoneySlider and MoralsSlider references.", this);
                enabled = false;
                return;
            }

            taskCompleted = true;
            progressFillImage.color = new Color(1f, 0.75f, 0.1f, 1f);
            completionText.gameObject.SetActive(true);
            moneySlider.value = Mathf.Clamp(
                moneySlider.value + moneyIncreasePerCompletedTask,
                moneySlider.minValue,
                moneySlider.maxValue);
            moralsSlider.value = Mathf.Clamp(
                moralsSlider.value - moralsDecreasePerCompletedTask,
                moralsSlider.minValue,
                moralsSlider.maxValue);
            Destroy(gameObject, destroyDelayAfterCompletion);
        }
    }

    private void CreateProgressSlider(Image completionScale)
    {
        GameObject fillAreaObject = new GameObject("Fill Area", typeof(RectTransform));
        RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
        fillAreaRect.SetParent(completionScale.transform, false);
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fillObject = new GameObject(
            "Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(fillAreaRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        progressFillImage = fillObject.GetComponent<Image>();
        progressFillImage.color = new Color(0.6159f, 0.934f, 0.4626f, 0.8f);
        progressFillImage.raycastTarget = false;

        progressSlider = completionScale.gameObject.AddComponent<Slider>();
        progressSlider.interactable = false;
        progressSlider.transition = Selectable.Transition.None;
        progressSlider.targetGraphic = completionScale;
        progressSlider.fillRect = fillRect;
        progressSlider.direction = Slider.Direction.LeftToRight;
        progressSlider.minValue = 0f;
        progressSlider.maxValue = 1f;
        progressSlider.wholeNumbers = false;
        progressSlider.value = 0f;
        completionScale.raycastTarget = false;
    }

    private void ConfigureCompletionText(RectTransform taskRect, RectTransform completionScaleRect)
    {
        RectTransform textRect = completionText.rectTransform;
        Vector3[] completionScaleCorners = new Vector3[4];
        completionScaleRect.GetWorldCorners(completionScaleCorners);
        Vector3 completionScaleTopCenter = taskRect.InverseTransformPoint(
            (completionScaleCorners[1] + completionScaleCorners[2]) * 0.5f);
        Vector2 anchorReference = new Vector2(
            Mathf.Lerp(taskRect.rect.xMin, taskRect.rect.xMax, 0.5f),
            taskRect.rect.yMax);

        textRect.SetParent(taskRect, false);
        textRect.anchorMin = new Vector2(0.5f, 1f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(
            completionScaleTopCenter.x - anchorReference.x,
            completionScaleTopCenter.y - anchorReference.y - 20f);
        textRect.sizeDelta = new Vector2(
            completionScaleRect.rect.width * Mathf.Abs(completionScaleRect.localScale.x),
            17f);
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;
        textRect.SetAsLastSibling();

        completionText.text = "task complete!";
        completionText.fontSize = 32f;
        completionText.alignment = TextAlignmentOptions.Top;
        completionText.textWrappingMode = TextWrappingModes.NoWrap;
        completionText.fontStyle = FontStyles.Bold;
        completionText.margin = Vector4.zero;
        completionText.color = Color.black;
        completionText.raycastTarget = false;
        completionText.gameObject.SetActive(false);
    }
}
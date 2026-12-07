using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskCompletion : MonoBehaviour
{
    private const string CompletionScaleName = "CompletionScale";
    private const string CompletionTextName = "TaskCompleteText";
    private const string FailureTextName = "TaskFailedText";

    [SerializeField, Min(0.1f)]
    private float secondsToCompleteWithOneSlot = 30f;

    [SerializeField, Min(0.1f)]
    private float secondsToFailUnstaffed = 45f;

    [SerializeField, Min(0f)]
    private float moneyIncreasePerCompletedTask = 0.1f;

    [SerializeField, Min(0f)]
    private float moralsDecreasePerCompletedTask = 0.1f;

    [SerializeField, Min(0f)]
    private float destroyDelayAfterCompletion = 3f;

    private EmployeeSlot[] employeeSlots;
    private Slider progressSlider;
    private RectTransform redFillRect;
    private Image progressFillImage;
    private TextMeshProUGUI completionText;
    private TextMeshProUGUI failureText;
    private Slider moneySlider;
    private Slider moralsSlider;
    private EmployeeSkill taskSkills;
    private bool taskCompleted;
    private bool taskFailed;
    private bool greenPhaseStarted;
    private float redProgress;

    public void ConfigureOutcomeSliders(Slider money, Slider morals)
    {
        moneySlider = money;
        moralsSlider = morals;
    }

    public void ConfigureTaskSkills(EmployeeSkill skills)
    {
        taskSkills = skills;
    }

    private void Awake()
    {
        if (secondsToCompleteWithOneSlot <= 0f || secondsToFailUnstaffed <= 0f)
        {
            Debug.LogError("Task completion and failure durations must be greater than zero.", this);
            enabled = false;
            return;
        }

        employeeSlots = GetComponentsInChildren<EmployeeSlot>(true);

        Transform completionScaleTransform = transform.Find(CompletionScaleName);
        Image completionScale = completionScaleTransform.GetComponent<Image>();
        Transform completionTextTransform = transform.Find(CompletionTextName);
        Transform failureTextTransform = transform.Find(FailureTextName);

        completionText = completionTextTransform.GetComponent<TextMeshProUGUI>();
        failureText = failureTextTransform.GetComponent<TextMeshProUGUI>();

        RectTransform taskRect = transform as RectTransform;

        CreateProgressSlider(completionScale);
        ConfigureOutcomeText(taskRect, completionScale.rectTransform, completionText, "task complete!");
        ConfigureOutcomeText(taskRect, completionScale.rectTransform, failureText, "task failed");
    }

    private void Update()
    {
        if (taskCompleted || taskFailed)
        {
            return;
        }

        float employeeWorkRate = 0f;
        foreach (EmployeeSlot slot in employeeSlots)
        {
            if (slot == null)
            {
                continue;
            }

            DraggableCard card = slot.GetComponentInChildren<DraggableCard>(true);
            if (card == null)
            {
                continue;
            }

            EmployeeStats employeeStats = card.GetComponent<EmployeeStats>();
            if (employeeStats == null)
            {
                Debug.LogError("Assigned employee card requires an EmployeeStats component.", card);
                enabled = false;
                return;
            }

            employeeWorkRate += employeeStats.GetWorkSpeedMultiplier(taskSkills);
        }

        float progressPerSecond = employeeWorkRate / secondsToCompleteWithOneSlot;
        if (employeeWorkRate <= 0f)
        {
            if (!greenPhaseStarted)
            {
                redProgress = Mathf.Min(1f, redProgress + Time.deltaTime / secondsToFailUnstaffed);
            }
        }
        else if (!greenPhaseStarted)
        {
            redProgress = Mathf.Max(0f, redProgress - progressPerSecond * Time.deltaTime);
            if (redProgress <= 0f)
            {
                greenPhaseStarted = true;
            }
        }

        if (greenPhaseStarted && employeeWorkRate > 0f && progressSlider.value < progressSlider.maxValue)
        {
            progressSlider.value = Mathf.Min(
                progressSlider.maxValue,
                progressSlider.value + progressPerSecond * Time.deltaTime);
        }

        redFillRect.anchorMax = new Vector2(redProgress, 1f);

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
            StartCoroutine(DestroyAfterOutcomeDelay());
        }

        if (redProgress >= 1f && !greenPhaseStarted)
        {
            taskFailed = true;
            failureText.gameObject.SetActive(true);
            StartCoroutine(DestroyAfterOutcomeDelay());
        }
    }

    private IEnumerator DestroyAfterOutcomeDelay()
    {
        yield return new WaitForSeconds(destroyDelayAfterCompletion);
        ReturnEmployeesToHome();
        Destroy(gameObject);
    }

    private void ReturnEmployeesToHome()
    {
        foreach (EmployeeSlot slot in employeeSlots)
        {
            if (slot == null)
            {
                continue;
            }

            DraggableCard card = slot.GetComponentInChildren<DraggableCard>(true);
            if (card != null)
            {
                card.ReturnToHome();
            }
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

        redFillRect = CreateFill(
            fillAreaRect,
            "Unstaffed Fill",
            new Color(0.9f, 0.12f, 0.12f, 0.85f));
        RectTransform fillRect = CreateFill(
            fillAreaRect,
            "Progress Fill",
            new Color(0.6159f, 0.934f, 0.4626f, 0.8f));
        progressFillImage = fillRect.GetComponent<Image>();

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

    private RectTransform CreateFill(RectTransform parent, string objectName, Color color)
    {
        GameObject fillObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.SetParent(parent, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fillObject.GetComponent<Image>();
        fillImage.color = color;
        fillImage.raycastTarget = false;
        return fillRect;
    }

    private void ConfigureOutcomeText(
        RectTransform taskRect,
        RectTransform completionScaleRect,
        TextMeshProUGUI outcomeText,
        string message)
    {
        RectTransform textRect = outcomeText.rectTransform;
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

        outcomeText.text = message;
        outcomeText.fontSize = 32f;
        outcomeText.alignment = TextAlignmentOptions.Top;
        outcomeText.textWrappingMode = TextWrappingModes.NoWrap;
        outcomeText.fontStyle = FontStyles.Bold;
        outcomeText.margin = Vector4.zero;
        outcomeText.color = Color.black;
        outcomeText.raycastTarget = false;
        outcomeText.gameObject.SetActive(false);
    }
}
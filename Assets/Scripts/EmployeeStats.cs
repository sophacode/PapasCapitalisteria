using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Flags]
public enum EmployeeSkill
{
    None = 0,
    Efficiency = 1,
    Intelligence = 2,
    People = 4,
    Tech = 8
}

public class EmployeeStats : MonoBehaviour
{
    private const float SpeedMultiplierPerRank = 0.1f;
    private const float BreakOverlayAlpha = 0.45f;
    private const float InterruptedBreakOverlayAlpha = 0.35f;
    private const float CvFontSize = 22f;

    private static readonly string[] MouseNames =
    {
        "Sir Nicky Nicky",
        "Rabies Ronnie",
        "Crisp Ratt",
        "Ratt Damon",
        "Julius Cheeser",
        "Nosfe Ratu",
        "Tan Demaus",
        "Rat Tata",
        "Mickey Mawson",
        "Michaela Mawson",
        "Rattell Roan",
        "Tomen Jerry",
        "Remy Roux",
        "Ras Tamaus"
    };

    private System.Random rnd = new System.Random();

    [SerializeField, Range(-3, 3)]
    private int efficiency = 2;

    [SerializeField, Range(-3, 3)]
    private int intelligence = -1;

    [SerializeField, Range(-3, 3)]
    public int people = 1;

    [SerializeField, Range(-3, 3)]
    private int tech = 3;

    [SerializeField, Range(-3, 3)]
    private int breakLength = -3;

    [SerializeField]
    private TextMeshProUGUI employeeNameText;

    private TextMeshProUGUI cvText;
    private RawImage breakProgressOverlay;
    private RawImage interruptedBreakOverlay;

    private int TasksCompleted = 0;
    private float breakStartedAt;
    private float breakEndsAt;
    private float breakPaybackMultiplier = 1f;
    private Action breakCompletedCallback;

    public float BreakPaybackMultiplier => breakPaybackMultiplier;

    private void Awake()
    {
        RandomizeStats();
        CreateBreakProgressOverlay();
        CreateInterruptedBreakOverlay();
    }

    private void Update()
    {
        if (interruptedBreakOverlay.gameObject.activeSelf)
        {
            DraggableCard draggableCard = GetComponent<DraggableCard>();
            bool isAssignedToTask = GetComponentInParent<EmployeeSlot>() != null ||
                (draggableCard != null && draggableCard.IsBeingDragged);
            if (!isAssignedToTask)
            {
                interruptedBreakOverlay.gameObject.SetActive(false);
            }
        }

        if (breakEndsAt <= 0f)
        {
            return;
        }

        if (Time.time >= breakEndsAt)
        {
            CompleteBreak();
            return;
        }

        float breakDuration = breakEndsAt - breakStartedAt;
        float breakProgress = breakDuration > 0f
            ? Mathf.Clamp01((Time.time - breakStartedAt) / breakDuration)
            : 1f;
        breakProgressOverlay.rectTransform.anchorMax = new Vector2(1f, breakProgress);
    }

    public void RandomizeStats()
    {
        do
        {
            efficiency = rnd.Next(-3, 4);
            intelligence = rnd.Next(-3, 4);
            people = rnd.Next(-3, 4);
            tech = rnd.Next(-3, 4);
            breakLength = rnd.Next(-3, 0);
        }
        while (((efficiency > 0 ? 1 : 0) +
               (intelligence > 0 ? 1 : 0) +
               (people > 0 ? 1 : 0) +
               (tech > 0 ? 1 : 0) +
               (breakLength > 0 ? 1 : 0) < 2) || efficiency == 0 || intelligence == 0 || people == 0 || tech == 0);

        if (employeeNameText == null)
        {
            Debug.LogError("Employee card requires an employee name TextMeshProUGUI reference.", this);
        }
        else
        {
            employeeNameText.text = MouseNames[UnityEngine.Random.Range(0, MouseNames.Length)];
        }

        UpdateCvText();
    }

    public float GetWorkSpeedMultiplier(EmployeeSkill relevantSkills)
    {
        int relevantRanks = 0;
        if ((relevantSkills & EmployeeSkill.Efficiency) != 0)
        {
            relevantRanks += efficiency;
        }

        if ((relevantSkills & EmployeeSkill.Intelligence) != 0)
        {
            relevantRanks += intelligence;
        }

        if ((relevantSkills & EmployeeSkill.People) != 0)
        {
            relevantRanks += people;
        }

        if ((relevantSkills & EmployeeSkill.Tech) != 0)
        {
            relevantRanks += tech;
        }

        return Mathf.Max(0f, 1f + relevantRanks * SpeedMultiplierPerRank);
    }

    public bool HasPositiveSkill(EmployeeSkill relevantSkills)
    {
        if (relevantSkills == EmployeeSkill.None)
        {
            return true;
        }

        return ((relevantSkills & EmployeeSkill.Efficiency) != 0 && efficiency > 0) ||
               ((relevantSkills & EmployeeSkill.Intelligence) != 0 && intelligence > 0) ||
               ((relevantSkills & EmployeeSkill.People) != 0 && people > 0) ||
               ((relevantSkills & EmployeeSkill.Tech) != 0 && tech > 0);
    }

    public void EnsurePeopleRankAtLeastOne()
    {
        if (people < 1)
        {
            people = 1;
            UpdateCvText();
        }
    }

    private void UpdateCvText()
    {
        if (cvText == null)
        {
            TextMeshProUGUI[] textComponents = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI textComponent in textComponents)
            {
                if (textComponent.text.StartsWith("CV:", System.StringComparison.Ordinal))
                {
                    cvText = textComponent;
                    break;
                }
            }
        }

        if (cvText == null)
        {
            Debug.LogError("Employee card requires a CV TextMeshProUGUI child.", this);
            return;
        }

        cvText.fontSize = CvFontSize;
        cvText.enableAutoSizing = false;
        cvText.fontStyle = FontStyles.Normal;
        cvText.alignment = TextAlignmentOptions.TopLeft;
        cvText.textWrappingMode = TextWrappingModes.Normal;
        cvText.text = string.Format(
            "CV:\nefficieny {0}\nsmort {1}\npepol {2}\ntek skills {3}\nbrek lengt {4}",
            FormatStat(efficiency),
            FormatStat(intelligence),
            FormatStat(people),
            FormatStat(tech),
            FormatStat(breakLength));
    }

    private static string FormatStat(int value)
    {
        return value == 0 ? "0" : new string(value > 0 ? '+' : '-', Mathf.Abs(value));
    }

    public bool TryInterruptBreak()
    {
        if (breakEndsAt <= 0f)
        {
            return false;
        }

        if (Time.time >= breakEndsAt)
        {
            CompleteBreak();
            return false;
        }

        ClearBreak();
        return true;
    }

    public void FinishTask(Action onBreakCompleted)
    {
        interruptedBreakOverlay.gameObject.SetActive(false);
        TasksCompleted++;
        breakCompletedCallback = onBreakCompleted;
        breakStartedAt = Time.time;
        breakEndsAt = breakStartedAt - (breakLength * 3);
        breakProgressOverlay.rectTransform.anchorMax = new Vector2(1f, 0f);
        breakProgressOverlay.gameObject.SetActive(true);
        Debug.Log($"Timer begin at {Time.time}. Break ends at: {breakEndsAt}");
    }

    public void DoubleBreakPayback()
    {
        breakPaybackMultiplier = 2f;
    }

    private void CreateBreakProgressOverlay()
    {
        GameObject overlayObject = new GameObject(
            "Break Progress Overlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage));
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.SetParent(transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = new Vector2(1f, 0f);
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.SetAsLastSibling();

        breakProgressOverlay = overlayObject.GetComponent<RawImage>();
        breakProgressOverlay.texture = Texture2D.whiteTexture;
        breakProgressOverlay.color = new Color(1f, 0.72f, 0.08f, BreakOverlayAlpha);
        breakProgressOverlay.raycastTarget = false;
        overlayObject.SetActive(false);
    }

    public void ShowInterruptedBreakOverlay()
    {
        interruptedBreakOverlay.gameObject.SetActive(true);
    }

    private void CreateInterruptedBreakOverlay()
    {
        GameObject overlayObject = new GameObject(
            "Interrupted Break Overlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage));
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.SetParent(transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.SetAsLastSibling();

        interruptedBreakOverlay = overlayObject.GetComponent<RawImage>();
        interruptedBreakOverlay.texture = Texture2D.whiteTexture;
        interruptedBreakOverlay.color = new Color(1f, 0f, 0f, InterruptedBreakOverlayAlpha);
        interruptedBreakOverlay.raycastTarget = false;
        overlayObject.SetActive(false);
    }

    private void CompleteBreak()
    {
        Action callback = breakCompletedCallback;
        ClearBreak();
        callback?.Invoke();
        Debug.Log("Complete Break");
    }

    private void ClearBreak()
    {
        breakEndsAt = 0f;
        breakCompletedCallback = null;
        breakProgressOverlay.gameObject.SetActive(false);
    }

}
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GenerateTask : MonoBehaviour
{
    private const string TaskLabelName = "TaskLabel";
    private const string SkillNamePath = "TaskCategory/SkillName";
    private const float TaskSpawnDelayRange = 10f;
    private const float TaskSpawnDelayReductionPerHire = 1f;
    private const float MinimumTaskSpawnDelay = 3f;
    private const float InitialTaskSpawnDelay = 15f;
    private const float TaskSpawnDelayReductionPerRound = 2f;
    private const float DayDurationSeconds = 120f;
    private const float TaskGenerationDurationSeconds = 90f;
    private const int MaximumDayCount = 5;
    private const float DayDisplayDurationSeconds = 3f;

    private GameObject dayCanvas;

    private static readonly string[] DayNames =
    {
        "Monday",
        "Tuesday",
        "Wednesday",
        "Thursday",
        "Friday"
    };

    private sealed class TaskDefinition
    {
        public readonly string Name;
        public readonly EmployeeSkill RelevantSkills;
        public readonly int RequiredEmployeeCount;
        public readonly bool ScaleEmployeeCountWithRound;

        public TaskDefinition(
            string name,
            EmployeeSkill relevantSkills,
            int requiredEmployeeCount = 1,
            bool scaleEmployeeCountWithRound = false)
        {
            Name = name;
            RelevantSkills = relevantSkills;
            RequiredEmployeeCount = requiredEmployeeCount;
            ScaleEmployeeCountWithRound = scaleEmployeeCountWithRound;
        }
    }

    private static readonly TaskDefinition[] TaskDefinitions =
    {
        new TaskDefinition("techie support", EmployeeSkill.Tech | EmployeeSkill.Efficiency),
        new TaskDefinition("ringring clients", EmployeeSkill.People),
        new TaskDefinition("manging database", EmployeeSkill.Intelligence | EmployeeSkill.Tech),
        new TaskDefinition("get moar paper", EmployeeSkill.None),
        new TaskDefinition("fix da printer", EmployeeSkill.Tech | EmployeeSkill.Intelligence),
        new TaskDefinition("calling investirs", EmployeeSkill.Intelligence | EmployeeSkill.People),
        new TaskDefinition("go to meeting", EmployeeSkill.Efficiency | EmployeeSkill.People, 2, true),
        new TaskDefinition("trade stoks", EmployeeSkill.Intelligence | EmployeeSkill.People)
    };

    private static readonly TaskDefinition HireMouseTask =
        new TaskDefinition("hire a mouse", EmployeeSkill.People);

    private int previousTaskIndex = -1;
    private int consecutiveTaskCount;
    private int tasksSpawned;
    private int currentDay = 1;
    private float currentMinimumTaskSpawnDelay = InitialTaskSpawnDelay;
    private float dayStartedAt;
    private Coroutine taskSpawningCoroutine;
    private bool hadTasksOnScreen;
    private bool taskGenerationStopped;
    private bool dayEnding;
    private bool gameCompleted;
    private TextMeshProUGUI dayLabel;
    private Coroutine dayDisplayCoroutine;

    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;
    public Slider moneySlider;
    public Slider moralsSlider;
    public GenerateEmployee employeeGenerator;

    private void Start()
    {
        InitializeDayDisplay();
        dayStartedAt = Time.time;
        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
    }

    private void Update()
    {
        if (gameCompleted || dayEnding)
        {
            return;
        }

        if (contentPanel == null)
        {
            return;
        }

        float dayElapsed = Time.time - dayStartedAt;
        if (!taskGenerationStopped && dayElapsed >= TaskGenerationDurationSeconds)
        {
            StopTaskGeneration();
        }

        if (dayElapsed >= DayDurationSeconds)
        {
            EndDay();
            return;
        }

        if (HasActiveTask())
        {
            hadTasksOnScreen = true;
            return;
        }

        if (!hadTasksOnScreen || taskGenerationStopped)
        {
            return;
        }

        hadTasksOnScreen = false;
        if (taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
        }

        hadTasksOnScreen = SpawnTask();
        if (!taskGenerationStopped)
        {
            taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        }
    }

    private IEnumerator SpawnTasksAutomatically()
    {
        while (!gameCompleted && !dayEnding && !taskGenerationStopped)
        {
            yield return new WaitForSeconds(Random.Range(
                currentMinimumTaskSpawnDelay,
                currentMinimumTaskSpawnDelay + TaskSpawnDelayRange));
            if (Time.time - dayStartedAt >= TaskGenerationDurationSeconds)
            {
                StopTaskGeneration();
                yield break;
            }

            if (!gameCompleted && !dayEnding && SpawnTask())
            {
                hadTasksOnScreen = true;
            }
        }
    }

    public void ReduceTaskSpawnDelay()
    {
        float reducedMinimumDelay = Mathf.Max(
            MinimumTaskSpawnDelay,
            currentMinimumTaskSpawnDelay - TaskSpawnDelayReductionPerHire);
        if (Mathf.Approximately(reducedMinimumDelay, currentMinimumTaskSpawnDelay))
        {
            return;
        }
        Debug.Log($"Reduced Task Spawn Delay from {currentMinimumTaskSpawnDelay} to {reducedMinimumDelay}");
        currentMinimumTaskSpawnDelay = reducedMinimumDelay;
        if (!taskGenerationStopped && !dayEnding && taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
            taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        }

    }

    public void IncreaseTaskSpawnDelay()
    {
        float reducedMinimumDelay = Mathf.Max(
            MinimumTaskSpawnDelay,
            currentMinimumTaskSpawnDelay + TaskSpawnDelayReductionPerHire);
        if (Mathf.Approximately(reducedMinimumDelay, currentMinimumTaskSpawnDelay))
        {
            return;
        }
        Debug.Log($"Increased Task Spawn Delay from {currentMinimumTaskSpawnDelay} to {reducedMinimumDelay}");
        currentMinimumTaskSpawnDelay = reducedMinimumDelay;
        if (!taskGenerationStopped && !dayEnding && taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
            taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        }
    }


    private bool SpawnTask()
    {
        if (scrollRect == null || contentPanel == null || itemPrefab == null ||
            moneySlider == null || moralsSlider == null)
        {
            Debug.LogError("Missing task, scroll, or outcome slider references. Assign them in the Inspector.");
            return false;
        }

        int nextTaskNumber = tasksSpawned + 1;
        int activeEmployeeCount = GenerateEmployee.GetActiveEmployeeCount();
        bool isHireMouseTask = currentDay == 1 &&
            activeEmployeeCount < GenerateEmployee.MaximumEmployeeCount &&
            nextTaskNumber % 5 == 0;
        if (isHireMouseTask && employeeGenerator == null)
        {
            employeeGenerator = FindAnyObjectByType<GenerateEmployee>();
        }

        if (isHireMouseTask && employeeGenerator == null)
        {
            Debug.LogError("The scheduled 'hire a mouse' task requires a GenerateEmployee reference.", this);
            return false;
        }

        GameObject newItem = Instantiate(itemPrefab, contentPanel);
        TaskCompletion taskCompletion = newItem.GetComponent<TaskCompletion>();
        if (taskCompletion == null)
        {
            Debug.LogError("The task prefab must have a TaskCompletion component.", newItem);
            Destroy(newItem);
            return false;
        }

        taskCompletion.ConfigureOutcomeSliders(moneySlider, moralsSlider);
        taskCompletion.ConfigureRoundDifficulty(currentDay);
        TaskDefinition taskDefinition;
        if (isHireMouseTask)
        {
            taskDefinition = HireMouseTask;
            taskCompletion.ConfigureEmployeeReward(employeeGenerator, this);
            previousTaskIndex = -1;
            consecutiveTaskCount = 0;
        }
        else
        {
            taskDefinition = SelectTaskDefinition();
        }

        taskCompletion.ConfigureTaskSkills(taskDefinition.RelevantSkills);
        int requiredEmployeeCount = taskDefinition.ScaleEmployeeCountWithRound
            ? Mathf.Max(taskDefinition.RequiredEmployeeCount, currentDay)
            : taskDefinition.RequiredEmployeeCount;
        taskCompletion.ConfigureRequiredEmployeeCount(requiredEmployeeCount);

        Transform taskLabelTransform = newItem.transform.Find(TaskLabelName);
        TextMeshProUGUI taskLabel = taskLabelTransform != null
            ? taskLabelTransform.GetComponent<TextMeshProUGUI>()
            : null;
        if (taskLabel == null)
        {
            Debug.LogError("The task prefab must have a TaskLabel TextMeshProUGUI child.", newItem);
        }
        else
        {
            taskLabel.text = taskDefinition.Name;
        }

        Transform skillNameTransform = newItem.transform.Find(SkillNamePath);
        TextMeshProUGUI skillName = skillNameTransform != null
            ? skillNameTransform.GetComponent<TextMeshProUGUI>()
            : null;
        if (skillName == null)
        {
            Debug.LogError("The task prefab must have a SkillName TextMeshProUGUI under TaskCategory.", newItem);
        }
        else
        {
            skillName.text = GetSkillDisplayName(taskDefinition.RelevantSkills);
        }

        tasksSpawned = nextTaskNumber;
        Debug.Log("task is spawned");

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);

        Canvas.ForceUpdateCanvases();
        return true;
    }

    private void StopTaskGeneration()
    {
        taskGenerationStopped = true;
        if (taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
            taskSpawningCoroutine = null;
        }
    }

    private void EndDay()
    {
        dayEnding = true;
        StopTaskGeneration();

        TaskCompletion[] activeTasks = contentPanel.GetComponentsInChildren<TaskCompletion>(true);
        foreach (TaskCompletion task in activeTasks)
        {
            if (task != null && task.gameObject.activeInHierarchy)
            {
                task.EndDay();
            }
        }

        float moneyStatus = GetSliderStatus(moneySlider);
        float moralsStatus = GetSliderStatus(moralsSlider);
        int score = Mathf.RoundToInt((moneyStatus + moralsStatus) * 50f);
        string resultDialogue = GetDayResultDialogue(moneyStatus, moralsStatus, score);
        DialogueManager dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager == null)
        {
            Debug.LogWarning("No DialogueManager found to show the end-of-day results.", this);
            AdvanceToNextDay();
            return;
        }

        dialogueManager.ShowDialogue(resultDialogue, DialogueManager.Speaker.Hawk);
        StartCoroutine(WaitForResultsDialogue(dialogueManager));
    }

    private IEnumerator WaitForResultsDialogue(DialogueManager dialogueManager)
    {
        yield return null;
        while (dialogueManager != null && dialogueManager.IsDialogueActive)
        {
            yield return null;
        }

        AdvanceToNextDay();
    }

    private void AdvanceToNextDay()
    {
        if (currentDay >= MaximumDayCount)
        {
            gameCompleted = true;
            Debug.Log("All five days completed.", this);
            return;
        }

        currentDay++;
        tasksSpawned = 0;
        previousTaskIndex = -1;
        consecutiveTaskCount = 0;
        hadTasksOnScreen = false;
        taskGenerationStopped = false;
        dayEnding = false;

        currentMinimumTaskSpawnDelay = Mathf.Max(
            MinimumTaskSpawnDelay,
            InitialTaskSpawnDelay - (currentDay - 1) * TaskSpawnDelayReductionPerRound);
        moneySlider.value = Mathf.Lerp(moneySlider.minValue, moneySlider.maxValue, 0.5f);
        moralsSlider.value = Mathf.Lerp(moralsSlider.minValue, moralsSlider.maxValue, 0.5f);
        dayStartedAt = Time.time;
        UpdateDayDisplay();

        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        Debug.Log($"Starting day {currentDay} of {MaximumDayCount}.", this);
    }

    private void InitializeDayDisplay()
    {
        foreach (Canvas sceneCanvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (sceneCanvas.gameObject.name == "Day Canvas" &&
                sceneCanvas.gameObject.scene == gameObject.scene)
            {
                dayCanvas = sceneCanvas.gameObject;
                break;
            }
        }

        if (dayCanvas == null)
        {
            Debug.LogError("Could not find the Day Canvas object in the scene.", this);
            return;
        }

        RectTransform dayCanvasRect = dayCanvas.GetComponent<RectTransform>();
        if (dayCanvasRect == null)
        {
            Debug.LogError("The Day Canvas object requires a RectTransform.", dayCanvas);
            return;
        }

        dayCanvasRect.anchorMin = new Vector2(0.5f, 1f);
        dayCanvasRect.anchorMax = new Vector2(0.5f, 1f);
        dayCanvasRect.pivot = new Vector2(0.5f, 1f);
        dayCanvasRect.anchoredPosition = new Vector2(0f, -16f);
        dayCanvasRect.sizeDelta = new Vector2(220f, 64f);
        dayCanvasRect.localScale = Vector3.one;

        dayLabel = dayCanvas.GetComponent<TextMeshProUGUI>();
        if (dayLabel == null)
        {
            dayLabel = dayCanvas.AddComponent<TextMeshProUGUI>();
        }

        dayLabel.alignment = TextAlignmentOptions.Center;
        dayLabel.fontSize = 300f;
        dayLabel.fontStyle = FontStyles.Bold;
        dayLabel.textWrappingMode = TextWrappingModes.NoWrap;
        dayLabel.raycastTarget = false;
        UpdateDayDisplay();
    }

    private void UpdateDayDisplay()
    {
        if (dayCanvas == null)
        {
            return;
        }

        dayCanvas.SetActive(true);
        if (dayLabel != null && currentDay >= 1 && currentDay <= DayNames.Length)
        {
            dayLabel.text = DayNames[currentDay - 1];
        }

        if (dayDisplayCoroutine != null)
        {
            StopCoroutine(dayDisplayCoroutine);
        }

        dayDisplayCoroutine = StartCoroutine(HideDayDisplayAfterDelay());
    }

    private IEnumerator HideDayDisplayAfterDelay()
    {
        yield return new WaitForSecondsRealtime(DayDisplayDurationSeconds);
        if (dayCanvas != null)
        {
            dayCanvas.SetActive(false);
        }

        dayDisplayCoroutine = null;
    }

    private string GetDayResultDialogue(float moneyStatus, float moralsStatus, int score)
    {
        string statusLine;
        if (moneyStatus >= 0.75f && moralsStatus >= 0.75f)
        {
            statusLine = "Strong profits and a motivated team. Excellent work.";
        }
        else if (moneyStatus >= 0.75f && moralsStatus <= 0.35f)
        {
            statusLine = "Profits are up, but the mice are worn down. We need to improve morale.";
        }
        else if (moneyStatus <= 0.35f && moralsStatus >= 0.75f)
        {
            statusLine = "The team is doing well, but profits need attention tomorrow.";
        }
        else if (moneyStatus <= 0.35f && moralsStatus <= 0.35f)
        {
            statusLine = "A rough day. Both profits and morale need serious work.";
        }
        else
        {
            statusLine = "An uneven day. Keep balancing profits with the team's morale.";
        }

        return $"Day {currentDay} results: {score}/100. {statusLine}";
    }

    private static float GetSliderStatus(Slider slider)
    {
        return slider != null
            ? Mathf.InverseLerp(slider.minValue, slider.maxValue, slider.value)
            : 0f;
    }

    private bool HasActiveTask()
    {
        for (int i = 0; i < contentPanel.childCount; i++)
        {
            Transform child = contentPanel.GetChild(i);
            if (child.gameObject.activeInHierarchy && child.GetComponent<TaskCompletion>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private TaskDefinition SelectTaskDefinition()
    {
        bool excludePreviousTask = consecutiveTaskCount >= 2 && TaskDefinitions.Length > 1;
        int availableTaskCount = TaskDefinitions.Length - (excludePreviousTask ? 1 : 0);
        int selectedTaskIndex = Random.Range(0, availableTaskCount);
        if (excludePreviousTask && selectedTaskIndex >= previousTaskIndex)
        {
            selectedTaskIndex++;
        }

        if (selectedTaskIndex == previousTaskIndex)
        {
            consecutiveTaskCount++;
        }
        else
        {
            previousTaskIndex = selectedTaskIndex;
            consecutiveTaskCount = 1;
        }

        return TaskDefinitions[selectedTaskIndex];
    }

    private static string GetSkillDisplayName(EmployeeSkill skills)
    {
        if (skills == EmployeeSkill.None)
        {
            return "Any";
        }

        List<string> skillNames = new List<string>();
        if ((skills & EmployeeSkill.Efficiency) != 0)
        {
            skillNames.Add("efficieny");
        }

        if ((skills & EmployeeSkill.Intelligence) != 0)
        {
            skillNames.Add("smort");
        }

        if ((skills & EmployeeSkill.People) != 0)
        {
            skillNames.Add("pepol");
        }

        if ((skills & EmployeeSkill.Tech) != 0)
        {
            skillNames.Add("tek");
        }

        return string.Join(" or ", skillNames);
    }
}
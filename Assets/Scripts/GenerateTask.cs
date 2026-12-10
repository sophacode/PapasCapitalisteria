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
    private const float FirstRoundHireTaskProbability = 0.25f;
    private const float LastRoundHireTaskProbability = 0.1f;
    private const float DayDurationSeconds = 120f;
    private const int MaximumDayCount = 5;
    private const float DayDisplayDurationSeconds = 3f;
    private const string DayLabelObjectName = "Day Label";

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
        new TaskDefinition("mange datbase", EmployeeSkill.Intelligence | EmployeeSkill.Tech),
        new TaskDefinition("get moar paper", EmployeeSkill.None),
        new TaskDefinition("fix da printer", EmployeeSkill.Tech | EmployeeSkill.Intelligence),
        new TaskDefinition("calling investirs", EmployeeSkill.Intelligence | EmployeeSkill.People),
        new TaskDefinition("go to meeting", EmployeeSkill.Efficiency | EmployeeSkill.People, 2, true),
        new TaskDefinition("trade stonks", EmployeeSkill.Intelligence | EmployeeSkill.People),
        new TaskDefinition("read da ee-mails", EmployeeSkill.None),
        new TaskDefinition("count staplez", EmployeeSkill.Intelligence),
        new TaskDefinition("fix the computah", EmployeeSkill.Tech | EmployeeSkill.Intelligence),
        new TaskDefinition("organise fials", EmployeeSkill.Efficiency)
    };

    private static readonly TaskDefinition HireMouseTask =
        new TaskDefinition("hire a mouse", EmployeeSkill.People);
    private static readonly TaskDefinition PizzaPartyTask =
        new TaskDefinition("PIZZA PARTY!", EmployeeSkill.None);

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
    private bool dayResultsStarted;
    private bool gameCompleted;
    private bool pizzaPartySpawned;
    private bool firstMissedTaskDialogueShown;
    private bool dayTimerPaused;
    private bool suppressSliderDialogues;
    private TextMeshProUGUI dayLabel;
    private Coroutine dayDisplayCoroutine;
    private float dayTimerPausedAt;
    private float previousMoneyStatus;
    private float previousMoralsStatus;

    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;
    public Slider moneySlider;
    public Slider moralsSlider;
    public GenerateEmployee employeeGenerator;

    private void Start()
    {
        dayStartedAt = Time.time;
        InitializeDayDisplay();
        ApplyDayStartSliderCaps();
        previousMoneyStatus = GetSliderStatus(moneySlider);
        previousMoralsStatus = GetSliderStatus(moralsSlider);
        if (moneySlider != null)
        {
            moneySlider.onValueChanged.AddListener(OnMoneySliderChanged);
        }

        if (moralsSlider != null)
        {
            moralsSlider.onValueChanged.AddListener(OnMoralsSliderChanged);
        }

        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
    }

    private void OnDestroy()
    {
        if (moneySlider != null)
        {
            moneySlider.onValueChanged.RemoveListener(OnMoneySliderChanged);
        }

        if (moralsSlider != null)
        {
            moralsSlider.onValueChanged.RemoveListener(OnMoralsSliderChanged);
        }
    }

    private void Update()
    {
        if (gameCompleted)
        {
            return;
        }

        if (contentPanel == null)
        {
            return;
        }

        if ((moneySlider != null && moneySlider.value <= moneySlider.minValue) ||
            (moralsSlider != null && moralsSlider.value <= moralsSlider.minValue))
        {
            gameCompleted = true;
            StopTaskGeneration();
            EndGame.LoadEnding(
                false,
                GetSliderStatus(moneySlider),
                GetSliderStatus(moralsSlider));
            return;
        }

        float dayElapsed = GetDayElapsedTime();
        if (!taskGenerationStopped && dayElapsed >= DayDurationSeconds)
        {
            StopTaskGeneration();
            dayEnding = true;
        }

        if (dayEnding)
        {
            if (!dayResultsStarted && !HasActiveTask())
            {
                ShowDayResults();
            }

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
            if (GetDayElapsedTime() >= DayDurationSeconds)
            {
                StopTaskGeneration();
                dayEnding = true;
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
        bool isPizzaPartyTask = currentDay == MaximumDayCount && !pizzaPartySpawned;
        float roundProgress = (currentDay - 1f) / (MaximumDayCount - 1f);
        float hireTaskProbability = Mathf.Lerp(
            FirstRoundHireTaskProbability,
            LastRoundHireTaskProbability,
            roundProgress);
        bool isHireMouseTask = !isPizzaPartyTask &&
            activeEmployeeCount < GenerateEmployee.GetMaximumEmployeeCountForDay(currentDay) &&
            Random.value < hireTaskProbability;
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
        taskCompletion.ConfigureTaskSpawner(this);
        TaskDefinition taskDefinition;
        if (isPizzaPartyTask)
        {
            taskDefinition = PizzaPartyTask;
            taskCompletion.ConfigurePizzaParty(activeEmployeeCount);
            pizzaPartySpawned = true;
            previousTaskIndex = -1;
            consecutiveTaskCount = 0;
        }
        else if (isHireMouseTask)
        {
            taskDefinition = HireMouseTask;
            taskCompletion.ConfigureEmployeeReward(
                employeeGenerator,
                this,
                GenerateEmployee.GetMaximumEmployeeCountForDay(currentDay));
            previousTaskIndex = -1;
            consecutiveTaskCount = 0;
        }
        else
        {
            taskDefinition = SelectTaskDefinition();
        }

        bool useAndForSkillRequirements = currentDay >= 4 &&
            HasMultipleSkillRequirements(taskDefinition.RelevantSkills);
        taskCompletion.ConfigureTaskSkills(taskDefinition.RelevantSkills, useAndForSkillRequirements);
        int requiredEmployeeCount = isPizzaPartyTask
            ? activeEmployeeCount
            : taskDefinition.ScaleEmployeeCountWithRound
                ? Mathf.Max(2, Mathf.Min(currentDay, activeEmployeeCount))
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
            skillName.text = GetSkillDisplayName(taskDefinition.RelevantSkills, useAndForSkillRequirements);
            if (taskDefinition.Name == "go to meeting")
            {
                skillName.text += $"\n<color=#C44700><b>{requiredEmployeeCount}+ people needed!</b></color>";
            }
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

    public void EnsureTaskAvailable(TaskCompletion endingTask)
    {
        if (gameCompleted || dayEnding || taskGenerationStopped || contentPanel == null)
        {
            return;
        }

        for (int i = 0; i < contentPanel.childCount; i++)
        {
            Transform child = contentPanel.GetChild(i);
            TaskCompletion activeTask = child.GetComponent<TaskCompletion>();
            if (child.gameObject.activeInHierarchy && activeTask != null && activeTask != endingTask)
            {
                return;
            }
        }

        hadTasksOnScreen = SpawnTask();
    }

    public void NotifyTaskMissed()
    {
        if (firstMissedTaskDialogueShown)
        {
            return;
        }

        firstMissedTaskDialogueShown = true;
        QueueStatusDialogue("The first missed task already cost us. Don't let this continue or you're out.", DialogueManager.Speaker.Hawk);
        QueueStatusDialogue("If you have any slackers taking their break for too long, just get them back to work.", DialogueManager.Speaker.Hawk);
    }

    private void ShowDayResults()
    {
        dayResultsStarted = true;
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

        dialogueManager.QueueDialogue(resultDialogue, DialogueManager.Speaker.Hawk);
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
            EndGame.LoadEnding(
                true,
                GetSliderStatus(moneySlider),
                GetSliderStatus(moralsSlider));
            return;
        }

        currentDay++;
        tasksSpawned = 0;
        previousTaskIndex = -1;
        consecutiveTaskCount = 0;
        hadTasksOnScreen = false;
        taskGenerationStopped = false;
        dayEnding = false;
        dayResultsStarted = false;

        currentMinimumTaskSpawnDelay = Mathf.Max(
            MinimumTaskSpawnDelay,
            InitialTaskSpawnDelay - (currentDay - 1) * TaskSpawnDelayReductionPerRound);
        ApplyDayStartSliderCaps();
        dayStartedAt = Time.time;
        UpdateDayDisplay();
        StartCoroutine(QueueDayStartTutorialAfterDisplay());

        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        Debug.Log($"Starting day {currentDay} of {MaximumDayCount}.", this);
    }

    private void OnMoneySliderChanged(float value)
    {
        float currentStatus = Mathf.InverseLerp(moneySlider.minValue, moneySlider.maxValue, value);
        if (suppressSliderDialogues)
        {
            previousMoneyStatus = currentStatus;
            return;
        }

        if (currentStatus < previousMoneyStatus)
        {
            if (previousMoneyStatus >= 0.1f && currentStatus < 0.1f)
            {
                QueueStatusDialogue("You're gonna make us bankrupt at this rate!", DialogueManager.Speaker.Hawk);
            }

            if (previousMoneyStatus >= 0.25f && currentStatus < 0.25f)
            {
                QueueStatusDialogue("Watch the profits, Frog. The investors aren't gonna be happy with this.", DialogueManager.Speaker.Hawk);
            }
        }
        else if (currentStatus > previousMoneyStatus)
        {
            if (previousMoneyStatus <= 0.75f && currentStatus > 0.75f)
            {
                QueueStatusDialogue("Look at all that money rolling in!", DialogueManager.Speaker.Hawk);
            }
            else if (previousMoneyStatus <= 0.25f && currentStatus > 0.25f)
            {
                QueueStatusDialogue("Profits are climbing.. not the highest, but not in bankruptcy territory.", DialogueManager.Speaker.Hawk);
            }
            else if (previousMoneyStatus <= 0.1f && currentStatus > 0.1f)
            {
                QueueStatusDialogue("Close call buddy, but keep watching those numbers.", DialogueManager.Speaker.Hawk);
            }
        }

        previousMoneyStatus = currentStatus;
    }

    private void OnMoralsSliderChanged(float value)
    {
        float currentStatus = Mathf.InverseLerp(moralsSlider.minValue, moralsSlider.maxValue, value);
        if (suppressSliderDialogues)
        {
            previousMoralsStatus = currentStatus;
            return;
        }

        if (currentStatus < previousMoralsStatus)
        {
            if (previousMoralsStatus >= 0.1f && currentStatus < 0.1f)
            {
                QueueStatusDialogue("Boss please, we can't keep working like this...", DialogueManager.Speaker.Mouse);
            }

            if (previousMoralsStatus >= 0.25f && currentStatus < 0.25f)
            {
                QueueStatusDialogue("Hey boss, I've been working for a while, I'd like a breather anytime now...", DialogueManager.Speaker.Mouse);
            }
        }
        else if (currentStatus > previousMoralsStatus)
        {
            if (previousMoralsStatus <= 0.75f && currentStatus > 0.75f)
            {
                QueueStatusDialogue("The office is so lively! Hawk Resources is gonna love this.", DialogueManager.Speaker.Hawk);
            }
            else if (previousMoralsStatus <= 0.25f && currentStatus > 0.25f)
            {
                QueueStatusDialogue("Thanks for listening, boss. Things are getting better around here.", DialogueManager.Speaker.Mouse);
            }
            else if (previousMoralsStatus <= 0.1f && currentStatus > 0.1f)
            {
                QueueStatusDialogue("At least we're not at rock bottom anymore.", DialogueManager.Speaker.Mouse);
            }
        }
        previousMoralsStatus = currentStatus;

    }

    private IEnumerator QueueDayStartTutorialAfterDisplay()
    {
        while (dayCanvas != null && dayCanvas.activeSelf)
        {
            yield return null;
        }

        switch (currentDay)
        {
            case 2:
                QueueStatusDialogue("Heya boss! Do you mind sending more mice to meetings? It's very lonely talking to myself.", DialogueManager.Speaker.Mouse);
                QueueStatusDialogue("You've been sitting in meetings by yourself?", DialogueManager.Speaker.Frog);
                QueueStatusDialogue("Yeah... it gets lonely in there. Maybe today you can send a few more mice?", DialogueManager.Speaker.Mouse);
                QueueStatusDialogue("I suspect tomorrow's meetings will need yet even more...", DialogueManager.Speaker.Frog);
                break;
            case 4:
                QueueStatusDialogue("You're doing well if you've gotten this far, recruit.", DialogueManager.Speaker.Hawk);
                QueueStatusDialogue("New orders from HawkQuarters say that our branch has been too relaxed lately.", DialogueManager.Speaker.Hawk);
                QueueStatusDialogue("So from here on out, tasks have higher requirements to complete.", DialogueManager.Speaker.Hawk);
                QueueStatusDialogue("Just a small change, but keep an eye on the skill requirements. Good luck!", DialogueManager.Speaker.Hawk);
                break;
            case 5:
                QueueStatusDialogue("It's pizza party day! Everyone has to join in to relax for a bit on company funds!", DialogueManager.Speaker.Mouse);
                QueueStatusDialogue("Hey, wait, I don't remember approving th-", DialogueManager.Speaker.Hawk);
                QueueStatusDialogue("Don't worry, they'll be back at work as soon as the pizza's gone.", DialogueManager.Speaker.Frog);
                QueueStatusDialogue("Awwwweee..", DialogueManager.Speaker.Mouse);
                QueueStatusDialogue("They better be.", DialogueManager.Speaker.Hawk);
                break;
        }
    }

    private void ApplyDayStartSliderCaps()
    {
        suppressSliderDialogues = true;
        ClampSliderToHalf(moneySlider);
        ClampSliderToHalf(moralsSlider);
        previousMoneyStatus = GetSliderStatus(moneySlider);
        previousMoralsStatus = GetSliderStatus(moralsSlider);
        suppressSliderDialogues = false;
    }

    private static void ClampSliderToHalf(Slider slider)
    {
        if (slider == null)
        {
            return;
        }

        float midpoint = Mathf.Lerp(slider.minValue, slider.maxValue, 0.5f);
        slider.value = Mathf.Min(slider.value, midpoint);
    }

    private void QueueStatusDialogue(string text, DialogueManager.Speaker speaker)
    {
        DialogueManager dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager != null)
        {
            dialogueManager.QueueDialogue(text, speaker);
        }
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

        Image dayCanvasImage = dayCanvas.GetComponent<Image>();
        if (dayCanvasImage == null)
        {
            dayCanvasImage = dayCanvas.AddComponent<Image>();
        }

        dayCanvasImage.raycastTarget = false;

        Transform dayLabelTransform = dayCanvas.transform.Find(DayLabelObjectName);
        if (dayLabelTransform == null)
        {
            GameObject dayLabelObject = new GameObject(
                DayLabelObjectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            dayLabelTransform = dayLabelObject.transform;
            dayLabelTransform.SetParent(dayCanvas.transform, false);
        }

        RectTransform dayLabelRect = dayLabelTransform as RectTransform;
        if (dayLabelRect != null)
        {
            dayLabelRect.anchorMin = Vector2.zero;
            dayLabelRect.anchorMax = Vector2.one;
            dayLabelRect.offsetMin = Vector2.zero;
            dayLabelRect.offsetMax = Vector2.zero;
            dayLabelRect.localScale = Vector3.one;
        }

        dayLabel = dayLabelTransform.GetComponent<TextMeshProUGUI>();
        if (dayLabel == null)
        {
            dayLabel = dayLabelTransform.gameObject.AddComponent<TextMeshProUGUI>();
        }

        dayLabel.alignment = TextAlignmentOptions.Center;
        dayLabel.fontSize = 30f;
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

        PauseDayTimer();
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

        ResumeDayTimer();
        dayDisplayCoroutine = null;
    }

    private void PauseDayTimer()
    {
        if (dayTimerPaused)
        {
            return;
        }

        dayTimerPaused = true;
        dayTimerPausedAt = Time.time;
    }

    private void ResumeDayTimer()
    {
        if (!dayTimerPaused)
        {
            return;
        }

        dayStartedAt += Time.time - dayTimerPausedAt;
        dayTimerPaused = false;
    }

    private float GetDayElapsedTime()
    {
        float elapsed = Time.time - dayStartedAt;
        if (dayTimerPaused)
        {
            elapsed -= Time.time - dayTimerPausedAt;
        }

        return Mathf.Max(0f, elapsed);
    }

    private string GetDayResultDialogue(float moneyStatus, float moralsStatus, int score)
    {
        string statusLine;
        if (moneyStatus >= 0.75f && moralsStatus >= 0.75f)
        {
            statusLine = "Strong profits and a motivated team. Excellent job - I knew you were a good choice.";
        }
        else if (moneyStatus >= 0.75f && moralsStatus <= 0.35f)
        {
            statusLine = "Profits are up, but the mice say they're a bit worn down. You might need to give them a break sometimes.";
        }
        else if (moneyStatus <= 0.35f && moralsStatus >= 0.75f)
        {
            statusLine = "Not bad. Your team is doing well, but remember, profits are everything too.";
        }
        else if (moneyStatus <= 0.35f && moralsStatus <= 0.35f)
        {
            statusLine = "Oof, looks like a rough day. Both profits and morale need serious work, or you're out.";
        }
        else
        {
            statusLine = "Not bad but your priorities seem imbalanced. Keep balancing profits with the team's morale.";
        }

        return $"It's day {currentDay}, and your review score for the day is... {score}/100. {statusLine}";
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

    private static bool HasMultipleSkillRequirements(EmployeeSkill skills)
    {
        int skillMask = (int)skills;
        return skillMask != 0 && (skillMask & (skillMask - 1)) != 0;
    }

    private static string GetSkillDisplayName(EmployeeSkill skills, bool useAnd)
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

        return string.Join(useAnd ? " and " : " or ", skillNames);
    }
}
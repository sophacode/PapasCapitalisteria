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
    private const int MaximumRoundCount = 5;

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
    private int currentRound = 1;
    private float currentMinimumTaskSpawnDelay = InitialTaskSpawnDelay;
    private Coroutine taskSpawningCoroutine;
    private bool hadTasksOnScreen;
    private bool roundCompletionPending;
    private bool gameCompleted;

    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;
    public Slider moneySlider;
    public Slider moralsSlider;
    public GenerateEmployee employeeGenerator;

    private void Start()
    {
        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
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

        if (moneySlider != null && moralsSlider != null &&
            moneySlider.value >= 1f && moralsSlider.value >= 1f)
        {
            roundCompletionPending = true;
        }

        if (HasActiveTask())
        {
            hadTasksOnScreen = true;
            return;
        }

        if (roundCompletionPending)
        {
            CompleteRound();
            return;
        }

        if (!hadTasksOnScreen)
        {
            return;
        }

        hadTasksOnScreen = false;
        if (taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
        }

        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
    }

    private IEnumerator SpawnTasksAutomatically()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(
                currentMinimumTaskSpawnDelay,
                currentMinimumTaskSpawnDelay + TaskSpawnDelayRange));
            if (!roundCompletionPending && !gameCompleted && SpawnTask())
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
        if (taskSpawningCoroutine != null)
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
        if (taskSpawningCoroutine != null)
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
        int activeEmployeeCount = FindObjectsByType<EmployeeStats>(FindObjectsSortMode.None).Length;
        int hireTaskInterval = activeEmployeeCount > 10 ? 20 : 5;
        bool isHireMouseTask = currentRound == 1 && nextTaskNumber % hireTaskInterval == 0;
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
        taskCompletion.ConfigureRoundDifficulty(currentRound);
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
            ? Mathf.Max(taskDefinition.RequiredEmployeeCount, currentRound)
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
        scrollRect.verticalNormalizedPosition = 1f; // 0 = bottom, 1 = top
        return true;
    }

    private void CompleteRound()
    {
        if (currentRound >= MaximumRoundCount)
        {
            gameCompleted = true;
            if (taskSpawningCoroutine != null)
            {
                StopCoroutine(taskSpawningCoroutine);
                taskSpawningCoroutine = null;
            }

            Debug.Log("All five rounds completed.", this);
            return;
        }

        currentRound++;
        tasksSpawned = 0;
        previousTaskIndex = -1;
        consecutiveTaskCount = 0;
        roundCompletionPending = false;
        hadTasksOnScreen = false;

        currentMinimumTaskSpawnDelay = Mathf.Max(
            MinimumTaskSpawnDelay,
            InitialTaskSpawnDelay - (currentRound - 1) * TaskSpawnDelayReductionPerRound);
        moneySlider.value = Mathf.Lerp(moneySlider.minValue, moneySlider.maxValue, 0.5f);
        moralsSlider.value = Mathf.Lerp(moralsSlider.minValue, moralsSlider.maxValue, 0.5f);

        if (taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
        }

        hadTasksOnScreen = SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        Debug.Log($"Starting round {currentRound} of {MaximumRoundCount}.", this);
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
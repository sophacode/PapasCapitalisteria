using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GenerateTask : MonoBehaviour
{
    private const string TaskLabelName = "TaskLabel";
    private const float TaskSpawnDelayRange = 10f;
    private const float TaskSpawnDelayReductionPerHire = 1f;
    private const float MinimumTaskSpawnDelay = 3f;

    private sealed class TaskDefinition
    {
        public readonly string Name;
        public readonly EmployeeSkill RelevantSkills;

        public TaskDefinition(string name, EmployeeSkill relevantSkills)
        {
            Name = name;
            RelevantSkills = relevantSkills;
        }
    }

    private static readonly TaskDefinition[] TaskDefinitions =
    {
        new TaskDefinition("techie support", EmployeeSkill.Tech | EmployeeSkill.Efficiency),
        new TaskDefinition("ringring clients", EmployeeSkill.People),
        new TaskDefinition("manging database", EmployeeSkill.Intelligence | EmployeeSkill.Tech),
        new TaskDefinition("get moar paper", EmployeeSkill.None),
        new TaskDefinition("fix da printer", EmployeeSkill.Tech),
        new TaskDefinition("calling investirs", EmployeeSkill.Intelligence | EmployeeSkill.People),
        new TaskDefinition("go to meeting", EmployeeSkill.Efficiency | EmployeeSkill.People),
        new TaskDefinition("trade stoks", EmployeeSkill.Intelligence | EmployeeSkill.People)
    };

    private static readonly TaskDefinition HireMouseTask =
        new TaskDefinition("hire a mouse", EmployeeSkill.None);

    private int previousTaskIndex = -1;
    private int consecutiveTaskCount;
    private int tasksSpawned;
    private float currentMinimumTaskSpawnDelay = 15f;
    private Coroutine taskSpawningCoroutine;

    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;
    public Slider moneySlider;
    public Slider moralsSlider;
    public GenerateEmployee employeeGenerator;

    private void Start()
    {
        SpawnTask();
        taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
    }

    private IEnumerator SpawnTasksAutomatically()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(
                currentMinimumTaskSpawnDelay,
                currentMinimumTaskSpawnDelay + TaskSpawnDelayRange));
            SpawnTask();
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

        currentMinimumTaskSpawnDelay = reducedMinimumDelay;
        if (taskSpawningCoroutine != null)
        {
            StopCoroutine(taskSpawningCoroutine);
            taskSpawningCoroutine = StartCoroutine(SpawnTasksAutomatically());
        }
    }

    private void SpawnTask()
    {
        if (scrollRect == null || contentPanel == null || itemPrefab == null ||
            moneySlider == null || moralsSlider == null)
        {
            Debug.LogError("Missing task, scroll, or outcome slider references. Assign them in the Inspector.");
            return;
        }

        int nextTaskNumber = tasksSpawned + 1;
        bool isHireMouseTask = nextTaskNumber % 5 == 0;
        if (isHireMouseTask && employeeGenerator == null)
        {
            employeeGenerator = FindAnyObjectByType<GenerateEmployee>();
        }

        if (isHireMouseTask && employeeGenerator == null)
        {
            Debug.LogError("The scheduled 'hire a mouse' task requires a GenerateEmployee reference.", this);
            return;
        }

        GameObject newItem = Instantiate(itemPrefab, contentPanel);
        TaskCompletion taskCompletion = newItem.GetComponent<TaskCompletion>();
        if (taskCompletion == null)
        {
            Debug.LogError("The task prefab must have a TaskCompletion component.", newItem);
            Destroy(newItem);
            return;
        }

        taskCompletion.ConfigureOutcomeSliders(moneySlider, moralsSlider);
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

        tasksSpawned = nextTaskNumber;
        Debug.Log("task is spawned");

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f; // 0 = bottom, 1 = top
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
}
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GenerateTask : MonoBehaviour
{
    private const string TaskLabelName = "TaskLabel";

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
        new TaskDefinition("tek support", EmployeeSkill.Tech | EmployeeSkill.Efficiency),
        new TaskDefinition("ringring clients", EmployeeSkill.People),
        new TaskDefinition("managing database", EmployeeSkill.Intelligence | EmployeeSkill.Tech),
        new TaskDefinition("stocking paper", EmployeeSkill.None),
        new TaskDefinition("fixing da printer", EmployeeSkill.Tech),
        new TaskDefinition("calling investirs", EmployeeSkill.Intelligence | EmployeeSkill.People),
        new TaskDefinition("go to meeting", EmployeeSkill.Efficiency | EmployeeSkill.People),
        new TaskDefinition("trade stoks", EmployeeSkill.Intelligence | EmployeeSkill.People)
    };

    private int previousTaskIndex = -1;
    private int consecutiveTaskCount;

    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;
    public Slider moneySlider;
    public Slider moralsSlider;

    public void AddItemOnImpulse()
    {
        if (scrollRect == null || contentPanel == null || itemPrefab == null ||
            moneySlider == null || moralsSlider == null)
        {
            Debug.LogError("Missing task, scroll, or outcome slider references. Assign them in the Inspector.");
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
        TaskDefinition taskDefinition = SelectTaskDefinition();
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
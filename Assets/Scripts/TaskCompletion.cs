using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskCompletion : MonoBehaviour
{
    private static int nextAudioTaskId;
    private static int interruptedBreakCount;
    private static readonly EmployeeSkill[] IndividualSkills =
    {
        EmployeeSkill.Efficiency,
        EmployeeSkill.Intelligence,
        EmployeeSkill.People,
        EmployeeSkill.Tech
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInterruptedBreakCount()
    {
        interruptedBreakCount = 0;
    }

    private const string CompletionScaleName = "CompletionScale";
    private const string CompletionTextName = "TaskCompleteText";
    private const string FailureTextName = "TaskFailedText";
    private const float FailedTaskMoneyLossFraction = 0.15f;
    private const float FailureFlashDuration = 1.5f;
    private const float FailureFlashInterval = 0.15f;
    private const float MinimumMoralsDeduction = 0.01f;

    [SerializeField, Min(0.1f)]
    private float secondsToCompleteWithOneSlot = 30f;

    [SerializeField, Min(0.1f)]
    private float secondsToFailUnstaffed = 60f;

    [SerializeField, Min(0f)]
    private float moneyIncreasePerCompletedTask = 0.05f;

    [SerializeField, Min(MinimumMoralsDeduction)]
    private float moralsDecreasePerCompletedTask = 0.05f;

    [SerializeField, Min(MinimumMoralsDeduction)]
    private float moralsDecreasePerInterruptedBreak = 0.05f;

    [SerializeField, Min(0f)]
    private float moralsIncreasePerFullBreak = 0.05f;

    [SerializeField, Min(0f)]
    private float destroyDelayAfterCompletion = 0.5f;

    private EmployeeSlot[] employeeSlots;
    private Slider progressSlider;
    private RectTransform redFillRect;
    private Image progressFillImage;
    private TextMeshProUGUI completionText;
    private TextMeshProUGUI failureText;
    private Slider moneySlider;
    private Slider moralsSlider;
    private GenerateEmployee employeeReward;
    private GenerateTask taskSpawner;
    private EmployeeSkill taskSkills;
    private EmployeeStats[] assignedEmployeeStats;
    private int requiredEmployeeCount = 1;
    private int audioTaskId;
    private int employeeCountLimit = GenerateEmployee.MaximumEmployeeCount;
    private bool requireDistinctSkillAssignments;
    private bool isPizzaPartyTask;
    private bool taskCompleted;
    private bool taskFailed;
    private float redProgress;

    public void ConfigureOutcomeSliders(Slider money, Slider morals)
    {
        moneySlider = money;
        moralsSlider = morals;
    }

    public void ConfigureRoundDifficulty(int round)
    {
        float difficultyMultiplier = 1f + round * 0.15f;
        secondsToCompleteWithOneSlot *= difficultyMultiplier;
        secondsToFailUnstaffed /= difficultyMultiplier;
    }

    public void ConfigureTaskSkills(EmployeeSkill skills, bool requireDistinctAssignments)
    {
        taskSkills = skills;
        requireDistinctSkillAssignments = requireDistinctAssignments;
    }

    public void ConfigureRequiredEmployeeCount(int count)
    {
        requiredEmployeeCount = Mathf.Max(1, count);
    }

    public bool CanAcceptEmployee(EmployeeStats employeeStats)
    {
        if (employeeStats == null)
        {
            Debug.LogError("Cannot check task eligibility without EmployeeStats.", this);
            return false;
        }

        return employeeStats.HasPositiveSkill(taskSkills);
    }

    public void ConfigureEmployeeReward(
        GenerateEmployee employeeGenerator,
        GenerateTask taskGenerator,
        int maximumEmployeeCount)
    {
        employeeReward = employeeGenerator;
        taskSpawner = taskGenerator;
        employeeCountLimit = maximumEmployeeCount;
    }

    public void ConfigureTaskSpawner(GenerateTask taskGenerator)
    {
        taskSpawner = taskGenerator;
    }

    public void ConfigurePizzaParty(int attendeeCount)
    {
        isPizzaPartyTask = true;
        EnsureEmployeeSlotCapacity(attendeeCount);
    }

    private void EnsureEmployeeSlotCapacity(int attendeeCount)
    {
        if (attendeeCount <= employeeSlots.Length)
        {
            return;
        }

        List<EmployeeSlot> expandedSlots = new List<EmployeeSlot>(employeeSlots);
        EmployeeSlot templateSlot = employeeSlots[0];
        for (int slotIndex = employeeSlots.Length; slotIndex < attendeeCount; slotIndex++)
        {
            GameObject slotObject = Instantiate(
                templateSlot.gameObject,
                templateSlot.transform.parent,
                false);
            slotObject.name = $"EmployeeSlot{slotIndex + 1}";
            expandedSlots.Add(slotObject.GetComponent<EmployeeSlot>());
        }

        employeeSlots = expandedSlots.ToArray();
        assignedEmployeeStats = new EmployeeStats[employeeSlots.Length];

        float spacing = 850f / (employeeSlots.Length - 1);
        for (int slotIndex = 0; slotIndex < employeeSlots.Length; slotIndex++)
        {
            RectTransform slotRect = employeeSlots[slotIndex].GetComponent<RectTransform>();
            float slotWidth = Mathf.Max(1f, slotRect.rect.width);
            float horizontalScale = Mathf.Min(
                slotRect.localScale.x,
                spacing * 0.85f / slotWidth);
            slotRect.localScale = new Vector3(horizontalScale, slotRect.localScale.y, slotRect.localScale.z);
            slotRect.anchoredPosition = new Vector2(
                -spacing * (employeeSlots.Length - 1) * 0.5f + spacing * slotIndex,
                slotRect.anchoredPosition.y);
        }
    }

    private void Awake()
    {
        if (secondsToCompleteWithOneSlot <= 0f || secondsToFailUnstaffed <= 0f)
        {
            Debug.LogError("Task completion and failure durations must be greater than zero.", this);
            enabled = false;
            return;
        }

        audioTaskId = ++nextAudioTaskId;
        employeeSlots = GetComponentsInChildren<EmployeeSlot>(true);
        assignedEmployeeStats = new EmployeeStats[employeeSlots.Length];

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
            AudioManager.SetTaskWorkLoop(audioTaskId, false);
            return;
        }

        float employeeWorkRate = 0f;
        int assignedEmployeeCount = 0;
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
                AudioManager.SetTaskWorkLoop(audioTaskId, false);
                enabled = false;
                return;
            }

            assignedEmployeeStats[assignedEmployeeCount] = employeeStats;
            assignedEmployeeCount++;
            if (employeeStats.TryInterruptBreak())
            {
                employeeStats.ShowInterruptedBreakOverlay();
                DecreaseMorals(moralsDecreasePerInterruptedBreak);
                QueueBreakInterruptedDialogue();
            }

            employeeWorkRate += employeeStats.GetWorkSpeedMultiplier(taskSkills);
        }

        if (assignedEmployeeCount < requiredEmployeeCount ||
            (requireDistinctSkillAssignments && !HasDistinctEmployeeForEachRequiredSkill(assignedEmployeeCount)))
        {
            employeeWorkRate = 0f;
        }

        float progressBeforeUpdate = progressSlider.value;
        float redProgressBeforeUpdate = redProgress;
        float progressPerSecond = employeeWorkRate / secondsToCompleteWithOneSlot;
        if (employeeWorkRate > 0f)
        {
            if (redProgress > 0f)
            {
                redProgress = Mathf.Max(0f, redProgress - progressPerSecond * Time.deltaTime);
            }
            else
            {
                progressSlider.value = Mathf.Min(
                    progressSlider.maxValue,
                    progressSlider.value + progressPerSecond * Time.deltaTime);
            }
        }
        else if (progressSlider.value > progressSlider.minValue)
        {
            progressSlider.value = Mathf.Max(
                progressSlider.minValue,
                progressSlider.value - Time.deltaTime / secondsToFailUnstaffed);
        }
        else
        {
            redProgress = Mathf.Min(1f, redProgress + Time.deltaTime / secondsToFailUnstaffed);
        }

        redFillRect.anchorMax = new Vector2(redProgress, 1f);
        bool isTaskProgressChanging =
            !Mathf.Approximately(progressSlider.value, progressBeforeUpdate) ||
            !Mathf.Approximately(redProgress, redProgressBeforeUpdate);
        AudioManager.SetTaskWorkLoop(audioTaskId, isTaskProgressChanging);

        if (progressSlider.value >= progressSlider.maxValue && !taskCompleted)
        {
            if (moneySlider == null || moralsSlider == null)
            {
                Debug.LogError("TaskCompletion requires MoneySlider and MoralsSlider references.", this);
                enabled = false;
                return;
            }

            taskCompleted = true;
            taskSpawner?.EnsureTaskAvailable(this);
            AudioManager.Play(SoundEffect.TaskCompleted);
            progressFillImage.color = new Color(1f, 0.75f, 0.1f, 1f);
            completionText.gameObject.SetActive(true);
            if (isPizzaPartyTask)
            {
                Image moneyLossFlash = ApplyMissedTaskMoneyPenalty();
                if (moneyLossFlash != null)
                {
                    StartCoroutine(FlashMoneyLoss(moneyLossFlash));
                }
            }
            else
            {
                moneySlider.value = Mathf.Clamp(
                    moneySlider.value + moneyIncreasePerCompletedTask,
                    moneySlider.minValue,
                    moneySlider.maxValue);
            }

            int completedTaskDamageStages = interruptedBreakCount / 5;
            if (completedTaskDamageStages > 0)
            {
                DecreaseMorals(completedTaskDamageStages * moralsDecreasePerCompletedTask);
            }

            foreach (EmployeeSlot slot in employeeSlots)
            {
                DraggableCard employeeCard = slot != null
                    ? slot.GetComponentInChildren<DraggableCard>(true)
                    : null;
                EmployeeStats employeeStats = employeeCard != null
                    ? employeeCard.GetComponent<EmployeeStats>()
                    : null;
                if (employeeStats != null)
                {
                    if (isPizzaPartyTask)
                    {
                        employeeStats.DoubleBreakPayback();
                    }

                    employeeStats.FinishTask(
                        CreateFullBreakReward(employeeStats.BreakPaybackMultiplier));
                }
            }
            if (employeeReward != null)
            {
                employeeReward.SpawnEmployeeCard(maximumEmployeeCount: employeeCountLimit);
                if (taskSpawner != null)
                {
                    taskSpawner.ReduceTaskSpawnDelay();
                }
            }

            StartCoroutine(DestroyAfterOutcomeDelay(GetAssignedEmployeeCards()));
        }

        if (redProgress >= 1f && employeeWorkRate <= 0f)
        {
            taskFailed = true;
            taskSpawner?.NotifyTaskMissed();
            taskSpawner?.EnsureTaskAvailable(this);
            AudioManager.Play(SoundEffect.TaskFailed);
            failureText.gameObject.SetActive(true);
            Image moneyLossFlash = ApplyMissedTaskMoneyPenalty();
            StartCoroutine(FlashFailureThenDestroy(GetAssignedEmployeeCards(), moneyLossFlash));
            return;
        }

        if ((moneySlider.value > 0.75f && moralsSlider.value > 0.75f) || (moneySlider.value + moralsSlider.value > 1.5f))
        {
            if (taskSpawner != null)
            {
                taskSpawner.ReduceTaskSpawnDelay();
            }
        }
        if (moneySlider.value < 0.25f && moralsSlider.value < 0.25f)
        {
            if (taskSpawner != null) { taskSpawner.IncreaseTaskSpawnDelay(); }
        }
    }

    private void OnDisable()
    {
        AudioManager.SetTaskWorkLoop(audioTaskId, false);
    }

    private void DecreaseMorals(float amount)
    {
        if (moralsSlider == null)
        {
            Debug.LogError("TaskCompletion requires a MoralsSlider to apply the morale deduction.", this);
            return;
        }

        moralsSlider.value = Mathf.Clamp(
            moralsSlider.value - Mathf.Max(MinimumMoralsDeduction, amount),
            moralsSlider.minValue,
            moralsSlider.maxValue);
    }

    private Image ApplyMissedTaskMoneyPenalty()
    {
        if (moneySlider == null)
        {
            Debug.LogError("TaskCompletion requires MoneySlider to apply the missed-task penalty.", this);
            return null;
        }

        float previousMoneyValue = moneySlider.value;
        float reducedMoneyValue = Mathf.Clamp(
            previousMoneyValue -
            (moneySlider.maxValue - moneySlider.minValue) * FailedTaskMoneyLossFraction,
            moneySlider.minValue,
            moneySlider.maxValue);
        moneySlider.value = reducedMoneyValue;
        return CreateLossFlash(moneySlider, previousMoneyValue, reducedMoneyValue);
    }

    private bool HasDistinctEmployeeForEachRequiredSkill(int assignedEmployeeCount)
    {
        return TryMatchRequiredSkill(0, 0, assignedEmployeeCount);
    }

    private bool TryMatchRequiredSkill(int skillIndex, int usedEmployeeMask, int assignedEmployeeCount)
    {
        while (skillIndex < IndividualSkills.Length &&
               (taskSkills & IndividualSkills[skillIndex]) == 0)
        {
            skillIndex++;
        }

        if (skillIndex >= IndividualSkills.Length)
        {
            return true;
        }

        for (int employeeIndex = 0; employeeIndex < assignedEmployeeCount; employeeIndex++)
        {
            int employeeMask = 1 << employeeIndex;
            if ((usedEmployeeMask & employeeMask) != 0 ||
                !assignedEmployeeStats[employeeIndex].HasPositiveSkill(IndividualSkills[skillIndex]))
            {
                continue;
            }

            if (TryMatchRequiredSkill(skillIndex + 1, usedEmployeeMask | employeeMask, assignedEmployeeCount))
            {
                return true;
            }
        }

        return false;
    }

    private void QueueBreakInterruptedDialogue()
    {
        interruptedBreakCount++;
        if (interruptedBreakCount != 1 && interruptedBreakCount != 3 && interruptedBreakCount != 10 && interruptedBreakCount != 12)
        {
            return;
        }

        DialogueManager dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager == null)
        {
            Debug.LogWarning("No DialogueManager found to show the interrupted-break dialogue.", this);
            return;
        }

        if (interruptedBreakCount == 1)
        {
            dialogueManager.QueueDialogue("Ummm... I'm on break right now, but hey, you're the boss..", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("Just this once, Mr Mouse. Helping the company now will benefit us all.", DialogueManager.Speaker.Frog);
            dialogueManager.QueueDialogue("Once? The last guy got fired because it was never 'just once'.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("The morale dropped so low most of us quit.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("Ah, I see. I'll do my best to keep all of your morale up.", DialogueManager.Speaker.Frog);
            dialogueManager.QueueDialogue("Helping you helps me after all.", DialogueManager.Speaker.Frog);
            dialogueManager.QueueDialogue("Yes...The last one pushed his workers to their limit, and in turn, they all quit.", DialogueManager.Speaker.Hawk);
            dialogueManager.QueueDialogue("Without workers, there's no profit, so he had to go too.", DialogueManager.Speaker.Hawk);
            dialogueManager.QueueDialogue("So don't end up like him...", DialogueManager.Speaker.Frog);
        }
        else if (interruptedBreakCount == 3)
        {
            dialogueManager.QueueDialogue("You said this was just once. I've been pulled off break two more times since then.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("You're right. I shouldn't keep asking you to give up your rest.", DialogueManager.Speaker.Frog);
            dialogueManager.QueueDialogue("Then please let me finish my break this time.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("Hawk Resources only cares about profit. Please think about just us mice too.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("I will. You deserve that time.", DialogueManager.Speaker.Frog);
        }
        else if (interruptedBreakCount == 10)
        {
            dialogueManager.QueueDialogue("Ten times now. I don't believe your promises about my breaks anymore.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("I understand. I've let you down, and I'm sorry.", DialogueManager.Speaker.Frog);
            dialogueManager.QueueDialogue("Sorry won't give us our rest back. Show us you mean it.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("I will. From now on, your breaks are yours.", DialogueManager.Speaker.Frog);
        }
        else if (interruptedBreakCount == 12)
        {
            dialogueManager.QueueDialogue("Ugh, this guy is just as bad as the last one.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("Always makes these promises of giving us our breaks and never actually gives them to us.", DialogueManager.Speaker.Mouse);
            dialogueManager.QueueDialogue("I don't know if I can work in such a toxic environment for much longer.", DialogueManager.Speaker.Mouse);
        }
    }

    private Action CreateFullBreakReward(float rewardMultiplier)
    {
        Slider targetSlider = moralsSlider;
        float increase = moralsIncreasePerFullBreak * rewardMultiplier;
        return () =>
        {
            if (targetSlider == null)
            {
                return;
            }

            targetSlider.value = Mathf.Clamp(
                targetSlider.value + increase,
                targetSlider.minValue,
                targetSlider.maxValue);
        };
    }

    private IEnumerator FlashFailureThenDestroy(
        DraggableCard[] employeesToWaitFor,
        Image moneyLossFlash)
    {
        if (moneyLossFlash != null)
        {
            yield return FlashMoneyLoss(moneyLossFlash);
        }

        while (HasEmployeeBeingDragged(employeesToWaitFor))
        {
            yield return null;
        }

        ReturnEmployeesToHome();
        Destroy(gameObject);
    }

    private IEnumerator FlashMoneyLoss(Image moneyLossFlash)
    {
        float elapsed = 0f;
        bool showRed = true;

        while (elapsed < FailureFlashDuration)
        {
            moneyLossFlash.color = showRed ? Color.red : Color.clear;
            yield return new WaitForSeconds(FailureFlashInterval);
            elapsed += FailureFlashInterval;
            showRed = !showRed;
        }

        Destroy(moneyLossFlash.gameObject);
    }

    private Image CreateLossFlash(Slider moneySlider, float previousValue, float reducedValue)
    {
        RectTransform fillRect = moneySlider.fillRect;
        RectTransform fillArea = fillRect != null ? fillRect.parent as RectTransform : null;
        if (fillArea == null)
        {
            Debug.LogError("MoneySlider requires a fill RectTransform with a parent.", this);
            return null;
        }

        float previousProgress = Mathf.InverseLerp(
            moneySlider.minValue,
            moneySlider.maxValue,
            previousValue);
        float reducedProgress = Mathf.InverseLerp(
            moneySlider.minValue,
            moneySlider.maxValue,
            reducedValue);
        if (Mathf.Approximately(previousProgress, reducedProgress))
        {
            return null;
        }

        GameObject flashObject = new GameObject(
            "Money Loss Flash",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform flashRect = flashObject.GetComponent<RectTransform>();
        flashRect.SetParent(fillArea, false);

        float lowerProgress = Mathf.Min(previousProgress, reducedProgress);
        float upperProgress = Mathf.Max(previousProgress, reducedProgress);
        switch (moneySlider.direction)
        {
            case Slider.Direction.LeftToRight:
                flashRect.anchorMin = new Vector2(lowerProgress, fillRect.anchorMin.y);
                flashRect.anchorMax = new Vector2(upperProgress, fillRect.anchorMax.y);
                flashRect.sizeDelta = new Vector2(0f, fillRect.sizeDelta.y);
                flashRect.anchoredPosition = new Vector2(0f, fillRect.anchoredPosition.y);
                break;
            case Slider.Direction.RightToLeft:
                flashRect.anchorMin = new Vector2(1f - upperProgress, fillRect.anchorMin.y);
                flashRect.anchorMax = new Vector2(1f - lowerProgress, fillRect.anchorMax.y);
                flashRect.sizeDelta = new Vector2(0f, fillRect.sizeDelta.y);
                flashRect.anchoredPosition = new Vector2(0f, fillRect.anchoredPosition.y);
                break;
            case Slider.Direction.BottomToTop:
                flashRect.anchorMin = new Vector2(fillRect.anchorMin.x, lowerProgress);
                flashRect.anchorMax = new Vector2(fillRect.anchorMax.x, upperProgress);
                flashRect.sizeDelta = new Vector2(fillRect.sizeDelta.x, 0f);
                flashRect.anchoredPosition = new Vector2(fillRect.anchoredPosition.x, 0f);
                break;
            case Slider.Direction.TopToBottom:
                flashRect.anchorMin = new Vector2(fillRect.anchorMin.x, 1f - upperProgress);
                flashRect.anchorMax = new Vector2(fillRect.anchorMax.x, 1f - lowerProgress);
                flashRect.sizeDelta = new Vector2(fillRect.sizeDelta.x, 0f);
                flashRect.anchoredPosition = new Vector2(fillRect.anchoredPosition.x, 0f);
                break;
            default:
                Debug.LogError("MoneySlider has an unsupported fill direction.", moneySlider);
                Destroy(flashObject);
                return null;
        }

        flashRect.pivot = fillRect.pivot;
        flashRect.SetAsLastSibling();

        Image flashImage = flashObject.GetComponent<Image>();
        flashImage.color = Color.clear;
        flashImage.raycastTarget = false;
        return flashImage;
    }

    private IEnumerator DestroyAfterOutcomeDelay(DraggableCard[] employeesToWaitFor)
    {
        yield return new WaitForSeconds(destroyDelayAfterCompletion);
        completionText.gameObject.SetActive(false);
        while (HasEmployeeBeingDragged(employeesToWaitFor))
        {
            yield return null;
        }

        ReturnEmployeesToHome();
        Destroy(gameObject);
    }

    private DraggableCard[] GetAssignedEmployeeCards()
    {
        DraggableCard[] assignedEmployees = new DraggableCard[employeeSlots.Length];
        for (int i = 0; i < employeeSlots.Length; i++)
        {
            if (employeeSlots[i] != null)
            {
                assignedEmployees[i] = employeeSlots[i].GetComponentInChildren<DraggableCard>(true);
            }
        }

        return assignedEmployees;
    }

    private static bool HasEmployeeBeingDragged(DraggableCard[] employees)
    {
        foreach (DraggableCard employee in employees)
        {
            if (employee != null && employee.IsBeingDragged)
            {
                return true;
            }
        }

        return false;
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
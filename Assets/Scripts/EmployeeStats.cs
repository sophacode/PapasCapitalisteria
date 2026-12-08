using System;
using TMPro;
using UnityEngine;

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

    private TextMeshProUGUI cvText;

    private int TasksCompleted = 0;
    private float breakEndsAt;
    private Action breakCompletedCallback;

    private void Awake()
    {
        RandomizeStats();
    }

    private void Update()
    {
        if (breakEndsAt > 0f && Time.time >= breakEndsAt)
        {
            CompleteBreak();
        }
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
        TasksCompleted++;
        breakCompletedCallback = onBreakCompleted;
        breakEndsAt = Time.time - (breakLength * 2);
        Debug.Log($"Timer begin at {Time.time}. Break ends at: {breakEndsAt}");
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
    }

}
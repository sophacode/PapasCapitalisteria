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

    [SerializeField, Range(-3, 3)]
    private int efficiency = 2;

    [SerializeField, Range(-3, 3)]
    private int intelligence = -1;

    [SerializeField, Range(-3, 3)]
    private int people = 1;

    [SerializeField, Range(-3, 3)]
    private int tech = 3;

    [SerializeField, Range(-3, 3)]
    private int breakLength = -3;

    private TextMeshProUGUI cvText;

    private void Awake()
    {
        RandomizeStats();
    }

    public void RandomizeStats()
    {
        do
        {
            efficiency = Random.Range(-3, 4);
            intelligence = Random.Range(-3, 4);
            people = Random.Range(-3, 4);
            tech = Random.Range(-3, 4);
            breakLength = Random.Range(-3, 4);
        }
        while ((efficiency > 0 ? 1 : 0) +
               (intelligence > 0 ? 1 : 0) +
               (people > 0 ? 1 : 0) +
               (tech > 0 ? 1 : 0) +
               (breakLength > 0 ? 1 : 0) < 2);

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
}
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

    [SerializeField, Range(-5, 5)]
    private int efficiency = 2;

    [SerializeField, Range(-5, 5)]
    private int intelligence = -1;

    [SerializeField, Range(-5, 5)]
    private int people = 1;

    [SerializeField, Range(-5, 5)]
    private int tech = 3;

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
}
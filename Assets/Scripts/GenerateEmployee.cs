using System.Collections.Generic;
using UnityEngine;

public class GenerateEmployee : MonoBehaviour
{
    private const int StartingEmployeeCount = 2;

    public GameObject employeeCardPrefab;
    public RectTransform employeeParent;

    private readonly List<Rect> reservedEmployeePositions = new List<Rect>();
    private bool employeePositionsInitialized;

    private void Start()
    {
        if (employeeCardPrefab == null || employeeParent == null)
        {
            Debug.LogError("Missing employee card prefab or employee parent reference. Assign them in the Inspector.", this);
            return;
        }

        List<DraggableCard> existingEmployees = new List<DraggableCard>();
        foreach (Transform child in employeeParent)
        {
            DraggableCard draggableCard = child.GetComponent<DraggableCard>();
            if (draggableCard != null && child.gameObject.activeSelf)
            {
                existingEmployees.Add(draggableCard);
            }
        }

        for (int i = StartingEmployeeCount; i < existingEmployees.Count; i++)
        {
            existingEmployees[i].gameObject.SetActive(false);
            Destroy(existingEmployees[i].gameObject);
        }

        bool hasPeopleSkilledStartingEmployee = false;
        int retainedEmployeeCount = Mathf.Min(StartingEmployeeCount, existingEmployees.Count);
        for (int i = 0; i < retainedEmployeeCount; i++)
        {
            DraggableCard employee = existingEmployees[i];
            if (employee == null)
            {
                continue;
            }

            EmployeeStats employeeStats = employee.GetComponent<EmployeeStats>();
            if (employeeStats != null && employeeStats.people >= 1)
            {
                hasPeopleSkilledStartingEmployee = true;
                break;
            }
        }

        if (!hasPeopleSkilledStartingEmployee && existingEmployees.Count > 0)
        {
            existingEmployees[0].GetComponent<EmployeeStats>().EnsurePeopleRankAtLeastOne();
            hasPeopleSkilledStartingEmployee = true;
        }

        reservedEmployeePositions.Clear();
        employeePositionsInitialized = false;
        InitializeEmployeePositionReservations();

        for (int i = existingEmployees.Count; i < StartingEmployeeCount; i++)
        {
            bool ensurePeopleSkill = !hasPeopleSkilledStartingEmployee;
            SpawnEmployeeCard(ensurePeopleSkill);
            hasPeopleSkilledStartingEmployee |= ensurePeopleSkill;
        }
    }

    public void SpawnEmployeeCard(bool ensurePeopleSkill = false)
    {
        if (employeeCardPrefab == null || employeeParent == null)
        {
            Debug.LogError("Missing employee card prefab or employee parent reference. Assign them in the Inspector.", this);
            return;
        }

        InitializeEmployeePositionReservations();
        GameObject newEmployeeCard = Instantiate(employeeCardPrefab, employeeParent);
        EmployeeStats employeeStats = newEmployeeCard.GetComponent<EmployeeStats>();

        DraggableCard draggableCard = newEmployeeCard.GetComponent<DraggableCard>();
        RectTransform employeeRect = newEmployeeCard.GetComponent<RectTransform>();
        if (employeeStats == null || draggableCard == null || employeeRect == null)
        {
            Debug.LogError("Employee card prefab must have EmployeeStats, DraggableCard, and RectTransform components.", newEmployeeCard);
            Destroy(newEmployeeCard);
            return;
        }

        if (ensurePeopleSkill)
        {
            employeeStats.EnsurePeopleRankAtLeastOne();
        }

        if (!TryGetRandomEmployeePosition(employeeRect, out Vector2 homePosition))
        {
            Debug.LogError("No free space remains in the Employees canvas for another employee card.", this);
            Destroy(newEmployeeCard);
            return;
        }

        draggableCard.SetHomeAnchoredPosition(homePosition);
    }

    private void InitializeEmployeePositionReservations()
    {
        if (employeePositionsInitialized)
        {
            return;
        }

        foreach (Transform child in employeeParent)
        {
            if (!child.gameObject.activeSelf ||
                child.GetComponent<DraggableCard>() == null ||
                !(child is RectTransform rectTransform))
            {
                continue;
            }

            reservedEmployeePositions.Add(GetEmployeeCardBounds(rectTransform, rectTransform.anchoredPosition));
        }

        employeePositionsInitialized = true;
    }

    private bool TryGetRandomEmployeePosition(RectTransform employeeRect, out Vector2 position)
    {
        Rect canvasRect = employeeParent.rect;
        float halfWidth = employeeRect.rect.width * Mathf.Abs(employeeRect.localScale.x) * 0.5f + 8f;
        float halfHeight = employeeRect.rect.height * Mathf.Abs(employeeRect.localScale.y) * 0.5f + 8f;
        float minX = canvasRect.xMin + halfWidth;
        float maxX = canvasRect.xMax - halfWidth;
        float minY = canvasRect.yMin + halfHeight;
        float maxY = canvasRect.yMax - halfHeight;

        if (minX > maxX || minY > maxY)
        {
            position = Vector2.zero;
            return false;
        }

        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector2 candidate = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
            Rect candidateBounds = GetEmployeeCardBounds(employeeRect, candidate);
            bool overlapsExistingCard = false;
            foreach (Rect reservedBounds in reservedEmployeePositions)
            {
                if (candidateBounds.Overlaps(reservedBounds))
                {
                    overlapsExistingCard = true;
                    break;
                }
            }

            if (!overlapsExistingCard)
            {
                reservedEmployeePositions.Add(candidateBounds);
                position = candidate;
                return true;
            }
        }

        Debug.LogWarning("No clear employee card position was found; spawning at a random in-bounds position.", this);
        position = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
        reservedEmployeePositions.Add(GetEmployeeCardBounds(employeeRect, position));
        return true;
    }

    private static Rect GetEmployeeCardBounds(RectTransform employeeRect, Vector2 position)
    {
        float halfWidth = employeeRect.rect.width * Mathf.Abs(employeeRect.localScale.x) * 0.5f + 8f;
        float halfHeight = employeeRect.rect.height * Mathf.Abs(employeeRect.localScale.y) * 0.5f + 8f;
        return Rect.MinMaxRect(
            position.x - halfWidth,
            position.y - halfHeight,
            position.x + halfWidth,
            position.y + halfHeight);
    }
}
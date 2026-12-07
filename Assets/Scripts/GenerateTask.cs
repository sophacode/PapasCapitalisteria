using UnityEngine;
using UnityEngine.UI;

public class GenerateTask : MonoBehaviour
{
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
        Debug.Log("task is spawned");

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f; // 0 = bottom, 1 = top
    }
}
using UnityEngine;
using UnityEngine.UI;

public class GenerateTask : MonoBehaviour
{
    [Header("UI References")]
    public ScrollRect scrollRect;
    public RectTransform contentPanel;
    public GameObject itemPrefab;

    public void AddItemOnImpulse()
    {
        if (scrollRect == null || contentPanel == null || itemPrefab == null)
        {
            Debug.LogError("Missing UI references. Please assign them in the Inspector.");
            return;
        }
        Instantiate(itemPrefab, contentPanel);
        Debug.Log("task is spawned");

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);

        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 1f; // 0 = bottom, 1 = top
    }
}
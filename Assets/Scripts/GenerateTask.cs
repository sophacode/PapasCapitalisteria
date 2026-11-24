using UnityEngine;
using UnityEngine.UI;

public class GenerateTask: MonoBehaviour
{
    [Header("UI References")]
    public ScrollRect scrollRect;       // The ScrollView component
    public RectTransform contentPanel;  // The Content GameObject inside the ScrollView
    public GameObject itemPrefab;       // Prefab for new items

    /// <summary>
    /// Adds a new item to the ScrollView content and scrolls to it.
    /// </summary>
    public void AddItemOnImpulse()
    {
        if (scrollRect == null || contentPanel == null || itemPrefab == null)
        {
            Debug.LogError("Missing UI references. Please assign them in the Inspector.");
            return;
        }

        // Instantiate new item
        GameObject newItem = Instantiate(itemPrefab, contentPanel);

        // Optional: Set text or other properties
        Text itemText = newItem.GetComponentInChildren<Text>();
        if (itemText != null)
        {
            itemText.text = "New Item " + contentPanel.childCount;
        }

        // Force layout update so ScrollView knows new size
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);

        // Scroll to bottom so new item is visible
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f; // 0 = bottom, 1 = top
    }
}

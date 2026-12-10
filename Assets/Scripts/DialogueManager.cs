using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public enum Speaker
    {
        None,
        Frog,
        Mouse,
        Hawk
    }

    private struct DialogueLine
    {
        public readonly string Text;
        public readonly Speaker Speaker;
        public readonly bool DimEmployees;

        public DialogueLine(string text, Speaker speaker, bool dimEmployees = true)
        {
            Text = text;
            Speaker = speaker;
            DimEmployees = dimEmployees;
        }
    }

    [SerializeField]
    private TextMeshProUGUI dialogueText;

    [SerializeField]
    private TextMeshProUGUI speakerNameText;

    [SerializeField]
    private GameObject dialogueBox;

    [SerializeField]
    private GameObject frogImage;

    [SerializeField]
    private GameObject mouseImage;

    [SerializeField]
    private GameObject hawkImage;

    [SerializeField]
    private RectTransform employeeOverlayTarget;

    [SerializeField]
    private RectTransform taskScrollViewOverlayTarget;

    [SerializeField]
    private Color overlayColor = new Color(0f, 0f, 0f, 0.45f);

    [SerializeField, Min(1f)]
    private float charactersPerSecond = 35f;

    [SerializeField]
    private bool playOpeningDialogueOnStart = true;

    private static readonly DialogueLine[] dialogueLines =
    {
        new DialogueLine("First day in the upper management office...\n\n[Press Spacebar to continue]", Speaker.Frog),
        new DialogueLine("So different from the pond.", Speaker.Frog),
        new DialogueLine("Welcome to the real world, froggo!", Speaker.Hawk),
        new DialogueLine("You got a lot of tasks to manage over on the left, so make sure you get them all done.", Speaker.Hawk),
        new DialogueLine("It's bad for our profits.", Speaker.Hawk),
        new DialogueLine("What's all the paper on my desk?", Speaker.Frog),
        new DialogueLine("Oh them? Just some rats. They're all yours to throw at each of those tasks", Speaker.Hawk),
        new DialogueLine("THROW THEM?", Speaker.Frog),
        new DialogueLine("No, not literally of course. Drag and drop them...", Speaker.Hawk,  dimEmployees: false),
        new DialogueLine("Actually, come take a look at the papers. The + and - symbols next to each skill show which types of tasks each of the mice are able to do.", Speaker.Hawk, dimEmployees: false),
        new DialogueLine("So a mouse good at pepol, can only be assigned to pepol related tasks.", Speaker.Hawk, dimEmployees: false),
        new DialogueLine("And the more + symbols there are, the faster they can complete the task.", Speaker.Hawk, dimEmployees: false),
        new DialogueLine("Ahhh, I see. Thanks for your help.", Speaker.Frog),
        new DialogueLine("No problem. Just keep our profits up and you'll do just fine.", Speaker.Hawk),
        new DialogueLine("Okay. So make profit, make the boss happy.", Speaker.Frog),
        new DialogueLine("Just gotta drag and drop them onto tasks. Seems simple enough.", Speaker.Frog)
    };

    private readonly Queue<DialogueLine> pendingDialogues = new Queue<DialogueLine>();
    private Image employeeDimOverlay;
    private Image taskScrollViewDimOverlay;
    private int currentLineIndex;
    private int dialogueOpenedFrame;
    private int lastAdvanceFrame = -1;
    private int charactersToReveal;
    private float revealedCharacters;
    private float previousTimeScale;
    private bool dialogueActive;
    private bool isTyping;
    private bool usingDialogueSequence;
    private bool invalidTaskAssignmentDialogueShown;
    private DialogueLine[] activeDialogueLines;
    private Action dialogueSequenceCompleted;

    public bool IsDialogueActive => dialogueActive;

    private void Awake()
    {
        if (dialogueBox == null)
        {
            GameObject dialogueBoxObject = GameObject.Find("DialogueBox");
            if (dialogueBoxObject != null)
            {
                dialogueBox = dialogueBoxObject;
            }
        }

        if (dialogueText == null && dialogueBox != null)
        {
            Transform dialogueTransform = FindDirectChild(dialogueBox.transform, "dialogue");
            if (dialogueTransform != null)
            {
                dialogueText = dialogueTransform.GetComponent<TextMeshProUGUI>();
            }
        }

        if (speakerNameText == null && dialogueBox != null)
        {
            Transform nameTransform = FindDirectChild(dialogueBox.transform, "Name");
            if (nameTransform != null)
            {
                speakerNameText = nameTransform.GetComponent<TextMeshProUGUI>();
            }
        }

        if (dialogueText == null)
        {
            dialogueText = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (dialogueBox == null && dialogueText != null)
        {
            dialogueBox = dialogueText.gameObject;
        }

        GameObject storyObject = GameObject.Find("Story");
        if (storyObject != null)
        {
            Transform storyTransform = storyObject.transform;
            if (frogImage == null)
            {
                frogImage = FindDirectChild(storyTransform, "Frog")?.gameObject;
            }

            if (mouseImage == null)
            {
                mouseImage = FindDirectChild(storyTransform, "Mouse")?.gameObject;
            }

            if (hawkImage == null)
            {
                hawkImage = FindDirectChild(storyTransform, "Hawk")?.gameObject;
            }
        }

        if (employeeOverlayTarget == null)
        {
            GameObject employeesObject = GameObject.Find("Employees");
            if (employeesObject != null)
            {
                employeeOverlayTarget = employeesObject.GetComponent<RectTransform>();
            }
        }

        if (taskScrollViewOverlayTarget == null)
        {
            GameObject taskScrollViewObject = GameObject.Find("TaskScrollView");
            if (taskScrollViewObject != null)
            {
                taskScrollViewOverlayTarget = taskScrollViewObject.GetComponent<RectTransform>();
            }
        }

        employeeDimOverlay = employeeOverlayTarget != null
            ? CreateDimOverlay(employeeOverlayTarget, "Employee Dialogue Overlay")
            : null;
        taskScrollViewDimOverlay = taskScrollViewOverlayTarget != null
            ? CreateDimOverlay(taskScrollViewOverlayTarget, "Task Scroll View Dialogue Overlay")
            : null;

        if (dialogueBox != null)
        {
            dialogueBox.SetActive(true);
        }

        if (dialogueText != null)
        {
            dialogueText.text = string.Empty;
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        if (speakerNameText != null)
        {
            speakerNameText.text = string.Empty;
        }

        HideSpeakerImages();
    }

    private void Start()
    {
        if (playOpeningDialogueOnStart && dialogueLines.Length > 0)
        {
            StartDialogue();
        }
    }

    private void Update()
    {
        if (!dialogueActive)
        {
            return;
        }

        if (Time.frameCount != dialogueOpenedFrame)
        {
            UpdateTypewriter();
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            AdvanceDialogue();
        }
    }

    private void OnDisable()
    {
        if (dialogueActive)
        {
            CloseDialogue();
        }
    }

    public void StartDialogue()
    {
        StartDialogueSequence(dialogueLines, null);
    }

    public void StartEndingDialogue(
        bool wasWon,
        float moneyStatus,
        float moralsStatus,
        Action onComplete)
    {
        string moneyPercent = Mathf.RoundToInt(Mathf.Clamp01(moneyStatus) * 100f) + "%";
        string moralsPercent = Mathf.RoundToInt(Mathf.Clamp01(moralsStatus) * 100f) + "%";
        DialogueLine[] endingLines;

        if (wasWon)
        {
            endingLines = new[]
            {
                new DialogueLine("Five days in the upper management office. I never thought I'd make it this far.", Speaker.Frog),
                new DialogueLine("You kept the company running. Final profits: " + moneyPercent + ". Team morale: " + moralsPercent + ".", Speaker.Hawk),
                new DialogueLine("Maybe this place isn't so different from the pond after all.", Speaker.Frog),
                new DialogueLine("You got the good ending! Congratulations, hope you enjoyed the game <3", Speaker.None),
                new DialogueLine("Press [Space] to head back to the main menu.", Speaker.None)
            };
        }
        else
        {
            bool moraleOnlyFailure = moneyStatus > 0f && moralsStatus <= 0f;
            string cause = moneyStatus <= 0f && moralsStatus <= 0f
                ? "The money is gone, and the mice have lost all hope."
                : moneyStatus <= 0f
                    ? "The company has run out of money."
                    : "The team you wore down has lost all morale. This office can't keep running. and you're being let go.";
            if (moraleOnlyFailure)
            {
                endingLines = new[]
                {
                    new DialogueLine(cause, Speaker.Mouse),
                    new DialogueLine("I'm sorry. I'll do better next time.", Speaker.Frog),
                    new DialogueLine("I'm afraid for you there won't be a next time.", Speaker.Hawk),
                    new DialogueLine("No...", Speaker.Frog),
                    new DialogueLine("NOOOOOOOOOOOOOOOOOOO!", Speaker.Frog),
                    new DialogueLine("You got the bad ending. Press [Space] to head back to the main menu and try again...", Speaker.None)
                };
            }
            else
            {
                endingLines = new[]
                {
                    new DialogueLine(cause, Speaker.Mouse),
                    new DialogueLine("We can't keep this office running like this.", Speaker.Hawk),
                    new DialogueLine("I'm sorry. I'll do better next time.", Speaker.Frog),
                    new DialogueLine("I'm afraid for you there won't be a next time.", Speaker.Hawk),
                    new DialogueLine("No...", Speaker.Frog),
                    new DialogueLine("We are going to have to let you go.", Speaker.Hawk),
                    new DialogueLine("NOOOOOOOOOOOOOOOOOOO!", Speaker.Frog),
                    new DialogueLine("You got the bad ending. Press [Space] to head back to the main menu and try again...", Speaker.None)
                };
            }
        }

        StartDialogueSequence(endingLines, onComplete);
    }

    private void StartDialogueSequence(DialogueLine[] lines, Action onComplete)
    {
        if (lines == null || lines.Length == 0)
        {
            Debug.LogError("DialogueManager requires at least one dialogue line.", this);
            return;
        }

        activeDialogueLines = lines;
        dialogueSequenceCompleted = onComplete;
        currentLineIndex = 0;
        usingDialogueSequence = true;
        DisplayDialogue(activeDialogueLines[currentLineIndex]);
    }

    public void AdvanceDialogue()
    {
        if (!dialogueActive || lastAdvanceFrame == Time.frameCount)
        {
            return;
        }

        lastAdvanceFrame = Time.frameCount;
        if (isTyping)
        {
            RevealCurrentLine();
            return;
        }

        if (!usingDialogueSequence)
        {
            CloseDialogue();
            return;
        }

        currentLineIndex++;
        if (activeDialogueLines == null || currentLineIndex >= activeDialogueLines.Length)
        {
            Action onComplete = dialogueSequenceCompleted;
            dialogueSequenceCompleted = null;
            activeDialogueLines = null;
            CloseDialogue();
            onComplete?.Invoke();
            return;
        }

        DisplayDialogue(activeDialogueLines[currentLineIndex]);
    }

    public void ShowDialogue(string text)
    {
        ShowDialogue(text, Speaker.None);
    }

    public void ShowDialogue(string text, Speaker speaker)
    {
        usingDialogueSequence = false;
        DisplayDialogue(new DialogueLine(text, speaker));
    }

    public void QueueDialogue(string text, Speaker speaker)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Debug.LogError("Cannot queue an empty dialogue line.", this);
            return;
        }

        DialogueLine line = new DialogueLine(text, speaker);
        if (dialogueActive || pendingDialogues.Count > 0)
        {
            pendingDialogues.Enqueue(line);
            return;
        }

        usingDialogueSequence = false;
        DisplayDialogue(line);
    }

    public void ShowInvalidTaskAssignmentDialogueOnce()
    {
        if (invalidTaskAssignmentDialogueShown)
        {
            return;
        }

        invalidTaskAssignmentDialogueShown = true;
        QueueDialogue("Boss, I'm not qualified for this, find another mouse.", Speaker.Mouse);
    }

    private void DisplayDialogue(DialogueLine line)
    {
        if (dialogueText == null || dialogueBox == null)
        {
            Debug.LogError("DialogueManager requires dialogue text and dialogue box references.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(line.Text))
        {
            Debug.LogError("Cannot display an empty dialogue line.", this);
            return;
        }

        if (!SetSpeaker(line.Speaker))
        {
            return;
        }

        if (!dialogueActive)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            dialogueActive = true;
            dialogueOpenedFrame = Time.frameCount;
        }

        ShowDimOverlays(line.DimEmployees);
        dialogueText.text = line.Text;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        charactersToReveal = dialogueText.textInfo.characterCount;
        revealedCharacters = 0f;
        isTyping = charactersToReveal > 0;
        if (isTyping)
        {
            AudioManager.PlayDialogueVoice(line.Speaker);
        }
        else
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
            AudioManager.StopDialogueVoice();
        }

        dialogueBox.SetActive(true);
    }

    public void CloseDialogue()
    {
        if (!dialogueActive)
        {
            return;
        }

        if (dialogueText != null)
        {
            dialogueText.text = string.Empty;
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        isTyping = false;
        charactersToReveal = 0;
        revealedCharacters = 0f;
        AudioManager.StopDialogueVoice();

        if (speakerNameText != null)
        {
            speakerNameText.text = string.Empty;
        }

        HideSpeakerImages();

        if (dialogueBox != null)
        {
            dialogueBox.SetActive(true);
        }

        HideDimOverlays();
        Time.timeScale = previousTimeScale;
        dialogueActive = false;
        usingDialogueSequence = false;

        if (pendingDialogues.Count > 0)
        {
            DisplayQueuedDialogue(pendingDialogues.Dequeue());
        }
    }

    private void DisplayQueuedDialogue(DialogueLine line)
    {
        usingDialogueSequence = false;
        DisplayDialogue(line);
    }

    private void UpdateTypewriter()
    {
        if (!isTyping)
        {
            return;
        }

        revealedCharacters = Mathf.Min(
            charactersToReveal,
            revealedCharacters + Mathf.Max(1f, charactersPerSecond) * Time.unscaledDeltaTime);
        dialogueText.maxVisibleCharacters = Mathf.FloorToInt(revealedCharacters);
        if (dialogueText.maxVisibleCharacters >= charactersToReveal)
        {
            isTyping = false;
            AudioManager.StopDialogueVoice();
        }
    }

    private void RevealCurrentLine()
    {
        dialogueText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        AudioManager.StopDialogueVoice();
    }

    private Image CreateDimOverlay(RectTransform target, string overlayName)
    {
        if (target == null)
        {
            return null;
        }

        GameObject overlayObject = new GameObject(
            overlayName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.SetParent(target, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.anchoredPosition = Vector2.zero;
        overlayRect.localScale = Vector3.one;

        Image overlay = overlayObject.GetComponent<Image>();
        overlay.color = overlayColor;
        overlay.raycastTarget = true;
        overlayObject.SetActive(false);
        return overlay;
    }

    private bool SetSpeaker(Speaker speaker)
    {
        if (speakerNameText == null || frogImage == null || mouseImage == null || hawkImage == null)
        {
            Debug.LogError("DialogueManager requires the Name text and all three Story speaker images.", this);
            return false;
        }

        if (speaker != Speaker.None &&
            speaker != Speaker.Frog &&
            speaker != Speaker.Mouse &&
            speaker != Speaker.Hawk)
        {
            Debug.LogError("Dialogue line has an unsupported speaker.", this);
            return false;
        }

        speakerNameText.text = speaker == Speaker.None ? string.Empty : speaker.ToString();
        frogImage.SetActive(speaker == Speaker.Frog);
        mouseImage.SetActive(speaker == Speaker.Mouse);
        hawkImage.SetActive(speaker == Speaker.Hawk);
        return true;
    }

    private void HideSpeakerImages()
    {
        if (frogImage != null)
        {
            frogImage.SetActive(false);
        }

        if (mouseImage != null)
        {
            mouseImage.SetActive(false);
        }

        if (hawkImage != null)
        {
            hawkImage.SetActive(false);
        }
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        if (parent == null)
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name, childName, System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private void ShowDimOverlays(bool dimEmployees)
    {
        if (employeeDimOverlay != null)
        {
            employeeDimOverlay.gameObject.SetActive(dimEmployees);
            if (dimEmployees)
            {
                employeeDimOverlay.transform.SetAsLastSibling();
            }
        }

        if (taskScrollViewDimOverlay != null)
        {
            taskScrollViewDimOverlay.gameObject.SetActive(true);
            taskScrollViewDimOverlay.transform.SetAsLastSibling();
        }
    }

    private void HideDimOverlays()
    {
        if (employeeDimOverlay != null)
        {
            employeeDimOverlay.gameObject.SetActive(false);
        }

        if (taskScrollViewDimOverlay != null)
        {
            taskScrollViewDimOverlay.gameObject.SetActive(false);
        }
    }
}
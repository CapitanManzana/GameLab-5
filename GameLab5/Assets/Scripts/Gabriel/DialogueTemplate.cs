
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Centralized dialogue system and UI controller.
/// Handles typewriter effect, dialogue text display, and skipping using TextMeshPro.
/// Can be accessed globally via DialogueTemplate.Instance or directly on the Player.
/// </summary>
public class DialogueTemplate : MonoBehaviour
{
    public static DialogueTemplate Instance { get; private set; }

    [Header("State")]
    [SerializeField] private bool isTalking = false;
    public bool IsTalking => isTalking;

    [Header("UI References")]
    [Tooltip("TextMeshPro component displaying dialogue text.")]
    [SerializeField] private TMP_Text textBox;

    [Tooltip("TextMeshPro component displaying the speaker's name.")]
    [SerializeField] private TMP_Text nameText;
    [Tooltip("Image component displaying the speaker's character sprite.")]
    [SerializeField] private Image characterSprite;

    [Tooltip("Parent container or background panel for the dialogue UI.")]
    [SerializeField] private GameObject textBoxParent;



    [Header("Settings")]
    [Tooltip("The base typing speed in seconds per letter.")]
    [SerializeField] private float typingSpeed = 0.035f;

    [Tooltip("Seconds to wait before automatically advancing to the next line if the player doesn't press interact.")]
    [SerializeField] private float autoAdvanceDelay = 2.0f;

    [SerializeField] private float textSize = 32f;
    [SerializeField] private Animator m_animator;

    [Header("Current Dialogue State")]
    [SerializeField] private string[] currentDialogue;
    public int currentDialogElement = 0;

    private Coroutine _typingCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        AutoDiscoverReferences();
    }

    private void Start()
    {
        AutoDiscoverReferences();

        if (textBoxParent != null && !isTalking)
        {
            textBoxParent.SetActive(false);
        }

        // Hide sprite placeholder if no sprite is assigned
        if (characterSprite != null && characterSprite.sprite == null)
        {
            characterSprite.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Automatically searches the scene (including inactive GameObjects) for dialogue UI elements
    /// if they were not assigned in the Inspector.
    /// </summary>
    public void AutoDiscoverReferences()
    {
        if (textBox != null && textBoxParent != null && nameText != null && characterSprite != null)
        {
            return;
        }

        // 1. Search for DialogBox TMP_Text
        if (textBox == null)
        {
            TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null && allTexts[i].name.Equals("DialogBox", System.StringComparison.OrdinalIgnoreCase))
                {
                    textBox = allTexts[i];
                    break;
                }
            }

            // Fallback: check on this GameObject or children
            if (textBox == null)
            {
                textBox = GetComponentInChildren<TMP_Text>(true);
            }
        }

        // 2. Resolve textBoxParent from textBox
        if (textBoxParent == null && textBox != null)
        {
            if (textBox.transform.parent != null && textBox.transform.parent.name.IndexOf("Dialog", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                textBoxParent = textBox.transform.parent.gameObject;
            }
            else
            {
                textBoxParent = textBox.gameObject;
            }
        }

        // 3. Resolve nameText
        if (nameText == null)
        {
            if (textBoxParent != null)
            {
                Transform nameT = textBoxParent.transform.Find("Name");
                if (nameT != null)
                {
                    nameText = nameT.GetComponent<TMP_Text>();
                }
            }

            if (nameText == null)
            {
                TMP_Text[] allTexts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allTexts.Length; i++)
                {
                    if (allTexts[i] != null && allTexts[i].name.Equals("Name", System.StringComparison.OrdinalIgnoreCase))
                    {
                        nameText = allTexts[i];
                        break;
                    }
                }
            }
        }

        // 4. Resolve characterSprite
        if (characterSprite == null)
        {
            if (textBoxParent != null)
            {
                Transform spriteT = textBoxParent.transform.Find("CharacterSprite");
                if (spriteT != null)
                {
                    characterSprite = spriteT.GetComponent<Image>();
                }
            }

            if (characterSprite == null)
            {
                Image[] allImages = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allImages.Length; i++)
                {
                    if (allImages[i] != null && allImages[i].name.Equals("CharacterSprite", System.StringComparison.OrdinalIgnoreCase))
                    {
                        characterSprite = allImages[i];
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Starts displaying the provided dialogue lines.
    /// Maintained for backwards compatibility with DressPiecePickup and StitchesPuzzle.
    /// </summary>
    public void DialogeStart(string[] dialogText)
    {
        if (dialogText == null || dialogText.Length == 0) return;

        AutoDiscoverReferences();

        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
        }

        // Ensure character sprite is hidden if none was set
        if (characterSprite != null && characterSprite.sprite == null)
        {
            characterSprite.gameObject.SetActive(false);
        }

        currentDialogue = dialogText;
        currentDialogElement = 0;
        _typingCoroutine = StartCoroutine(TypeText(currentDialogue));
    }

    /// <summary>
    /// Alias for cleaner naming.
    /// </summary>
    public void StartDialogue(string[] dialogText) => DialogeStart(dialogText);

    /// <summary>
    /// Cancels active dialogue and closes the dialogue box immediately.
    /// Maintained for backwards compatibility.
    /// </summary>
    public void DialogeLeft()
    {
        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
            _typingCoroutine = null;
        }

        currentDialogElement = 0;
        if (textBox != null) textBox.text = "";
        if (textBoxParent != null) textBoxParent.SetActive(false);
        isTalking = false;
    }

    /// <summary>
    /// Alias for cleaner naming.
    /// </summary>
    public void EndDialogue() => DialogeLeft();

    public void SetReferences(TMP_Text textBoxRef, GameObject textBoxParentRef, TMP_Text name, Image sprite)
    {
        textBox = textBoxRef;
        textBoxParent = textBoxParentRef;
        nameText = name;
        characterSprite = sprite;
    }

    /// <summary>
    /// Sets the active speaker name and portrait sprite.
    /// If speakerSprite is null, the portrait image GameObject is automatically hidden.
    /// If speakerName is null or empty, the name label GameObject is automatically hidden.
    /// </summary>
    /// <param name="speakerName">The speaker's name displayed in the UI.</param>
    /// <param name="speakerSprite">The character's portrait sprite (or null for no image).</param>
    public void SetSpeaker(string speakerName, Sprite speakerSprite)
    {
        AutoDiscoverReferences();

        if (nameText != null)
        {
            bool hasName = !string.IsNullOrEmpty(speakerName);
            nameText.text = speakerName ?? "";
            nameText.gameObject.SetActive(hasName);
        }

        if (characterSprite != null)
        {
            bool hasSprite = speakerSprite != null;
            characterSprite.sprite = speakerSprite;
            characterSprite.gameObject.SetActive(hasSprite);
        }
    }

    /// <summary>
    /// Configures the dialogue as an internal character thought without a portrait image.
    /// </summary>
    /// <param name="thoughtSpeaker">Optional name to display (e.g. "Sahhka", "Pensamiento", or empty).</param>
    public void SetThought(string thoughtSpeaker = "Sahhka")
    {
        SetSpeaker(thoughtSpeaker, null);
    }

    private IEnumerator TypeText(string[] dialogLines)
    {
        isTalking = true;
        if (textBoxParent != null) textBoxParent.SetActive(true);
        if (textBox != null && !textBox.gameObject.activeSelf) textBox.gameObject.SetActive(true);

        // Ensure character sprite is hidden if none was set
        if (characterSprite != null && characterSprite.sprite == null)
        {
            characterSprite.gameObject.SetActive(false);
        }

        float effectiveTypingSpeed = typingSpeed > 0 ? typingSpeed : 0.035f;
        float effectiveAutoDelay = autoAdvanceDelay > 0 ? autoAdvanceDelay : 2.0f;

        // Wait one frame to avoid consuming the input button that triggered this dialogue
        yield return null;

        for (int i = 0; i < dialogLines.Length; i++)
        {
            currentDialogElement = i;
            string rawLine = dialogLines[i].Replace("+", "\n");

            if (textBox != null)
            {
                textBox.text = rawLine;
                textBox.maxVisibleCharacters = 0;

                int totalChars = rawLine.Length;
                bool skippedTyping = false;

                // Typewriter effect using maxVisibleCharacters (Zero GC garbage)
                for (int charIdx = 0; charIdx <= totalChars; charIdx++)
                {
                    textBox.maxVisibleCharacters = charIdx;

                    // Allow player to instantly reveal the full line by pressing Interact
                    if (InputManager.Instance != null && InputManager.Instance.InteractTriggered)
                    {
                        textBox.maxVisibleCharacters = totalChars;
                        skippedTyping = true;
                        yield return null; // Wait one frame to avoid immediately skipping to next line
                        break;
                    }

                    float randomizedDelay = effectiveTypingSpeed * Random.Range(0.75f, 1.25f);
                    yield return new WaitForSeconds(randomizedDelay);
                }

                // Wait for player to press interact to advance, or auto-advance after delay
                float timer = 0f;
                while (timer < effectiveAutoDelay)
                {
                    if (!skippedTyping && InputManager.Instance != null && InputManager.Instance.InteractTriggered)
                    {
                        break;
                    }
                    skippedTyping = false;
                    timer += Time.deltaTime;
                    yield return null;
                }

                textBox.text = "";
            }
        }

        DialogeLeft();
    }
}


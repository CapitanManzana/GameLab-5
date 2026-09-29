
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
    }

    private void Start()
    {
        // Fallback auto-discovery if references weren't assigned in Inspector
        if (textBox == null)
        {
            textBox = GetComponentInChildren<TMP_Text>(true);
        }

        if (textBoxParent == null && textBox != null)
        {
            textBoxParent = textBox.gameObject;
        }

        if (textBoxParent != null && !isTalking)
        {
            textBoxParent.SetActive(false);
        }
    }

    /// <summary>
    /// Starts displaying the provided dialogue lines.
    /// Maintained for backwards compatibility with DressPiecePickup and StitchesPuzzle.
    /// </summary>
    public void DialogeStart(string[] dialogText)
    {
        if (dialogText == null || dialogText.Length == 0) return;

        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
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

    public void SetSpeaker(string speakerName, Sprite speakerSprite)
    {
        if (nameText != null) nameText.text = speakerName;
        if (characterSprite != null) characterSprite.sprite = speakerSprite;
    }

    private IEnumerator TypeText(string[] dialogLines)
    {
        isTalking = true;
        if (textBoxParent != null) textBoxParent.SetActive(true);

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

                    float randomizedDelay = typingSpeed * Random.Range(0.75f, 1.25f);
                    yield return new WaitForSeconds(randomizedDelay);
                }

                // Wait for player to press interact to advance, or auto-advance after delay
                float timer = 0f;
                while (timer < autoAdvanceDelay)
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


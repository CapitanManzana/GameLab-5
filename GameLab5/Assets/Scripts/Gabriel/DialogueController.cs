using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

/// <summary>
/// Centralized dialogue system and UI controller.
/// Handles typewriter effect, dialogue text display via Unity Localization (LocalizeStringEvent),
/// dynamic speaker name positioning right above the text, and skipping using TextMeshPro.
/// Can be accessed globally via DialogController.Instance or directly on the Player.
/// </summary>
public class DialogController : MonoBehaviour
{
    private static DialogController _instance;
    public static DialogController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<DialogController>(FindObjectsInactive.Include);
            }
            return _instance;
        }
        private set => _instance = value;
    }

    public static DialogController GetOrCreateInstance()
    {
        if (Instance != null) return Instance;

        if (PlayerController.Instance != null)
        {
            _instance = PlayerController.Instance.gameObject.AddComponent<DialogController>();
            return _instance;
        }

        GameObject dialogGO = GameObject.Find("Dialog");
        if (dialogGO == null)
        {
            var all = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Dialog") { dialogGO = all[i]; break; }
            }
        }

        if (dialogGO != null)
        {
            _instance = dialogGO.AddComponent<DialogController>();
            return _instance;
        }

        GameObject go = new GameObject("DialogController", typeof(DialogController));
        _instance = go.GetComponent<DialogController>();
        return _instance;
    }

    [Header("State")]
    [SerializeField] private bool isTalking = false;
    public bool IsTalking => isTalking;

    [SerializeField] private bool isTyping = false;
    public bool IsTyping => isTyping;

    [Header("UI References")]
    [Tooltip("TextMeshPro component displaying dialogue text.")]
    [SerializeField] private TMP_Text textBox;
    [SerializeField] private LocalizeStringEvent locString;

    [Tooltip("TextMeshPro component displaying the speaker's name.")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] Color nameTextColor = Color.white;
    [Tooltip("Image component displaying the speaker's character sprite.")]
    [SerializeField] private Image characterSprite;

    [Tooltip("Parent container or background panel for the dialogue UI.")]
    [SerializeField] private GameObject textBoxParent;

    [Header("Settings")]
    [Tooltip("Default language code selected at startup (e.g. 'en').")]
    [SerializeField] private string defaultLocaleCode = "en";

    [Tooltip("Default String Table name used when TableReference is not set on LocalizeStringEvent.")]
    [SerializeField] private string defaultTableName = "Dialogs";

    [Tooltip("The base typing speed in seconds per letter.")]
    [SerializeField] private float typingSpeed = 0.035f;

    [Tooltip("Vertical spacing in canvas pixels between the top of the dialogue text and the bottom of the speaker's name.")]
    [SerializeField] private float speakerNameSpacing = 12f;

    [Tooltip("Seconds to wait before automatically advancing to the next line if the player doesn't press interact.")]
    [SerializeField] private float autoAdvanceDelay = 2.0f;

    [SerializeField] private float textSize = 32f;

    [Header("Current Dialogue State")]
    [SerializeField] private string currentDialogue;
    public int currentDialogElement = 0;

    private bool _listenerRegistered = false;
    private static bool _defaultLocaleInitialized = false;
    private Coroutine _typingCoroutine;

    DialogueColorController dialogueColorController;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
        _defaultLocaleInitialized = false;
    }

    private void Awake()
    {
        _instance = this;

        AutoDiscoverReferences();
        RegisterLocalizationListener();

        if (textBoxParent != null && !isTalking)
        {
            textBoxParent.SetActive(false);
        }
    }

    private void Start()
    {
        AutoDiscoverReferences();
        RegisterLocalizationListener();
        StartCoroutine(InitializeDefaultLocaleRoutine());

        if (textBoxParent != null && !isTalking)
        {
            textBoxParent.SetActive(false);
        }

        // Hide sprite placeholder if no sprite is assigned
        if (characterSprite != null && characterSprite.sprite == null)
        {
            characterSprite.gameObject.SetActive(false);
        }

        //nameText.GetComponent<TMPro.TextMeshProUGUI>().color = nameTextColor;

        dialogueColorController = GetComponent<DialogueColorController>();
    }

    private const string PREF_KEY_LOCALE = "SelectedLocale_Code";
    private const string LEGACY_PREF_KEY_LOCALE = "SelectedLanguageCode";

    private IEnumerator InitializeDefaultLocaleRoutine()
    {
        yield return LocalizationSettings.InitializationOperation;

        // Preload Dialogs and UI StringTables asynchronously so WebGL never misses or delays translations
        var dialogsTableOp = LocalizationSettings.StringDatabase.GetTableAsync(defaultTableName);
        if (dialogsTableOp.IsValid() && !dialogsTableOp.IsDone)
        {
            yield return dialogsTableOp;
        }

        var uiTableOp = LocalizationSettings.StringDatabase.GetTableAsync("UI");
        if (uiTableOp.IsValid() && !uiTableOp.IsDone)
        {
            yield return uiTableOp;
        }

        string targetCode = null;
        if (PlayerPrefs.HasKey(PREF_KEY_LOCALE))
        {
            targetCode = PlayerPrefs.GetString(PREF_KEY_LOCALE);
        }
        else if (PlayerPrefs.HasKey(LEGACY_PREF_KEY_LOCALE))
        {
            targetCode = PlayerPrefs.GetString(LEGACY_PREF_KEY_LOCALE);
        }
        else if (!_defaultLocaleInitialized)
        {
            targetCode = defaultLocaleCode;
        }

        if (!string.IsNullOrEmpty(targetCode))
        {
            Locale targetLocale = ResolveMatchingLocale(targetCode);
            if (targetLocale != null)
            {
                if (LocalizationSettings.SelectedLocale != targetLocale)
                {
                    LocalizationSettings.SelectedLocale = targetLocale;
                }
                _defaultLocaleInitialized = true;
            }
        }
    }

    public static Locale ResolveMatchingLocale(string code)
    {
        if (string.IsNullOrEmpty(code) || LocalizationSettings.AvailableLocales == null) return null;

        Locale exact = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
        if (exact != null) return exact;

        string prefix = code.Split('-')[0].ToLowerInvariant();
        var locales = LocalizationSettings.AvailableLocales.Locales;
        if (locales != null)
        {
            for (int i = 0; i < locales.Count; i++)
            {
                if (locales[i] != null && locales[i].Identifier.Code.ToLowerInvariant().StartsWith(prefix))
                {
                    return locales[i];
                }
            }
        }

        return null;
    }

    private void OnDestroy()
    {
        if (locString != null && _listenerRegistered)
        {
            locString.OnUpdateString.RemoveListener(OnLocalizedTextUpdated);
            _listenerRegistered = false;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void RegisterLocalizationListener()
    {
        if (locString == null || _listenerRegistered) return;

        locString.OnUpdateString.RemoveListener(OnLocalizedTextUpdated);
        locString.OnUpdateString.AddListener(OnLocalizedTextUpdated);
        _listenerRegistered = true;
    }

    private void OnLocalizedTextUpdated(string translatedText)
    {
        currentDialogue = translatedText ?? string.Empty;

        if (!isTalking)
        {
            if (textBox != null)
            {
                textBox.text = currentDialogue;
                textBox.maxVisibleCharacters = int.MaxValue;
                UpdateSpeakerNamePosition();
            }
            return;
        }

        StartTypewriter(currentDialogue);
    }

    private void StartTypewriter(string textToType)
    {
        StopTypewriterCoroutine();

        if (textBox == null)
        {
            isTyping = false;
            return;
        }

        if (typingSpeed <= 0f || string.IsNullOrEmpty(textToType))
        {
            textBox.text = textToType ?? string.Empty;
            textBox.maxVisibleCharacters = int.MaxValue;
            textBox.ForceMeshUpdate();
            UpdateSpeakerNamePosition();
            isTyping = false;
            return;
        }

        _typingCoroutine = StartCoroutine(TypeTextRoutine(textToType));
    }

    private IEnumerator TypeTextRoutine(string textToType)
    {
        isTyping = true;
        textBox.text = textToType;
        textBox.maxVisibleCharacters = int.MaxValue;
        textBox.ForceMeshUpdate();

        // Position speaker name dynamically right above the first line of the full text layout
        UpdateSpeakerNamePosition();

        int totalVisibleCharacters = textBox.textInfo.characterCount;
        if (totalVisibleCharacters <= 0)
        {
            totalVisibleCharacters = textToType.Length;
        }

        textBox.maxVisibleCharacters = 0;

        for (int i = 1; i <= totalVisibleCharacters; i++)
        {
            textBox.maxVisibleCharacters = i;
            yield return new WaitForSeconds(typingSpeed);
        }

        textBox.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        _typingCoroutine = null;
    }

    /// <summary>
    /// Dynamically positions the speaker's name label directly above the top rendered line of the dialogue text.
    /// </summary>
    private void UpdateSpeakerNamePosition()
    {
        if (textBox == null || nameText == null || !nameText.gameObject.activeInHierarchy) return;

        RectTransform textRect = textBox.rectTransform;
        RectTransform nameRect = nameText.rectTransform;
        if (textRect == null || nameRect == null || nameRect.parent == null) return;

        textBox.ForceMeshUpdate();
        if (textBox.textInfo == null || textBox.textInfo.lineCount <= 0) return;

        // Top Y of the first line of dialogue in textBox local coordinates
        float topLineAscenderLocalY = textBox.textInfo.lineInfo[0].ascender;
        Vector3 worldTopPoint = textRect.TransformPoint(new Vector3(0f, topLineAscenderLocalY, 0f));
        Vector3 parentLocalTopPoint = nameRect.parent.InverseTransformPoint(worldTopPoint);

        // Bottom Y of the speaker name glyphs in nameText local coordinates
        nameText.ForceMeshUpdate();
        float nameBottomLocalY = (nameText.textInfo != null && nameText.textInfo.lineCount > 0 && nameText.textInfo.characterCount > 0)
            ? nameText.textInfo.lineInfo[nameText.textInfo.lineCount - 1].descender * nameRect.localScale.y
            : -nameText.preferredHeight * 0.5f * nameRect.localScale.y;

        Vector3 nameLocalPos = nameRect.localPosition;
        nameLocalPos.y = parentLocalTopPoint.y - nameBottomLocalY + speakerNameSpacing;
        nameRect.localPosition = nameLocalPos;
    }

    /// <summary>
    /// Immediately reveals the full current dialogue line if the typewriter effect is still running.
    /// </summary>
    public void CompleteTyping()
    {
        StopTypewriterCoroutine();
        isTyping = false;

        if (textBox != null)
        {
            textBox.text = currentDialogue ?? string.Empty;
            textBox.maxVisibleCharacters = int.MaxValue;
            UpdateSpeakerNamePosition();
        }
    }

    private void StopTypewriterCoroutine()
    {
        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
            _typingCoroutine = null;
        }
    }

    /// <summary>
    /// Automatically searches the scene (including inactive GameObjects) for dialogue UI elements
    /// if they were not assigned in the Inspector.
    /// </summary>
    public void AutoDiscoverReferences()
    {
        if (textBox != null && textBoxParent != null && nameText != null && characterSprite != null && locString != null)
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

        // Direct search fallback for GameObject named 'Dialog'
        if (textBoxParent == null)
        {
            GameObject[] allGOs = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allGOs.Length; i++)
            {
                if (allGOs[i] != null && allGOs[i].name.Equals("Dialog", System.StringComparison.OrdinalIgnoreCase))
                {
                    textBoxParent = allGOs[i];
                    break;
                }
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

        if (locString == null && textBox != null)
        {
            textBox.gameObject.TryGetComponent<LocalizeStringEvent>(out locString);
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
    /// Starts displaying the localized dialogue entry matching the provided Localization key (locID).
    /// </summary>
    public void ShowDialog(string loc)
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        AutoDiscoverReferences();
        RegisterLocalizationListener();

        isTalking = true;

        // Halt player movement momentum immediately when entering dialogue
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.StopMovement();
        }

        // Activate parent container first so LocalizeStringEvent is active in hierarchy when refreshing
        if (textBoxParent != null)
        {
            textBoxParent.SetActive(true);
        }

        string resolvedLoc = loc;
        DialogLoader loader = DialogLoader.GetLoader();
        if (loader != null && loader.TryGetDialogData(loc, out DialogData dataNode) && dataNode != null && !string.IsNullOrEmpty(dataNode.locID))
        {
            resolvedLoc = dataNode.locID;
        }

        if (locString != null)
        {
            if (locString.StringReference.TableReference.ReferenceType == TableReference.Type.Empty && !string.IsNullOrEmpty(defaultTableName))
            {
                locString.StringReference.TableReference = defaultTableName;
            }

            locString.StringReference.TableEntryReference = resolvedLoc;
            locString.RefreshString();

            // Also query StringDatabase directly as a WebGL safety net in case LocalizeStringEvent
            // does not fire synchronously while table preloading is completing.
            var asyncOp = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(defaultTableName, resolvedLoc);
            if (asyncOp.IsValid())
            {
                if (asyncOp.IsDone && !string.IsNullOrEmpty(asyncOp.Result) && currentDialogue != asyncOp.Result)
                {
                    OnLocalizedTextUpdated(asyncOp.Result);
                }
                else if (!asyncOp.IsDone)
                {
                    string expectedDialogueAtRequest = currentDialogue;
                    asyncOp.Completed += handle =>
                    {
                        if (isTalking &&
                            string.Equals(currentDialogue, expectedDialogueAtRequest, System.StringComparison.Ordinal) &&
                            handle.IsValid() &&
                            !string.IsNullOrEmpty(handle.Result))
                        {
                            OnLocalizedTextUpdated(handle.Result);
                        }
                    };
                }
            }
        }
        else
        {
            OnLocalizedTextUpdated(loc);
        }
    }

    /// <summary>
    /// Cancels active dialogue and closes the dialogue box immediately.
    /// Maintained for backwards compatibility.
    /// </summary>
    public void DialogeLeft()
    {
        StopTypewriterCoroutine();
        isTyping = false;
        currentDialogElement = 0;

        if (textBox != null)
        {
            textBox.text = "";
            textBox.maxVisibleCharacters = int.MaxValue;
        }

        if (textBoxParent != null)
        {
            textBoxParent.SetActive(false);
        }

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

        if (textBox != null && locString == null)
        {
            textBox.gameObject.TryGetComponent<LocalizeStringEvent>(out locString);
        }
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

        if (dialogueColorController == null)
        {
            TryGetComponent(out dialogueColorController);
            if (dialogueColorController == null)
            {
                dialogueColorController = FindAnyObjectByType<DialogueColorController>(FindObjectsInactive.Include);
            }
        }
        nameTextColor = dialogueColorController != null
            ? dialogueColorController.GetColorForCharacter(speakerName ?? string.Empty)
            : Color.white;
        if (nameText != null) nameText.color = nameTextColor;

    }

    /// <summary>
    /// Configures the dialogue as an internal character thought without a portrait image.
    /// </summary>
    /// <param name="thoughtSpeaker">Optional name to display (e.g. "Sahhka", "Pensamiento", or empty).</param>
    public void SetThought(string thoughtSpeaker = "Sahhka")
    {
        SetSpeaker(thoughtSpeaker, null);
    }
}

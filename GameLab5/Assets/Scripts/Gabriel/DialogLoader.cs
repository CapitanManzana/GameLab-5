using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;
#endif

public class DialogLoader : MonoBehaviour
{
    public static DialogLoader Instance { get; private set; }

    public CSVParser DialogueParser { get; private set; }

    [Header("Dialogue Data")]
    [Tooltip("CSV file containing dialogue lines and localization data.")]
    [SerializeField] private TextAsset dialogCSV;

#if UNITY_EDITOR
    [Tooltip("StringTableCollection asset where localization entries (en, nb, es-ES) are stored.")]
    [SerializeField] private StringTableCollection stringTableCollection;
#endif

    public TextAsset DialogCSV => dialogCSV;

    public static DialogLoader GetLoader()
    {
        if (Instance != null)
        {
            Instance.EnsureParsed();
            return Instance;
        }

        Instance = FindAnyObjectByType<DialogLoader>(FindObjectsInactive.Include);
        if (Instance != null)
        {
            Instance.EnsureParsed();
            return Instance;
        }

        return null;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        EnsureParsed();
        AssignDialoguesToSceneTriggers(markDirtyInEditor: false);
    }

    public bool EnsureParsed(bool forceReparse = false)
    {
        if (dialogCSV == null)
        {
            Debug.LogWarning("[DialogLoader] No CSV file is assigned to DialogLoader.", this);
            return false;
        }

        if (DialogueParser == null || forceReparse)
        {
            DialogueParser = new CSVParser(dialogCSV.text);
            DialogueParser.Parse();
        }

        return true;
    }

    public bool TryGetDialogData(string dialogId, out DialogData data)
    {
        data = null;
        if (string.IsNullOrEmpty(dialogId)) return false;
        if (!EnsureParsed()) return false;

        if (DialogueParser.ConversationsLocID.TryGetValue(dialogId, out DialogData sourceNode))
        {
            data = CloneDialogChain(sourceNode);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Assigns the corresponding DialogData chain to each DialogTrigger in the scene based on its DialogID.
    /// </summary>
    public int AssignDialoguesToSceneTriggers(bool markDirtyInEditor = false)
    {
        if (!EnsureParsed(forceReparse: markDirtyInEditor)) return 0;

        DialogTrigger[] triggers = FindObjectsByType<DialogTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int updatedCount = 0;

        foreach (DialogTrigger trigger in triggers)
        {
            if (trigger == null || string.IsNullOrWhiteSpace(trigger.DialogID)) continue;

            string trimmedId = trigger.DialogID.Trim();
            if (DialogueParser.ConversationsLocID.TryGetValue(trimmedId, out DialogData sourceData))
            {
#if UNITY_EDITOR
                if (markDirtyInEditor)
                {
                    Undo.RecordObject(trigger, "Assign Dialogue Data from CSV");
                }
#endif
                trigger.SetDialogData(CloneDialogChain(sourceData));
                updatedCount++;

#if UNITY_EDITOR
                if (markDirtyInEditor)
                {
                    EditorUtility.SetDirty(trigger);
                }
#endif
            }
            else if (markDirtyInEditor)
            {
                Debug.LogWarning($"[DialogLoader] DialogTrigger '{trigger.name}' has DialogID '{trimmedId}', which was not found in the CSV.", trigger);
            }
        }

        return updatedCount;
    }

    private static DialogData CloneDialogChain(DialogData head)
    {
        if (head == null) return null;

        DialogData newHead = new DialogData(head.locID, head.speaker, null, head.nextLocID);
        DialogData currentSource = head.next;
        DialogData currentTarget = newHead;
        int safetyCounter = 0;

        while (currentSource != null && safetyCounter < 500)
        {
            DialogData nextClone = new DialogData(currentSource.locID, currentSource.speaker, null, currentSource.nextLocID);
            currentTarget.next = nextClone;
            currentTarget = nextClone;
            currentSource = currentSource.next;
            safetyCounter++;
        }

        return newHead;
    }

#if UNITY_EDITOR
    [ContextMenu("Load Dialogues from CSV")]
    public void LoadDialoguesInEditor()
    {
        if (!EnsureParsed(forceReparse: true)) return;

        int updatedStrings = UpdateLocalizationTables();
        int updatedTriggers = AssignDialoguesToSceneTriggers(markDirtyInEditor: true);

        AssetDatabase.SaveAssets();
        Debug.Log($"[DialogLoader] Editor load complete: {updatedStrings} localization keys updated and {updatedTriggers} DialogTrigger(s) linked in scene.");
    }

    public int UpdateLocalizationTables()
    {
        if (stringTableCollection == null)
        {
            Debug.LogError("[DialogLoader] No StringTableCollection is assigned in the Inspector.", this);
            return 0;
        }

        if (!EnsureParsed(forceReparse: true)) return 0;

        StringTable enTable = stringTableCollection.GetTable("en") as StringTable;
        StringTable nbTable = stringTableCollection.GetTable("nb") as StringTable;
        StringTable esTable = stringTableCollection.GetTable("es-ES") as StringTable;

        if (enTable == null || nbTable == null || esTable == null)
        {
            Debug.LogError("[DialogLoader] One or more StringTables ('en', 'nb', 'es-ES') are missing in the StringTableCollection.", this);
            return 0;
        }

        Undo.RecordObject(stringTableCollection, "Update Dialogue String Tables");
        Undo.RecordObject(stringTableCollection.SharedData, "Update Dialogue Shared Data");
        Undo.RecordObject(enTable, "Update EN Table");
        Undo.RecordObject(nbTable, "Update NB Table");
        Undo.RecordObject(esTable, "Update ES Table");

        int count = 0;
        foreach (var entry in DialogueParser.ParsedText)
        {
            string locId = entry.Key;
            string[] translations = entry.Value;

            SetOrUpdateTableEntry(enTable, locId, translations.Length > 0 ? translations[0] : string.Empty);
            SetOrUpdateTableEntry(nbTable, locId, translations.Length > 1 ? translations[1] : string.Empty);
            SetOrUpdateTableEntry(esTable, locId, translations.Length > 2 ? translations[2] : string.Empty);
            count++;
        }

        // Ensure base Dialog IDs (e.g. 'letter.dorm.3', 'letter.dorm.4') and 'letter.piece.*' aliases
        // are also registered in the StringTables so direct lookups never fail.
        foreach (var kvp in DialogueParser.ConversationsLocID)
        {
            string dialogId = kvp.Key;
            DialogData head = kvp.Value;
            if (head != null && !string.IsNullOrEmpty(head.locID) &&
                !DialogueParser.ParsedText.ContainsKey(dialogId) &&
                DialogueParser.ParsedText.TryGetValue(head.locID, out string[] headTrans))
            {
                SetOrUpdateTableEntry(enTable, dialogId, headTrans.Length > 0 ? headTrans[0] : string.Empty);
                SetOrUpdateTableEntry(nbTable, dialogId, headTrans.Length > 1 ? headTrans[1] : string.Empty);
                SetOrUpdateTableEntry(esTable, dialogId, headTrans.Length > 2 ? headTrans[2] : string.Empty);
                count++;
            }
        }

        string[][] aliasPairs = new string[][]
        {
            new[] { "letter.piece.1", "letter.dorm.1" },
            new[] { "letter.piece.2", "letter.dorm.2" },
            new[] { "letter.piece.3", "letter.dorm.3.1" },
            new[] { "letter.piece.3.1", "letter.dorm.3.1" },
            new[] { "letter.piece.3.2", "letter.dorm.3.2" },
            new[] { "letter.piece.4", "letter.dorm.4.1" },
            new[] { "letter.piece.4.1", "letter.dorm.4.1" },
            new[] { "letter.piece.4.2", "letter.dorm.4.2" }
        };

        for (int i = 0; i < aliasPairs.Length; i++)
        {
            string aliasKey = aliasPairs[i][0];
            string sourceKey = aliasPairs[i][1];
            if (DialogueParser.ParsedText.TryGetValue(sourceKey, out string[] trans))
            {
                SetOrUpdateTableEntry(enTable, aliasKey, trans.Length > 0 ? trans[0] : string.Empty);
                SetOrUpdateTableEntry(nbTable, aliasKey, trans.Length > 1 ? trans[1] : string.Empty);
                SetOrUpdateTableEntry(esTable, aliasKey, trans.Length > 2 ? trans[2] : string.Empty);
                count++;
            }
        }

        EditorUtility.SetDirty(stringTableCollection);
        EditorUtility.SetDirty(stringTableCollection.SharedData);
        EditorUtility.SetDirty(enTable);
        EditorUtility.SetDirty(nbTable);
        EditorUtility.SetDirty(esTable);

        return count;
    }

    private static void SetOrUpdateTableEntry(StringTable table, string key, string value)
    {
        if (table == null || string.IsNullOrEmpty(key)) return;

        StringTableEntry existing = table.GetEntry(key);
        if (existing != null)
        {
            existing.Value = value;
        }
        else
        {
            table.AddEntry(key, value);
        }
    }
#endif
}
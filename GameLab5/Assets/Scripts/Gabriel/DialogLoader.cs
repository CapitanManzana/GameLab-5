using System.Linq;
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        EnsureParsed();
        AssignDialoguesToSceneTriggers(markDirtyInEditor: false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool EnsureParsed(bool forceReparse = false)
    {
#if UNITY_EDITOR
        if (dialogCSV == null)
        {
            dialogCSV = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GameLoc/Dialog.csv");
            if (dialogCSV == null)
            {
                dialogCSV = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GameLoc/Dialogue.csv");
            }
        }
#endif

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

        string trimmed = dialogId.Trim();
        if (DialogueParser.ConversationsLocID.TryGetValue(trimmed, out DialogData sourceNode))
        {
            data = CloneDialogChain(sourceNode);
            return true;
        }

        // Try normalized key variants (dots vs spaces)
        if (DialogueParser.ConversationsLocID.TryGetValue(trimmed.Replace(" ", "."), out sourceNode) ||
            DialogueParser.ConversationsLocID.TryGetValue(trimmed.Replace(".", " "), out sourceNode))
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
            if (TryGetDialogData(trimmedId, out DialogData sourceData))
            {
#if UNITY_EDITOR
                if (markDirtyInEditor)
                {
                    Undo.RecordObject(trigger, "Assign Dialogue Data from CSV");
                }
#endif
                trigger.SetDialogData(sourceData);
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
        Debug.Log($"[DialogLoader] Editor load complete: {updatedStrings} unique localization keys updated and {updatedTriggers} DialogTrigger(s) linked in scene.");
    }

    public int UpdateLocalizationTables()
    {
        if (stringTableCollection == null)
        {
            stringTableCollection = AssetDatabase.LoadAssetAtPath<StringTableCollection>("Assets/GameLoc/Dialogs.asset");
            if (stringTableCollection == null)
            {
                Debug.LogError("[DialogLoader] No StringTableCollection is assigned or found at Assets/GameLoc/Dialogs.asset.", this);
                return 0;
            }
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

        // 1. Clean up duplicate or obsolete entries in the StringTableCollection
        var existingEntries = stringTableCollection.SharedData.Entries.ToList();
        int removedCount = 0;
        foreach (var entry in existingEntries)
        {
            if (!DialogueParser.ParsedText.ContainsKey(entry.Key))
            {
                stringTableCollection.RemoveEntry(entry.Id);
                removedCount++;
            }
        }

        // 2. Set/update all valid entries from the CSV (1:1 with unique LocIDs)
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

        EditorUtility.SetDirty(stringTableCollection);
        EditorUtility.SetDirty(stringTableCollection.SharedData);
        EditorUtility.SetDirty(enTable);
        EditorUtility.SetDirty(nbTable);
        EditorUtility.SetDirty(esTable);

        Debug.Log($"[DialogLoader] Cleaned {removedCount} obsolete/duplicate entries and updated {count} unique entries in StringTableCollection.");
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

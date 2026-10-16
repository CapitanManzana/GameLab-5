using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class CSVParser
{
    public Dictionary<string, string[]> ParsedText { get; private set; }
    public Dictionary<string, DialogData> ConversationsLocID { get; private set; }

    private readonly string _text;
    private readonly List<(string nextLocId, DialogData sourceNode)> _conversationsToConnect = new List<(string, DialogData)>();

    private static readonly Regex CsvSplitRegex = new Regex(",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)", RegexOptions.Compiled);

    public CSVParser(string text)
    {
        _text = text ?? string.Empty;
        ParsedText = new Dictionary<string, string[]>();
        ConversationsLocID = new Dictionary<string, DialogData>();
    }

    public void Parse()
    {
        ParsedText.Clear();
        ConversationsLocID.Clear();
        _conversationsToConnect.Clear();

        if (string.IsNullOrWhiteSpace(_text)) return;

        Dictionary<string, DialogData> tempDialogDataLocator = new Dictionary<string, DialogData>();
        Dictionary<string, List<DialogData>> nodesByDialogId = new Dictionary<string, List<DialogData>>();
        HashSet<string> pointedToLocIds = new HashSet<string>();

        string[] lines = _text.Split(new char[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);

        foreach (string line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            // Columns:
            // 0: Dependencies | 1: Dialog ID | 2: Next Dialog (loc ID) | 3: Loc ID | 4: Narrator | 5: EN | 6: NB | 7: ES | (8: RO optional)
            string[] section = CsvSplitRegex.Split(line);

            if (section.Length < 8) continue;

            // Trim whitespace and outer quotes from each cell
            for (int i = 0; i < section.Length; i++)
            {
                section[i] = section[i].Trim().Trim('"').Replace("\"\"", "\"");
            }

            string dialogId = section[1];   // e.g. letter.dorm.3
            string nextDialog = section[2]; // e.g. letter.dorm.3.2 or NONE
            string locId = section[3];      // e.g. letter.dorm.3.1
            string narrator = section[4];   // e.g. Sahka

            if (string.IsNullOrEmpty(locId)) continue;

            string[] lang = section.Length >= 9
                ? new string[] { section[5], section[6], section[7], section[8] }
                : new string[] { section[5], section[6], section[7] };

            // Store translations by unique LocID
            if (!ParsedText.ContainsKey(locId))
            {
                ParsedText.Add(locId, lang);
            }
            else
            {
                ParsedText[locId] = lang;
            }

            bool hasNext = !string.IsNullOrEmpty(nextDialog) &&
                           !nextDialog.Equals("NONE", System.StringComparison.OrdinalIgnoreCase);

            DialogData data = new DialogData(locId, narrator, null, hasNext ? nextDialog : string.Empty);

            if (hasNext)
            {
                _conversationsToConnect.Add((nextDialog, data));
                pointedToLocIds.Add(nextDialog);
            }

            if (!string.IsNullOrEmpty(dialogId))
            {
                if (!nodesByDialogId.TryGetValue(dialogId, out List<DialogData> list))
                {
                    list = new List<DialogData>();
                    nodesByDialogId[dialogId] = list;
                }
                list.Add(data);

                if (!ConversationsLocID.ContainsKey(dialogId))
                {
                    ConversationsLocID.Add(dialogId, data);
                }
            }

            if (!tempDialogDataLocator.ContainsKey(locId))
            {
                tempDialogDataLocator.Add(locId, data);
            }
        }

        // Link .next nodes
        foreach (var (nextLocId, sourceNode) in _conversationsToConnect)
        {
            if (tempDialogDataLocator.TryGetValue(nextLocId, out DialogData targetNode))
            {
                if (targetNode != sourceNode)
                {
                    sourceNode.next = targetNode;
                }
            }
            else
            {
                Debug.LogWarning($"[CSVParser] Node '{sourceNode.locID}' points to a missing Next Dialog LocID: '{nextLocId}'.");
            }
        }

        // Ensure the head of each Dialog ID is the root node of the chain (not pointed to by any other node)
        foreach (var kvp in nodesByDialogId)
        {
            string dialogId = kvp.Key;
            List<DialogData> nodes = kvp.Value;
            DialogData rootNode = nodes.FirstOrDefault(n => !pointedToLocIds.Contains(n.locID));
            if (rootNode != null)
            {
                ConversationsLocID[dialogId] = rootNode;
            }
        }
    }
}
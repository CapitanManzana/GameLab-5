using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class CSVParser
{
    public Dictionary<string, string[]> ParsedText { get; private set; }
    public Dictionary<string, DialogData> ConversationsLocID { get; private set; }

    private readonly string _text;
    private static readonly Regex CsvSplitRegex = new Regex(",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)", RegexOptions.Compiled);

    public CSVParser(string text)
    {
        _text = text ?? string.Empty;
        ParsedText = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        ConversationsLocID = new Dictionary<string, DialogData>(StringComparer.OrdinalIgnoreCase);
    }

    public bool TryGetTranslation(string key, out string[] translations)
    {
        translations = null;
        if (string.IsNullOrEmpty(key)) return false;

        if (ParsedText.TryGetValue(key, out translations)) return true;
        if (ParsedText.TryGetValue(key.Replace(" ", "."), out translations)) return true;
        if (ParsedText.TryGetValue(key.Replace(".", " "), out translations)) return true;

        return false;
    }

    public void Parse()
    {
        ParsedText.Clear();
        ConversationsLocID.Clear();

        if (string.IsNullOrWhiteSpace(_text)) return;

        // Group rows by dialogId preserving document appearance order
        Dictionary<string, List<(string locId, string narrator, string nextDialog, string[] translations)>> dialogGroups =
            new Dictionary<string, List<(string, string, string, string[])>>(StringComparer.OrdinalIgnoreCase);

        Dictionary<string, DialogData> allNodesByLocId = new Dictionary<string, DialogData>(StringComparer.OrdinalIgnoreCase);

        string[] lines = _text.Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (string rawLine in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(rawLine)) continue;

            string[] section = CsvSplitRegex.Split(rawLine);
            if (section.Length < 6) continue;

            for (int i = 0; i < section.Length; i++)
            {
                section[i] = section[i].Trim().Trim('"').Replace("\"\"", "\"");
            }

            // Columns:
            // 0: Dependencies | 1: Dialog ID | 2: Next Dialog | 3: Loc ID | 4: Narrator | 5: EN | 6: NB | 7: ES | (8: RO)
            string dialogId = section.Length > 1 ? section[1].Trim() : string.Empty;
            if (string.Equals(dialogId, "Dialog ID", StringComparison.OrdinalIgnoreCase)) continue;
            string nextDialog = section.Length > 2 ? section[2].Trim() : string.Empty;
            string locId = section.Length > 3 ? section[3].Trim() : string.Empty;
            string narrator = section.Length > 4 ? section[4].Trim() : "Sahka";

            // If locId is missing but dialogId is present, fall back to dialogId (e.g. single trigger rows)
            if (string.IsNullOrEmpty(locId) && !string.IsNullOrEmpty(dialogId))
            {
                locId = dialogId;
            }

            // If dialogId is missing but locId is present, fall back to locId
            if (string.IsNullOrEmpty(dialogId) && !string.IsNullOrEmpty(locId))
            {
                dialogId = locId;
            }

            if (string.IsNullOrEmpty(locId)) continue;
            if (string.IsNullOrEmpty(narrator)) narrator = "Sahka";

            string en = section.Length > 5 ? section[5] : string.Empty;
            string nb = section.Length > 6 ? section[6] : string.Empty;
            string es = section.Length > 7 ? section[7] : string.Empty;
            string ro = section.Length > 8 ? section[8] : string.Empty;

            // Skip empty placeholder rows (e.g. unwritten trigger rows in later sheets)
            // so they don't overwrite valid translations or append duplicate empty nodes.
            if (string.IsNullOrWhiteSpace(en) && string.IsNullOrWhiteSpace(nb) &&
                string.IsNullOrWhiteSpace(es) && string.IsNullOrWhiteSpace(ro))
            {
                continue;
            }

            string[] lang = string.IsNullOrEmpty(ro)
                ? new string[] { en, nb, es }
                : new string[] { en, nb, es, ro };

            // Store translations keyed by exact LocID
            ParsedText[locId] = lang;

            if (!dialogGroups.TryGetValue(dialogId, out var groupList))
            {
                groupList = new List<(string, string, string, string[])>();
                dialogGroups[dialogId] = groupList;
            }
            groupList.Add((locId, narrator, nextDialog, lang));
        }

        // Construct dialogue chains for each Dialog ID
        foreach (var kvp in dialogGroups)
        {
            string dialogId = kvp.Key;
            var group = kvp.Value;
            if (group.Count == 0) continue;

            List<DialogData> nodes = new List<DialogData>();
            for (int i = 0; i < group.Count; i++)
            {
                var item = group[i];
                DialogData node = new DialogData(item.locId, item.narrator, null, item.nextDialog);
                nodes.Add(node);
                allNodesByLocId[item.locId] = node;
            }

            if (nodes.Count == 1)
            {
                nodes[0].next = null;
            }
            else
            {
                // Detect link style:
                // Check if group uses backwards / preceding dependency linking:
                // (e.g. node[0] has next="NONE", and node[i] has next==node[i-1].locID)
                bool isBackwardsLinked = false;
                string firstNext = group[0].nextDialog;
                bool firstHasNoNext = string.IsNullOrEmpty(firstNext) || firstNext.Equals("NONE", StringComparison.OrdinalIgnoreCase);

                if (firstHasNoNext && group.Count > 1)
                {
                    int backwardsCount = 0;
                    for (int i = 1; i < group.Count; i++)
                    {
                        string currentNext = group[i].nextDialog;
                        string prevLoc = group[i - 1].locId;
                        if (!string.IsNullOrEmpty(currentNext) &&
                            (string.Equals(currentNext, prevLoc, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(currentNext.Replace(" ", "."), prevLoc.Replace(" ", "."), StringComparison.OrdinalIgnoreCase)))
                        {
                            backwardsCount++;
                        }
                    }
                    if (backwardsCount >= group.Count - 1)
                    {
                        isBackwardsLinked = true;
                    }
                }

                if (isBackwardsLinked)
                {
                    // Order top-to-bottom as written in the CSV
                    for (int i = 0; i < nodes.Count - 1; i++)
                    {
                        nodes[i].next = nodes[i + 1];
                        nodes[i].nextLocID = nodes[i + 1].locID;
                    }
                    nodes[nodes.Count - 1].next = null;
                    nodes[nodes.Count - 1].nextLocID = string.Empty;
                }
                else
                {
                    // Check if explicit forward links exist
                    bool anyExplicitForward = false;
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        string targetLoc = group[i].nextDialog;
                        if (!string.IsNullOrEmpty(targetLoc) && !targetLoc.Equals("NONE", StringComparison.OrdinalIgnoreCase))
                        {
                            DialogData targetNode = nodes.FirstOrDefault(n =>
                                string.Equals(n.locID, targetLoc, StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(n.locID.Replace(" ", "."), targetLoc.Replace(" ", "."), StringComparison.OrdinalIgnoreCase));

                            if (targetNode != null && targetNode != nodes[i])
                            {
                                nodes[i].next = targetNode;
                                anyExplicitForward = true;
                            }
                        }
                    }

                    // Fallback: sequential CSV order
                    if (!anyExplicitForward)
                    {
                        for (int i = 0; i < nodes.Count - 1; i++)
                        {
                            nodes[i].next = nodes[i + 1];
                            nodes[i].nextLocID = nodes[i + 1].locID;
                        }
                        nodes[nodes.Count - 1].next = null;
                        nodes[nodes.Count - 1].nextLocID = string.Empty;
                    }
                }
            }

            // Head node is ALWAYS nodes[0] (top-to-bottom CSV reading order)
            DialogData headNode = nodes[0];
            ConversationsLocID[dialogId] = headNode;

            string dotDialogId = dialogId.Replace(" ", ".");
            if (!ConversationsLocID.ContainsKey(dotDialogId)) ConversationsLocID[dotDialogId] = headNode;
            string spaceDialogId = dialogId.Replace(".", " ");
            if (!ConversationsLocID.ContainsKey(spaceDialogId)) ConversationsLocID[spaceDialogId] = headNode;
        }

        // Also index each individual locId so triggers pointing directly to a locId resolve correctly
        foreach (var kvp in allNodesByLocId)
        {
            if (!ConversationsLocID.ContainsKey(kvp.Key))
            {
                ConversationsLocID[kvp.Key] = kvp.Value;
            }
        }
    }
}

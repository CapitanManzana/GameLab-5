#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SaveManager))]
public class SaveManagerEditor : Editor
{
    private int _selectedSlot = 1;
    private bool _showJson = false;
    private Vector2 _scrollPos;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SaveManager manager = (SaveManager)target;

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Save Slots Inspector & Testing", EditorStyles.boldLabel);

        // Slot selection toolbar
        string[] slotNames = new string[] { "Slot 1", "Slot 2", "Slot 3" };
        _selectedSlot = GUILayout.Toolbar(_selectedSlot - 1, slotNames) + 1;

        bool hasSave = manager.HasSaveData(_selectedSlot);
        string summary = manager.GetSlotSummaryText(_selectedSlot);

        EditorGUILayout.HelpBox($"[Slot {_selectedSlot}]\n{summary}", hasSave ? MessageType.Info : MessageType.None);

        EditorGUILayout.BeginHorizontal();

        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button($"Save to Slot {_selectedSlot}", GUILayout.Height(30)))
        {
            manager.SaveGame(_selectedSlot);
        }

        GUI.enabled = Application.isPlaying && hasSave;
        if (GUILayout.Button($"Load from Slot {_selectedSlot}", GUILayout.Height(30)))
        {
            manager.LoadGame(_selectedSlot);
        }
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();

        if (hasSave)
        {
            if (GUILayout.Button($"Delete Slot {_selectedSlot}", GUILayout.Height(24)))
            {
                if (EditorUtility.DisplayDialog("Delete Slot", $"Are you sure you want to delete save data for Slot {_selectedSlot}?", "Yes", "Cancel"))
                {
                    manager.DeleteSaveData(_selectedSlot);
                }
            }

            _showJson = EditorGUILayout.Foldout(_showJson, $"View Slot {_selectedSlot} JSON");
            if (_showJson)
            {
                string json = manager.GetRawSaveJson(_selectedSlot);
                _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.Height(180));
                EditorGUILayout.TextArea(json);
                EditorGUILayout.EndScrollView();
            }
        }
    }
}
#endif

using UnityEngine;

/* =========================================================================================================
 * SAVEABLE OBJECT
 * =========================================================================================================
 * Generic helper component that can be attached to ANY GameObject in a scene to preserve its active/inactive
 * state (e.g. doors opened, blockers disabled, chests looted, props toggled).
 * =========================================================================================================
 */
public class SaveableObject : MonoBehaviour, ISaveable
{
    [Header("Unique Identifier")]
    [Tooltip("Unique ID for this object. If left empty, one will be generated automatically based on scene and position.")]
    [SerializeField] private string _objectId;

    [Header("Save Settings")]
    [Tooltip("If true, remembers whether this GameObject was active or inactive.")]
    [SerializeField] private bool _saveActiveState = true;

    public string ObjectId
    {
        get
        {
            if (string.IsNullOrEmpty(_objectId))
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
                _objectId = $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(transform.position.x * 10)}_{Mathf.RoundToInt(transform.position.y * 10)}_{Mathf.RoundToInt(transform.position.z * 10)}";
            }
            return _objectId;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_objectId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
        {
            _objectId = System.Guid.NewGuid().ToString().Substring(0, 8) + "_" + gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    public void SaveData(GameSaveData data)
    {
        if (!_saveActiveState) return;

        var existing = data.customObjects.Find(o => o.objectId == ObjectId);
        if (existing == null)
        {
            existing = new CustomObjectSaveData { objectId = ObjectId };
            data.customObjects.Add(existing);
        }

        existing.isActive = gameObject.activeSelf;
    }

    public void LoadData(GameSaveData data)
    {
        if (!_saveActiveState) return;

        var existing = data.customObjects.Find(o => o.objectId == ObjectId);
        if (existing != null)
        {
            gameObject.SetActive(existing.isActive);
        }
    }
}

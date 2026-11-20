using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Timeline;

public class CutsceneTrigger : MonoBehaviour
{
    public UnityEvent LoadCutscene;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void OnEnable() {
        LoadCutscene.Invoke();
        Debug.Log("Next Line");
    }
}

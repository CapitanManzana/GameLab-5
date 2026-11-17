using UnityEngine;
using UnityEngine.Events;

public class CutsceneTrigger : MonoBehaviour
{
    public UnityEvent LoadCutscene;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        LoadCutscene.Invoke();
    }
}

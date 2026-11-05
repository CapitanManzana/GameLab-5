using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSwitcher : MonoBehaviour
{
    [SerializeField] int nextScene;
    private void Start()
    {
        
    }

    private void Update()
    {
        if (transform.childCount == 0)
        {
            ChangeScene();
        }
    }

    void ChangeScene()
    {
        Debug.Log("next scene");
        PlayerController.NotifyOutgoingScene();
        SaveManager.SaveOnSceneTransition(nextScene);
        if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
        {
            SaveManager.Instance.CaptureCurrentSceneStateIntoSession();
        }
        SceneManager.LoadScene(nextScene);
    }
}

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
        SceneManager.LoadScene(nextScene);
    }
}

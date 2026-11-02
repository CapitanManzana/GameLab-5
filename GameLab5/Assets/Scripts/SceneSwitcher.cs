using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Utility component for triggering scene changes directly or with smooth Fader transitions.
/// </summary>
public class SceneSwitcher : MonoBehaviour
{
    /// <summary>
    /// Loads a scene immediately by build index.
    /// </summary>
    /// <param name="index">Target build index</param>
    public void Load(int index)
    {
        if (index >= 0 && index < SceneManager.sceneCountInBuildSettings)
        {
            PlayerController.NotifyOutgoingScene();
            SaveManager.SaveIfTransitioningFromDormitoryToSchool(index);
            if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
            {
                SaveManager.Instance.CaptureCurrentSceneStateIntoSession();
            }
            SceneManager.LoadScene(index);
        }
    }

    /// <summary>
    /// Fades out the screen, loads the scene by build index, and fades back in.
    /// Falls back to immediate loading if no Fader instance exists.
    /// </summary>
    /// <param name="index">Target build index</param>
    public void FadeToScene(int index)
    {
        PlayerController.NotifyOutgoingScene();
        if (Fader.Instance != null)
        {
            Fader.Instance.FadeAndChangeScene(index);
        }
        else
        {
            Load(index);
        }
    }

    /// <summary>
    /// Fades out the screen, loads the scene by name, and fades back in.
    /// Falls back to immediate loading if no Fader instance exists.
    /// </summary>
    /// <param name="sceneName">Target scene name</param>
    public void FadeToScene(string sceneName)
    {
        PlayerController.NotifyOutgoingScene();
        if (Fader.Instance != null)
        {
            Fader.Instance.FadeAndChangeScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}

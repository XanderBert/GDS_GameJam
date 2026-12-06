using UnityEngine;
using UnityEngine.SceneManagement;

// Hooked up to the menu buttons.
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Main";

    public void StartGame()
    {
        SceneManager.LoadScene(gameScene);
    }

    // Browsers can't close their own tab, so on the web this does nothing.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

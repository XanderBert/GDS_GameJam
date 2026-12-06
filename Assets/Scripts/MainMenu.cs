using UnityEngine;
using UnityEngine.SceneManagement;

// Hooked up to the menu buttons.
public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Main";

    [Tooltip("Looping music while on the menu.")]
    [SerializeField] AudioClip music;
    [Range(0f, 1f)] [SerializeField] float musicVolume = 0.5f;

    void Start()
    {
        if (music == null) return;

        var source = gameObject.AddComponent<AudioSource>();
        source.clip = music;
        source.volume = musicVolume;
        source.loop = true;
        source.Play();
    }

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

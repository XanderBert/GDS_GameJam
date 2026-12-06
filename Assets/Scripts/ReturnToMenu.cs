using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ReturnToMenu : MonoBehaviour
{
    public void ReturnToMainMenu()
    {
        // The night ended frozen, don't carry that into the menu.
        Time.timeScale = 1f;
        SceneManager.LoadScene("menu");
    }
}

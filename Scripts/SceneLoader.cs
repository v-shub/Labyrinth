using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Header("SceneName")]
    [Tooltip("Сцена по умолчанию для LoadScene() и запасной вариант для LoadPreviousScene()")]
    [SerializeField] private string sceneName = "Menu";

    private const string PrevKey = "PreviousSceneName";

    /// <summary>
    /// Переход на назначенную сцену. Запоминает текущую как предыдущую,
    /// чтобы LoadPreviousScene() мог вернуться.
    /// </summary>
    public void LoadScene()
    {
        RememberCurrentScene();
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// Возврат на сцену, с которой пришли. Текущую сцену не запоминает,
    /// чтобы цепочка «назад» не ломалась.
    /// </summary>
    public void LoadPreviousScene()
    {
        string prev = PlayerPrefs.GetString(PrevKey, "");
        if (string.IsNullOrEmpty(prev))
        {
            Debug.LogWarning($"LoadPreviousScene: предыдущая сцена не записана, грузим '{sceneName}'.");
            SceneManager.LoadScene(sceneName);
            return;
        }
        SceneManager.LoadScene(prev);
    }

    private void RememberCurrentScene()
    {
        PlayerPrefs.SetString(PrevKey, SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();
    }
}
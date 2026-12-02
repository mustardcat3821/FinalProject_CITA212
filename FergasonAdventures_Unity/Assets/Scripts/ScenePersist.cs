using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenePersist : MonoBehaviour
{
    string originalSceneName;

    void Awake()
    {
        originalSceneName = gameObject.scene.name;

        ScenePersist[] scenePersists = FindObjectsByType<ScenePersist>(FindObjectsSortMode.None);

        foreach (ScenePersist scenePersist in scenePersists)
        {
            if (scenePersist == this) { continue; }

            if (scenePersist.originalSceneName == originalSceneName)
            {
                Destroy(gameObject);
                return;
            }
            else
            {
                Destroy(scenePersist.gameObject);
            }
        }

        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != originalSceneName)
        {
            Destroy(gameObject);
        }
    }

    public void ResetScenePersist()
    {
        Destroy(gameObject);
    }
}
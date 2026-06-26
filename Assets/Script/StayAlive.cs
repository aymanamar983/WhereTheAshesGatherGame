using UnityEngine;
using UnityEngine.SceneManagement;

public class GlobalMusic : MonoBehaviour
{
    public static GlobalMusic Instance;
    public AudioSource audioSource;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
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
        // 1. Lower volume in 'IntroRoom Question' - set to 0.1f for a quieter feel
        if (scene.name == "IntroRoom Question")
        {
            audioSource.volume = 0.1f;
        }
        else
        {
            audioSource.volume = 1.0f;
        }

        // 2. Kill the music after 'IntroRoom wallInteraction'
        if (scene.name == "PuzzleRoom Title")
        {
            Destroy(gameObject);
        }
    }
}
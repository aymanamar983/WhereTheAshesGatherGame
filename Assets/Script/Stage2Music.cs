using UnityEngine;
using UnityEngine.SceneManagement;

public class KavadMusic : MonoBehaviour
{
    public static KavadMusic Instance;
    public AudioSource audioSource;

    [Header("Inspector Volume Control")]
    [Range(0f, 1f)]
    public float volumeLevel = 1.0f;

    void Awake()
    {
        // If an instance already exists, we don't need another one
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

    void Update()
    {
        if (audioSource != null && audioSource.volume != volumeLevel)
        {
            audioSource.volume = volumeLevel;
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
        // 1. If we are in any Kavad scene, ensure music plays
        if (scene.name == "kavadRoomIntroTitle" || scene.name == "kavadRoomPlayable" || scene.name == "kavadRoom")
        {
            if (!audioSource.isPlaying) audioSource.Play();

            // Handle the specific volume dip in the final room
            if (scene.name == "kavadRoom")
            {
                volumeLevel = 0.3f;
            }
            else
            {
                volumeLevel = 1.0f;
            }
        }

        // 2. CUT OFF: If we go back to the welcome page, kill this specific player
        if (scene.name == "IntroRoom welcomePage")
        {
            Destroy(gameObject);
        }
    }
}
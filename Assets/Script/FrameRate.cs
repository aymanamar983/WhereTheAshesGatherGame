using UnityEngine;

public class FrameRateLimiter : MonoBehaviour
{
    private static FrameRateLimiter instance;

    void Awake()
    {
        // If an instance already exists, destroy this new one immediately
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        // Otherwise, set this as the instance and make it persistent
        instance = this;
        DontDestroyOnLoad(gameObject);

        Application.targetFrameRate = 59;
    }
}
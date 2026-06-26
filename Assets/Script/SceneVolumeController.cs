using UnityEngine;

public class SceneVolumeController : MonoBehaviour
{
    [Range(0f, 1f)]
    public float targetVolume = 0.5f;
    public float fadeSpeed = 2f;
    private AudioSource musicSource;

    void Start()
    {
        // Search for the object
        GameObject musicObj = GameObject.Find("GlobalMusic");

        if (musicObj != null)
        {
            musicSource = musicObj.GetComponent<AudioSource>();
            Debug.Log("Success: Found GlobalMusic!");
        }
        else
        {
            Debug.LogError("Error: Could not find object named 'GlobalMusic' in the scene. Check your naming!");
        }
    }

    void Update()
    {
        if (musicSource != null)
        {
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, targetVolume, fadeSpeed * Time.deltaTime);
        }
    }
}
using UnityEngine;

public class FlickerEffect : MonoBehaviour
{
    public float stayVisibleDuration = 2.0f; // How many seconds it stays solid
    public float fadeDuration = 0.5f;       // How many seconds it takes to fade
    public float minAlpha = 0.2f;

    private CanvasGroup canvasGroup;
    private float timer;

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    void Update()
    {
        timer += Time.deltaTime;
        float totalCycle = stayVisibleDuration + (fadeDuration * 2);
        float loop = timer % totalCycle;

        if (loop < stayVisibleDuration)
        {
            canvasGroup.alpha = 1.0f; // Stays solid
        }
        else if (loop < stayVisibleDuration + fadeDuration)
        {
            // Fading out
            float t = (loop - stayVisibleDuration) / fadeDuration;
            canvasGroup.alpha = Mathf.Lerp(1.0f, minAlpha, t);
        }
        else
        {
            // Fading back in
            float t = (loop - (stayVisibleDuration + fadeDuration)) / fadeDuration;
            canvasGroup.alpha = Mathf.Lerp(minAlpha, 1.0f, t);
        }
    }
}
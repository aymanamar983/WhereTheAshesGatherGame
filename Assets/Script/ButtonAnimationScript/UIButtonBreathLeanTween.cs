using UnityEngine;
using UnityEngine.UI;

public class UIButtonBreathLeanTween : MonoBehaviour
{
    [Header("Breath Settings")]
    public float scaleAmount = 1.08f;
    public float duration = 0.8f;

    private Vector3 originalScale;
    private int tweenId = -1;

    private void OnEnable()
    {
        originalScale = transform.localScale;
        StartBreath();
    }

    private void OnDisable()
    {
        StopBreath();
    }

    public void StartBreath()
    {
        StopBreath();

        tweenId = LeanTween.scale(
            gameObject,
            originalScale * scaleAmount,
            duration
        )
        .setEaseInOutSine()
        .setLoopPingPong()
        .id;
    }

    public void StopBreath()
    {
        if (tweenId != -1)
        {
            LeanTween.cancel(tweenId);
            tweenId = -1;
        }

        transform.localScale = originalScale;
    }
}
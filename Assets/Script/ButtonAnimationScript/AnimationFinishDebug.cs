using UnityEngine;
using System.Collections;

public class AnimationFinishDebug : MonoBehaviour
{
    [Header("Animator")]
    public Animator animator;

    [Header("Animation State Name")]
    public string animationStateName = "YourAnimationName";

    [Header("Settings")]
    public int layerIndex = 0;

    private bool isChecking;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        PlayAnimationAndCheckFinish();
    }

    public void PlayAnimationAndCheckFinish()
    {
        if (animator == null)
        {
            Debug.LogError("Animator missing!");
            return;
        }

        animator.Play(animationStateName, layerIndex, 0f);

        if (!isChecking)
            StartCoroutine(CheckAnimationFinished());
    }

    private IEnumerator CheckAnimationFinished()
    {
        isChecking = true;

        // Wait one frame so Animator updates to the new animation
        yield return null;

        while (true)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(layerIndex);

            if (stateInfo.IsName(animationStateName) && stateInfo.normalizedTime >= 1f)
            {
                Debug.Log("Animation finished: " + animationStateName);
                break;
            }

            yield return null;
        }

        isChecking = false;
    }
}
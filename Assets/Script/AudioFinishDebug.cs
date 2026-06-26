using UnityEngine;
using System.Collections;

public class AudioFinishDebug : MonoBehaviour
{
    public AudioSource audioSource;

    private void Start()
    {
        //StartCoroutine(PlayAudioAndCheckFinish());
    }

    public void PlayAudio()
    {
        StartCoroutine(PlayAudioAndCheckFinish());
    }

    private IEnumerator PlayAudioAndCheckFinish()
    {
        audioSource.Play();

        yield return new WaitWhile(() => audioSource.isPlaying);

        Debug.Log("Audio finished!");

        yield return new WaitForSeconds(1f);

        SmoothSceneTransition.Instance.FadeToNextLevel();
    }
}
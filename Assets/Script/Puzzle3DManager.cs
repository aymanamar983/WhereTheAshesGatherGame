using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Puzzle3DManager : MonoBehaviour
{
    public static Puzzle3DManager Instance;

    [Header("Puzzle Pieces")]
    public Puzzle3DPiece[] puzzlePieces;

    [Header("Complete Event")]
    public UnityEvent onPuzzleCompleted;

    [Header("Fade Image")]
    public Image fadeImage; // Drag your fade image here

    [Header("Solved Audio")]
    public AudioSource solvedAudioSource; // Drag AudioSource here
    public bool waitForAudioBeforeFade = false;

    private bool puzzleCompleted;

    private void Awake()
    {
        Instance = this;
    }

    public void CheckPuzzleComplete()
    {
        if (puzzleCompleted) return;

        foreach (Puzzle3DPiece piece in puzzlePieces)
        {
            if (!piece.IsPlaced())
                return;
        }

        puzzleCompleted = true;

        Debug.Log("3D Puzzle Completed!");

        onPuzzleCompleted?.Invoke();

        if (solvedAudioSource != null)
        {
            solvedAudioSource.Play();
        }

        StartCoroutine(WaitThenFade());
    }

    private IEnumerator WaitThenFade()
    {
        yield return new WaitForSeconds(1f);

        if (waitForAudioBeforeFade && solvedAudioSource != null)
        {
            while (solvedAudioSource.isPlaying)
            {
                yield return null;
            }
        }

        if (fadeImage != null)
        {
            Color whiteFade = Color.white;
            whiteFade.a = 0f;
            fadeImage.color = whiteFade;
        }

        yield return new WaitForSeconds(3f);

        SmoothSceneTransition.Instance.FadeToNextLevel();
    }
}
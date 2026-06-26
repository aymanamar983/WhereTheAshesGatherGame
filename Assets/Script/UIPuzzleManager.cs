using UnityEngine;
using UnityEngine.Events;

public class UIPuzzleManager : MonoBehaviour
{
    public static UIPuzzleManager Instance;

    [Header("Puzzle Pieces")]
    public UIPuzzlePiece[] puzzlePieces;

    [Header("Complete Event")]
    public UnityEvent onPuzzleCompleted;

    private bool puzzleCompleted;

    private void Awake()
    {
        Instance = this;
    }

    public void CheckPuzzleComplete()
    {
        if (puzzleCompleted) return;

        foreach (UIPuzzlePiece piece in puzzlePieces)
        {
            if (!piece.IsPlaced())
                return;
        }

        puzzleCompleted = true;

        Debug.Log("Puzzle Completed!");

        onPuzzleCompleted?.Invoke();
    }
}
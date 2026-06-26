using UnityEngine;

public class Puzzle3DTarget : MonoBehaviour
{
    [Header("Target ID")]
    public string targetID;

    [Header("Snap Point")]
    public Transform snapPoint;

    [Header("Target Area Collider")]
    public Collider targetAreaCollider;

    private void Awake()
    {
        if (snapPoint == null)
            snapPoint = transform;

        if (targetAreaCollider == null)
            targetAreaCollider = GetComponent<Collider>();
    }
}
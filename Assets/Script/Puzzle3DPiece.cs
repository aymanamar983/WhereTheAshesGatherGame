using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Puzzle3DPiece : MonoBehaviour
{
    [Header("Piece ID")]
    public string pieceID;

    [Header("Correct Target")]
    public Puzzle3DTarget correctTarget;

    [Header("All Targets")]
    public Puzzle3DTarget[] allTargets;

    [Header("Piece Snap Point")]
    public Transform pieceSnapPoint;

    [Header("Snap Settings")]
    public float snapDistance = 0.75f;
    public bool useAngleCheck = false;
    public float snapAngle = 20f;
    public bool snapRotation = true;

    [Header("Target Area Detection")]
    public bool useTargetAreaDetection = true;

    [Tooltip("Distance from piece snap point to target collider surface. Increase if MeshCollider checking feels too strict.")]
    public float targetAreaTolerance = 0.15f;

    [Header("Wrong Target")]
    public bool returnBackIfWrongTarget = true;
    public bool detectWrongTargetByArea = true;
    public float wrongTargetDistance = 0.75f;

    [Header("Dragging")]
    public Camera puzzleCamera;
    public float dragHeightOffset = 0f;
    public bool useCameraFacingDragPlane = true;

    [Header("Rotation While Dragging")]
    public bool allowRotationWhileDragging = true;
    public KeyCode rotateLeftKey = KeyCode.Q;
    public KeyCode rotateRightKey = KeyCode.E;
    public float rotateStep = 90f;

    [Header("Lock Axis")]
    public bool lockY = false;
    public bool lockZ = true;

    [Header("Debug")]
    public bool showDebug = true;

    private bool isDragging;
    private bool isPlaced;

    private Vector3 grabOffset;
    private Vector3 startPosition;
    private Quaternion startRotation;

    private float startY;
    private float startZ;

    private Rigidbody rb;
    private Collider col;
    private Plane dragPlane;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        if (puzzleCamera == null)
            puzzleCamera = Camera.main;

        if (pieceSnapPoint == null)
            pieceSnapPoint = transform;

        startPosition = transform.position;
        startRotation = transform.rotation;

        startY = transform.position.y;
        startZ = transform.position.z;

        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void Update()
    {
        if (!isDragging || isPlaced) return;

        if (allowRotationWhileDragging)
        {
            if (Input.GetKeyDown(rotateLeftKey))
                transform.Rotate(Vector3.forward, rotateStep, Space.World);

            if (Input.GetKeyDown(rotateRightKey))
                transform.Rotate(Vector3.forward, -rotateStep, Space.World);
        }
    }

    private void OnMouseDown()
    {
        if (isPlaced) return;

        isDragging = true;

        if (puzzleCamera == null)
            puzzleCamera = Camera.main;

        CreateDragPlane();

        Vector3 mouseWorldPosition = GetMouseWorldPoint();
        grabOffset = transform.position - mouseWorldPosition;
    }

    private void OnMouseDrag()
    {
        if (!isDragging || isPlaced) return;

        Vector3 mouseWorldPosition = GetMouseWorldPoint();
        Vector3 targetPosition = mouseWorldPosition + grabOffset;

        if (lockY)
            targetPosition.y = startY + dragHeightOffset;

        if (lockZ)
            targetPosition.z = startZ;

        transform.position = targetPosition;
    }

    private void OnMouseUp()
    {
        if (isPlaced) return;

        isDragging = false;
        CheckSnap();
    }

    private void CreateDragPlane()
    {
        if (useCameraFacingDragPlane)
        {
            dragPlane = new Plane(-puzzleCamera.transform.forward, transform.position);
        }
        else
        {
            dragPlane = new Plane(Vector3.up, new Vector3(0f, startY + dragHeightOffset, 0f));
        }
    }

    private Vector3 GetMouseWorldPoint()
    {
        if (puzzleCamera == null)
            puzzleCamera = Camera.main;

        Ray ray = puzzleCamera.ScreenPointToRay(Input.mousePosition);

        if (dragPlane.Raycast(ray, out float distance))
            return ray.GetPoint(distance);

        return transform.position;
    }

    private void CheckSnap()
    {
        if (correctTarget == null)
        {
            Debug.LogWarning(name + " correct target missing.");
            return;
        }

        float correctDistance = GetSnapPointDistance(correctTarget);

        bool distanceOK = correctDistance <= snapDistance;
        bool areaOK = IsInsideTargetArea(correctTarget);
        bool positionOK = distanceOK || areaOK;

        bool angleOK = true;

        if (useAngleCheck)
        {
            Transform targetSnap = GetTargetSnap(correctTarget);

            float zAngle = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.z, targetSnap.eulerAngles.z));
            angleOK = zAngle <= snapAngle;

            if (showDebug)
                Debug.Log(name + " Z Angle: " + zAngle);
        }

        if (showDebug)
        {
            Debug.Log(name + " correct snap distance: " + correctDistance);
            Debug.Log(name + " correct area OK: " + areaOK);
        }

        if (positionOK && angleOK)
        {
            SnapToTarget();
            return;
        }

        Puzzle3DTarget wrongTarget = GetWrongTarget();

        if (wrongTarget != null)
        {
            if (showDebug)
                Debug.Log(name + " dropped on WRONG target: " + wrongTarget.name);

            if (returnBackIfWrongTarget)
                ResetToStart();

            return;
        }

        if (showDebug)
            Debug.Log(name + " not snapped and not on wrong target.");
    }

    private Puzzle3DTarget GetWrongTarget()
    {
        if (allTargets == null || allTargets.Length == 0)
            return null;

        foreach (Puzzle3DTarget target in allTargets)
        {
            if (target == null) continue;
            if (target == correctTarget) continue;

            bool insideWrongArea = false;

            if (detectWrongTargetByArea)
                insideWrongArea = IsInsideTargetArea(target);

            if (insideWrongArea)
                return target;

            float distance = GetSnapPointDistance(target);

            if (showDebug)
                Debug.Log(name + " wrong target check: " + target.name + " distance: " + distance);

            if (distance <= wrongTargetDistance)
                return target;
        }

        return null;
    }

    private bool IsInsideTargetArea(Puzzle3DTarget target)
    {
        if (!useTargetAreaDetection) return false;
        if (target == null) return false;
        if (target.targetAreaCollider == null) return false;
        if (!target.targetAreaCollider.enabled) return false;

        Vector3 checkPoint = pieceSnapPoint != null
            ? pieceSnapPoint.position
            : transform.position;

        Collider targetCollider = target.targetAreaCollider;

        Vector3 closestPoint = targetCollider.ClosestPoint(checkPoint);
        float distance = Vector3.Distance(checkPoint, closestPoint);

        if (showDebug)
            Debug.Log(name + " area check to " + target.name + " = " + distance);

        return distance <= targetAreaTolerance;
    }

    private float GetSnapPointDistance(Puzzle3DTarget target)
    {
        if (target == null) return Mathf.Infinity;

        Transform targetSnap = GetTargetSnap(target);

        Vector3 a = pieceSnapPoint.position;
        Vector3 b = targetSnap.position;

        // Front-facing wall puzzle: compare only X and Y.
        a.z = 0f;
        b.z = 0f;

        return Vector3.Distance(a, b);
    }

    private Transform GetTargetSnap(Puzzle3DTarget target)
    {
        if (target.snapPoint != null)
            return target.snapPoint;

        return target.transform;
    }

    private void SnapToTarget()
    {
        isPlaced = true;
        isDragging = false;

        Transform targetSnap = GetTargetSnap(correctTarget);

        Vector3 snapOffset = transform.position - pieceSnapPoint.position;
        Vector3 finalPosition = targetSnap.position + snapOffset;

        if (lockZ)
            finalPosition.z = startZ;

        if (lockY)
            finalPosition.y = startY + dragHeightOffset;

        transform.position = finalPosition;

        if (snapRotation)
            transform.rotation = targetSnap.rotation;

        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (col != null)
            col.enabled = false;

        Debug.Log(name + " correctly placed!");

        if (Puzzle3DManager.Instance != null)
            Puzzle3DManager.Instance.CheckPuzzleComplete();
    }

    public void ResetToStart()
    {
        isDragging = false;
        isPlaced = false;

        transform.position = startPosition;
        transform.rotation = startRotation;

        if (col != null)
            col.enabled = true;

        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        Debug.Log(name + " returned back to start position.");
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }
}
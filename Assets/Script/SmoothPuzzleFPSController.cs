using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SmoothPuzzleFPSController : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;

    [Header("Movement")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 4.5f;
    public float moveSmoothTime = 0.08f;

    [Header("Gravity")]
    public float gravity = -25f;
    public float groundedForce = -2f;

    [Header("Control")]
    public bool canMove = true;
    public bool canLook = true;

    [Header("Mouse Look")]
    public float mouseSensitivity = 1.5f;
    public float lookSmoothTime = 0.02f;
    public float minLookAngle = -80f;
    public float maxLookAngle = 80f;

    [Header("Page Control")]
    public KeyCode interactKey = KeyCode.E;
    public int triggerEnterPageIndex = 0;

    [Header("Scene Change")]
    public bool changeSceneOnEKey = true;

    private CharacterController characterController;

    private Vector3 currentMove;
    private Vector3 moveVelocity;
    private float verticalVelocity;

    private float cameraPitch;

    private float currentMouseX;
    private float currentMouseY;
    private float mouseXVelocity;
    private float mouseYVelocity;

    private bool isInsideStopTrigger = false;
    private bool triggerActivated = false;
    private bool page0Activated = false;
    private bool sceneChangeStarted = false;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (canLook)
        {
            Look();
        }

        if (canMove)
        {
            Move();
        }
        else
        {
            StopMovement();
        }

        CheckEKeyForSceneChange();
    }

    private void CheckEKeyForSceneChange()
    {
        if (!Input.GetKeyDown(interactKey)) return;

        Debug.Log("E key pressed.");

        if (!page0Activated)
        {
            Debug.Log("E blocked: Page 0 not activated yet.");
            return;
        }

        

        if (sceneChangeStarted)
        {
            Debug.Log("E blocked: Scene change already started.");
            return;
        }

        sceneChangeStarted = true;

        canMove = false;
        canLook = false;

        currentMove = Vector3.zero;
        moveVelocity = Vector3.zero;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (changeSceneOnEKey)
        {
            if (SmoothSceneTransition.Instance != null)
            {
                SmoothSceneTransition.Instance.FadeToNextLevel();
            }
            else
            {
                sceneChangeStarted = false;
                Debug.LogWarning("SmoothSceneTransition Instance not found.");
            }
        }
    }

    private void Move()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 input = new Vector3(horizontal, 0f, vertical);
        input = Vector3.ClampMagnitude(input, 1f);

        bool sprint = Input.GetKey(KeyCode.LeftShift);
        float speed = sprint ? sprintSpeed : walkSpeed;

        Vector3 targetMove =
            transform.right * input.x +
            transform.forward * input.z;

        targetMove *= speed;

        currentMove = Vector3.SmoothDamp(
            currentMove,
            targetMove,
            ref moveVelocity,
            moveSmoothTime
        );

        ApplyGravity();

        Vector3 finalMove = currentMove;
        finalMove.y = verticalVelocity;

        characterController.Move(finalMove * Time.deltaTime);
    }

    private void ApplyGravity()
    {
        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = groundedForce;
            }
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private void StopMovement()
    {
        currentMove = Vector3.zero;
        moveVelocity = Vector3.zero;

        ApplyGravity();

        Vector3 gravityMove = new Vector3(0f, verticalVelocity, 0f);
        characterController.Move(gravityMove * Time.deltaTime);
    }

    private void Look()
    {
        if (playerCamera == null) return;

        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

        currentMouseX = Mathf.SmoothDamp(
            currentMouseX,
            mouseX,
            ref mouseXVelocity,
            lookSmoothTime
        );

        currentMouseY = Mathf.SmoothDamp(
            currentMouseY,
            mouseY,
            ref mouseYVelocity,
            lookSmoothTime
        );

        transform.Rotate(Vector3.up * currentMouseX);

        cameraPitch -= currentMouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, minLookAngle, maxLookAngle);

        playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("StopTrigger")) return;

        isInsideStopTrigger = true;

        Debug.Log("Player entered StopTrigger.");

        // Show page only first time
        if (!triggerActivated)
        {
            triggerActivated = true;

            if (PageSwitcherSimple.Instance != null)
            {
                PageSwitcherSimple.Instance.ShowPage(triggerEnterPageIndex);
            }
            else
            {
                Debug.LogWarning("PageSwitcherSimple Instance not found.");
            }

            page0Activated = true;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("StopTrigger")) return;

        // Extra safety. Sometimes OnTriggerEnter can miss depending on spawn/enable timing.
        isInsideStopTrigger = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("StopTrigger")) return;

        isInsideStopTrigger = false;

        Debug.Log("Player exited StopTrigger.");
    }
}
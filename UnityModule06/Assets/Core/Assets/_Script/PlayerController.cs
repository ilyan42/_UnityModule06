using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Animator animator;
    public float walkSpeed = 3.5f;
    public float rotationSpeed = 10f;
    
    [Header("Camera Settings")]
    public Transform cameraTransform;
    public float mouseSensitivity = 2f;
    public float minVerticalAngle = -30f;
    public float maxVerticalAngle = 60f;
    
    private float cameraVerticalRotation = 0f;
    private float cameraHorizontalRotation = 0f;

    [Header("View Points")]
    public Vector3 fpsViewOffset = new Vector3(0f, 1.25f, 1f);
    public Vector3 tpsViewPointOffset = new Vector3(0f, 1.64f, -2.35f);
    private bool isFPSView = false;
    private Transform tpsOriginalParent;
    private Vector3 tpsOriginalLocalPos;
    private Quaternion tpsOriginalLocalRot;

    [Header("Camera Collision")]
    public float cameraCollisionRadius = 0.2f;
    public LayerMask collisionMask;

    private GameManager gameManager;

    void Start()
    {
        animator = GetComponent<Animator>();
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log("Initial TPS View Point Offset: " + tpsViewPointOffset);

        if (cameraTransform != null)
        {
            tpsOriginalParent = cameraTransform.parent;
            tpsOriginalLocalPos = cameraTransform.localPosition;
            tpsOriginalLocalRot = cameraTransform.localRotation;
        }
        gameManager = FindObjectOfType<GameManager>();
    }

    void Update()
    {
        if (gameManager != null && (gameManager.isGameOver || gameManager.isVictory))
        {
            return;
        }

        if (isFPSView)
        {
            HandleCameraRotation_FPS();
            HandleMovement_FPS();
        }
        else
        {
            HandleCameraRotation_TPS();
            HandleMovement_TPS();
            HandleCameraCollision();
        }
        
        HandleViewSwitch();
    }
    
    void HandleCameraRotation_FPS()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        
        Vector2 mouseDelta = mouse.delta.ReadValue();
        float horizontalRotation = mouseDelta.x * mouseSensitivity;
        transform.Rotate(0, horizontalRotation, 0);
        
        cameraVerticalRotation -= mouseDelta.y * mouseSensitivity;
        cameraVerticalRotation = Mathf.Clamp(cameraVerticalRotation, minVerticalAngle, maxVerticalAngle);
        
        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(cameraVerticalRotation, 0, 0);
        }
        
        HandleCursorToggle(mouse);
    }

    void HandleCameraRotation_TPS()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        
        Vector2 mouseDelta = mouse.delta.ReadValue();
        
        // Rotation horizontale indépendante de la caméra
        cameraHorizontalRotation += mouseDelta.x * mouseSensitivity;
        
        // Rotation verticale de la caméra
        cameraVerticalRotation -= mouseDelta.y * mouseSensitivity;
        cameraVerticalRotation = Mathf.Clamp(cameraVerticalRotation, minVerticalAngle, maxVerticalAngle);
        
        // Appliquer les rotations à la caméra (pas au joueur)
        if (tpsOriginalParent != null)
        {
            tpsOriginalParent.rotation = Quaternion.Euler(0, cameraHorizontalRotation, 0);
        }
        
        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(cameraVerticalRotation, 0, 0);
        }
        
        HandleCursorToggle(mouse);
    }

    void HandleCursorToggle(Mouse mouse)
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void HandleMovement_FPS()
    {
        var keyboard = Keyboard.current;
        Vector3 input = Vector3.zero;
        
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) input += transform.forward;
            if (keyboard.sKey.isPressed) input -= transform.forward;
            if (keyboard.aKey.isPressed) input -= transform.right;
            if (keyboard.dKey.isPressed) input += transform.right;
        }

        if (input.sqrMagnitude > 0.01f)
        {
            input = input.normalized;
            transform.Translate(input * walkSpeed * Time.deltaTime, Space.World);
            animator.SetBool("IsWalking", true);
        }
        else
        {
            animator.SetBool("IsWalking", false);
        }
    }
    
    void HandleMovement_TPS()
    {
        var keyboard = Keyboard.current;
        Vector3 moveInput = Vector3.zero;
        
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) moveInput += Vector3.forward;
            if (keyboard.sKey.isPressed) moveInput += Vector3.back;
            if (keyboard.aKey.isPressed) moveInput += Vector3.left;
            if (keyboard.dKey.isPressed) moveInput += Vector3.right;
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            moveInput = moveInput.normalized;
            
            // Calculer la direction basée sur la caméra
            Vector3 cameraForward = Vector3.forward;
            Vector3 cameraRight = Vector3.right;
            
            if (tpsOriginalParent != null)
            {
                cameraForward = tpsOriginalParent.forward;
                cameraRight = tpsOriginalParent.right;
            }
            
            // Projeter sur le plan horizontal
            cameraForward.y = 0f;
            cameraRight.y = 0f;
            cameraForward.Normalize();
            cameraRight.Normalize();
            
            // Direction de mouvement relative à la caméra
            Vector3 moveDirection = cameraForward * moveInput.z + cameraRight * moveInput.x;
            
            // Faire tourner le joueur progressivement vers la direction
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
            
            // Déplacer le joueur dans la direction où il regarde
            transform.Translate(Vector3.forward * walkSpeed * Time.deltaTime, Space.Self);
            
            animator.SetBool("IsWalking", true);
        }
        else
        {
            animator.SetBool("IsWalking", false);
        }
    }

    void HandleViewSwitch()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.cKey.wasPressedThisFrame)
            {
                if (!isFPSView)
                {
                    Debug.Log("Switching to FPS view");
                    isFPSView = true;
                    HandleView_FPS();
                }
                else
                {
                    Debug.Log("Switching to TPS view");
                    isFPSView = false;
                    HandleView_TPS();
                }
            }
            
            // Debug key pickup
            if (keyboard.rKey.wasPressedThisFrame)
            {
                Debug.Log("Picked up a key!");
                OpenDoor[] doors = FindObjectsOfType<OpenDoor>();
                foreach (OpenDoor door in doors)
                {
                    door.AddKey();
                    Debug.Log("Key added to door!");
                }
            }
        }
    }

    void HandleView_FPS()
    {
        if (cameraTransform == null) return;
        isFPSView = true;
        cameraTransform.SetParent(transform);
        cameraTransform.localPosition = fpsViewOffset;
        cameraTransform.localRotation = Quaternion.identity;
        cameraVerticalRotation = 0f;
    }

    void HandleView_TPS()
    {
        if (cameraTransform == null) return;
        isFPSView = false;
        cameraTransform.SetParent(tpsOriginalParent, false);
        cameraTransform.localPosition = tpsOriginalLocalPos;
        cameraTransform.localRotation = tpsOriginalLocalRot;
        cameraVerticalRotation = 0f;
        
        // Initialiser la rotation horizontale de la caméra selon le joueur
        if (tpsOriginalParent != null)
        {
            cameraHorizontalRotation = transform.eulerAngles.y;
            tpsOriginalParent.rotation = Quaternion.Euler(0, cameraHorizontalRotation, 0);
        }
    }

    void HandleCameraCollision()
    {
        if (cameraTransform == null || isFPSView) return;

        Vector3 targetPosition = tpsOriginalParent.TransformPoint(tpsViewPointOffset);
        Vector3 direction = targetPosition - transform.position;
        
        if (Physics.SphereCast(transform.position, cameraCollisionRadius, direction.normalized, 
            out RaycastHit hit, tpsViewPointOffset.magnitude, collisionMask))
        {
            cameraTransform.position = hit.point + hit.normal * cameraCollisionRadius;
        }
        else
        {
            cameraTransform.position = targetPosition;
        }
    }
}
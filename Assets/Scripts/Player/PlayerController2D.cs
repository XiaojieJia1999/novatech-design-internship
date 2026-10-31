using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;


public class PlayerController2D : MonoBehaviour
{
    private const string IsMovingParameter = "isMoving";
    private const string FacingDirectionParameter = "facingDirection";
    private const int FacingDown = 0;
    private const int FacingUp = 1;
    private const int FacingSide = 2;

    // Public variables
    public float speed = 5f; // The speed at which the player moves
    public bool canMoveDiagonally = true; // Controls whether the player can move diagonally
    public InputActionReference moveAction;
    public DialogueRunner dialogueRunner;

    // Private variables 
    private Rigidbody2D rb; // Reference to the Rigidbody2D component attached to the player
    private Vector2 movement; // Stores the direction of player movement
    private bool isMovingHorizontally = true; // Flag to track if the player is moving horizontally
    Animator animator;
    private SpriteRenderer spriteRenderer;
    private RuntimeAnimatorController cachedController;
    private bool hasIsMovingParameter;
    private bool hasFacingDirectionParameter;
    private int facingDirection = FacingDown;
    private bool facingLeft;


    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Enable();
        }
        // Get the score text label from the UI Document        
    }

    void Start()
    {
        // Initialize the Rigidbody2D component
        rb = GetComponent<Rigidbody2D>();
        // Prevent the player from rotating
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        RefreshAnimatorParameterCache();

        if (dialogueRunner == null)
        {
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }
    }

    void Update()
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || DialogueHistoryManager.BlocksGameplayInput)
        {
            movement = Vector2.zero;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
            ApplyAnimatorState(false);
            return;
        }

        if (IsDialogueRunning())
        {
            movement = Vector2.zero;
            ApplyAnimatorState(false);
            return;
        }

        // Get player input from keyboard or controller
        Vector2 moveInput = moveAction == null || moveAction.action == null
            ? Vector2.zero
            : moveAction.action.ReadValue<Vector2>();
        
        float horizontalInput = moveInput.x;
        float verticalInput = moveInput.y;

        // Check if diagonal movement is allowed
        if (canMoveDiagonally)
        {
            // Set movement direction based on input
            movement = new Vector2(horizontalInput, verticalInput);
            // Optionally rotate the player based on movement direction
            RotatePlayer(horizontalInput, verticalInput);
        }
        else
        {
            // Determine the priority of movement based on input
            if (horizontalInput != 0)
            {
                isMovingHorizontally = true;
            }
            else if (verticalInput != 0)
            {
                isMovingHorizontally = false;
            }

            // Set movement direction and optionally rotate the player
            if (isMovingHorizontally)
            {
                movement = new Vector2(horizontalInput, 0);
                RotatePlayer(horizontalInput, 0);
            }
            else
            {
                movement = new Vector2(0, verticalInput);
                RotatePlayer(0, verticalInput);
            }
        }

        bool isMoving = movement != Vector2.zero;
        UpdateFacingDirection(movement);
        ApplyAnimatorState(isMoving);


    }

    void FixedUpdate()
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || DialogueHistoryManager.BlocksGameplayInput)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (IsDialogueRunning())
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Apply movement to the player in FixedUpdate for physics consistency
        rb.linearVelocity = movement * speed;
    }

    void RotatePlayer(float x, float y)
    {
        // If there is no input, do not rotate the player
        if (x == 0 && y == 0) return;

        // Calculate the rotation angle based on input direction
        float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
        // Apply the rotation to the player
        //transform.rotation = Quaternion.Euler(0, 0, angle); 
    }

    private void OnDisable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Disable();
        }
    }

    private bool IsDialogueRunning()
    {
        if (dialogueRunner == null)
        {
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }

        return dialogueRunner != null && dialogueRunner.IsDialogueRunning &&
            !OfficeSmallTalkController.AllowsMovement(dialogueRunner);
    }

    private void UpdateFacingDirection(Vector2 direction)
    {
        if (direction == Vector2.zero)
        {
            return;
        }

        if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
        {
            facingDirection = FacingSide;
            facingLeft = direction.x < 0f;
            return;
        }

        facingDirection = direction.y > 0f ? FacingUp : FacingDown;
        facingLeft = false;
    }

    private void ApplyAnimatorState(bool isMoving)
    {
        if (animator == null)
        {
            return;
        }

        RefreshAnimatorParameterCache();

        if (hasIsMovingParameter)
        {
            animator.SetBool(IsMovingParameter, isMoving);
        }

        if (hasFacingDirectionParameter)
        {
            animator.SetInteger(FacingDirectionParameter, facingDirection);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection == FacingSide && facingLeft;
        }
    }

    private void RefreshAnimatorParameterCache()
    {
        if (animator == null || animator.runtimeAnimatorController == cachedController)
        {
            return;
        }

        cachedController = animator.runtimeAnimatorController;
        hasIsMovingParameter = false;
        hasFacingDirectionParameter = false;

        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == IsMovingParameter)
            {
                hasIsMovingParameter = true;
            }
            else if (parameter.name == FacingDirectionParameter)
            {
                hasFacingDirectionParameter = true;
            }
        }
    }
    
}

using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

public class PlayerShooter : MonoBehaviour {
    [Header("Movement Settings")]
    public float moveSpeed = 10f;
    public float bound; // Limit movement

    [Header("Input Bindings")]
    // Drag and drop your Input Actions here in the Inspector
    public InputActionAsset inputActions; // Reference to the Input Action Asset (optional, for organization)
    public InputActionReference moveAction;
    public InputActionReference shootAction;

    public Transform ammoHoldPoint;

    private PlayScreen playScreen;
    private SpawnManager spawnManager;

    private Projectile currentAmmo;

    // Use VContainer instead of FindFirstObjectByType!
    [Inject]
    public void Construct(SpawnManager spawnManager, PlayScreen playScreen) {
        this.playScreen = playScreen;
        this.spawnManager = spawnManager;
    }

    private void OnEnable() {
        // 1. Subscribe to the Shoot Event
        // This means OnShoot is ONLY called when the button is actually pressed!
        if ( shootAction != null ) {
            shootAction.action.performed += OnShoot;
            shootAction.action.Enable();
        }

        if ( moveAction != null ) {
            moveAction.action.Enable();
        }
    }

    private void OnDisable() {
        // CRITICAL: Always unsubscribe from events to prevent memory leaks
        if ( shootAction != null ) {
            shootAction.action.performed -= OnShoot;
            shootAction.action.Disable();
        }

        if ( moveAction != null ) {
            moveAction.action.Disable();
        }
    }

    private void Start() {
        bound = playScreen.blockSize.Value * 4.5f; // Assuming 10 columns, we want to limit to 4.5 blocks from center in either direction
        Reload();
    }

    private void Update() {
        // We only check movement in Update because it is continuous
        HandleMovement();
    }

    private void HandleMovement() {
        if ( moveAction == null ) return;

        // 2. Read the continuous input value (Returns -1 for Left, 1 for Right, 0 for idle)
        float input = moveAction.action.ReadValue<float>();

        if ( input != 0 ) {
            Vector3 newPos = transform.position + (Vector3.right * input * moveSpeed * Time.deltaTime);

            // 3. I added the Mathf.Clamp you mentioned in your comments!
            // This physically prevents the player from sliding off the screen.
            newPos.x = Mathf.Clamp(newPos.x, -bound, bound);

            transform.position = newPos;
        }
    }

    // 4. The Event Callback (Replaces HandleShooting)
    private void OnShoot(InputAction.CallbackContext context) {
        if ( currentAmmo != null ) {
            // Launch held block
            currentAmmo.Launch();

            // 2. Clear hands to prevent NullReference exceptions
            currentAmmo = null;

            // 3. Reload
            Reload();
        }
    }

    private void Reload() {
        currentAmmo = spawnManager.SpawnPlayerProjectile(ammoHoldPoint);
    }
}
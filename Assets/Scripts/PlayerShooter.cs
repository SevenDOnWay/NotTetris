using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

public class PlayerShooter : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 10f;
    public float bound; // Limit movement
    public float leftOffSet;
    public float rightOffSet;

    [Header("Input Bindings")]
    // Drag and drop your Input Actions here in the Inspector
    public InputActionAsset inputActions; // Reference to the Input Action Asset (optional, for organization)
    public InputActionReference moveAction;
    public InputActionReference shootAction;

    public Transform ammoHoldPoint;

    [Header("Ghost Preview")]
    [SerializeField] private bool showGhostPreview = true;
    [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.35f;
    [SerializeField] private int ghostSortingOrderOffset = 1;

    private PlayScreen playScreen;
    private SpawnManager spawnManager;
    private GridManager gridManager;

    private Projectile currentAmmo;
    private bool usedFallbackShootLastFrame;
    private readonly List<Vector2Int> currentAmmoOffsets = new List<Vector2Int>();
    private readonly List<SpriteRenderer> ghostRenderers = new List<SpriteRenderer>();
    private Transform ghostPreviewRoot;

    // Use VContainer instead of FindFirstObjectByType!
    [Inject]
    public void Construct(SpawnManager spawnManager, PlayScreen playScreen, GridManager gridManager)
    {
        this.playScreen = playScreen;
        this.spawnManager = spawnManager;
        this.gridManager = gridManager;
    }

    private void OnEnable()
    {
        // 1. Subscribe to the Shoot Event
        // This means OnShoot is ONLY called when the button is actually pressed!
        if (shootAction != null)
        {
            shootAction.action.performed += OnShoot;
            shootAction.action.Enable();
        }

        if (moveAction != null)
        {
            moveAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        // CRITICAL: Always unsubscribe from events to prevent memory leaks
        if (shootAction != null)
        {
            shootAction.action.performed -= OnShoot;
            shootAction.action.Disable();
        }

        if (moveAction != null)
        {
            moveAction.action.Disable();
        }

        HideGhostPreview();
    }

    private void OnDestroy()
    {
        if (ghostPreviewRoot != null)
        {
            Destroy(ghostPreviewRoot.gameObject);
        }
    }

    private void Start()
    {
        int gridWidth = gridManager != null ? gridManager.width : 10;
        bound = playScreen.blockSize.Value * (gridWidth - 1) / 2f;
        if (ammoHoldPoint == null)
        {
            ammoHoldPoint = transform;
        }

        Reload();
    }

    private void Update()
    {
        // We only check movement in Update because it is continuous
        HandleMovement();
        HandleFallbackShooting();
        UpdateGhostPreview();
    }

    private void HandleMovement()
    {
        // 2. Read the continuous input value (Returns -1 for Left, 1 for Right, 0 for idle)
        float input = ReadHorizontalInput();

        if (input != 0)
        {
            Vector3 newPos = transform.position + (Vector3.right * input * moveSpeed * Time.deltaTime);

            // 3. I added the Mathf.Clamp you mentioned in your comments!
            // This physically prevents the player from sliding off the screen.
            newPos.x = Mathf.Clamp(newPos.x, GetLeftBound(), GetRightBound());

            transform.position = newPos;
        }
    }

    private float ReadHorizontalInput()
    {
        if (moveAction != null)
        {
            return moveAction.action.ReadValue<Vector2>().x;
        }

        float input = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input += 1f;
        }

        if (Gamepad.current != null)
        {
            input += Gamepad.current.leftStick.ReadValue().x;
        }

        return Mathf.Clamp(input, -1f, 1f);
    }

    private void HandleFallbackShooting()
    {
        if (shootAction != null) return;

        bool shootPressed = false;

        if (Keyboard.current != null)
        {
            shootPressed |= Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed;
        }

        if (Mouse.current != null)
        {
            shootPressed |= Mouse.current.leftButton.isPressed;
        }

        if (Gamepad.current != null)
        {
            shootPressed |= Gamepad.current.buttonSouth.isPressed || Gamepad.current.buttonWest.isPressed;
        }

        if (shootPressed && !usedFallbackShootLastFrame)
        {
            ShootHeldBlock();
        }

        usedFallbackShootLastFrame = shootPressed;
    }

    // 4. The Event Callback (Replaces HandleShooting)
    private void OnShoot(InputAction.CallbackContext context)
    {
        ShootHeldBlock();
    }

    private void ShootHeldBlock()
    {
        if (currentAmmo != null)
        {
            SnapCurrentAmmoToGridColumn();

            // Launch held block
            currentAmmo.Launch();

            // 2. Clear hands to prevent NullReference exceptions
            currentAmmo = null;
            HideGhostPreview();

            // 3. Reload
            Reload();
        }
    }

    private void Reload()
    {
        if (spawnManager == null)
        {
            Debug.LogError("PlayerShooter cannot reload because SpawnManager was not injected.");
            return;
        }

        currentAmmo = spawnManager.SpawnPlayerProjectile(ammoHoldPoint);
        CalculateReloadOffsets();
        CacheCurrentAmmoOffsets();
        RebuildGhostPreview();
        ClampPositionIntoGrid();
        UpdateGhostPreview();
    }

    private void SnapCurrentAmmoToGridColumn()
    {
        if (currentAmmo == null || gridManager == null || gridManager.gridContainer == null) return;
        if (!TryGetCurrentAmmoOriginX(out int originX)) return;

        Vector3 localGridPosition = gridManager.GetBrickWorldPosition(new Vector2Int(originX, 0), gridManager.blockSize);
        Vector3 worldGridPosition = gridManager.gridContainer.TransformPoint(localGridPosition);
        Vector3 ammoPosition = currentAmmo.transform.position;
        ammoPosition.x = worldGridPosition.x;
        currentAmmo.transform.position = ammoPosition;
    }

    private void CalculateReloadOffsets()
    {
        leftOffSet = 0f;
        rightOffSet = 0f;

        if (currentAmmo == null) return;

        Transform ammoTransform = currentAmmo.transform;
        float pivotX = ammoTransform.position.x;
        float minX = pivotX;
        float maxX = pivotX;

        for (int i = 0; i < ammoTransform.childCount; i++)
        {
            float childX = ammoTransform.GetChild(i).position.x;
            if (childX < minX) minX = childX;
            if (childX > maxX) maxX = childX;
        }

        leftOffSet = pivotX - minX;
        rightOffSet = maxX - pivotX;
    }

    private void ClampPositionIntoGrid()
    {
        Vector3 newPos = transform.position;
        newPos.x = Mathf.Clamp(newPos.x, GetLeftBound(), GetRightBound());
        transform.position = newPos;
    }

    private float GetLeftBound()
    {
        return GetGridCenterX() - bound + leftOffSet;
    }

    private float GetRightBound()
    {
        return GetGridCenterX() + bound - rightOffSet;
    }

    private float GetGridCenterX()
    {
        return gridManager != null && gridManager.gridContainer != null
            ? gridManager.gridContainer.TransformPoint(Vector3.zero).x
            : 0f;
    }

    private void CacheCurrentAmmoOffsets()
    {
        currentAmmoOffsets.Clear();

        if (currentAmmo == null || gridManager == null) return;

        float bSize = GetPreviewBlockSize();
        if (bSize <= 0f || gridManager.gridContainer == null) return;

        Transform ammoTransform = currentAmmo.transform;
        Vector3 ammoGridLocalPosition = gridManager.gridContainer.InverseTransformPoint(ammoTransform.position);
        currentAmmoOffsets.Add(Vector2Int.zero);

        for (int i = 0; i < ammoTransform.childCount; i++)
        {
            Transform child = ammoTransform.GetChild(i);
            Vector3 childGridLocalPosition = gridManager.gridContainer.InverseTransformPoint(child.position);
            Vector3 childGridOffset = childGridLocalPosition - ammoGridLocalPosition;
            int childOffsetX = Mathf.RoundToInt(childGridOffset.x / bSize);
            int childOffsetY = Mathf.RoundToInt(-childGridOffset.y / bSize);
            currentAmmoOffsets.Add(new Vector2Int(childOffsetX, childOffsetY));
        }
    }

    private void RebuildGhostPreview()
    {
        EnsureGhostPreviewRoot();
        SetGhostRendererCount(currentAmmoOffsets.Count);
        CopyCurrentAmmoVisualsToGhost();
    }

    private void EnsureGhostPreviewRoot()
    {
        if (ghostPreviewRoot != null) return;

        GameObject root = new GameObject("ShotGhostPreview");
        ghostPreviewRoot = root.transform;
    }

    private void SetGhostRendererCount(int targetCount)
    {
        EnsureGhostPreviewRoot();

        while (ghostRenderers.Count < targetCount)
        {
            GameObject ghostBlock = new GameObject($"GhostBlock_{ghostRenderers.Count}");
            ghostBlock.transform.SetParent(ghostPreviewRoot);
            ghostBlock.transform.localRotation = Quaternion.identity;
            ghostBlock.transform.localScale = Vector3.one * GetPreviewBlockSize();

            SpriteRenderer spriteRenderer = ghostBlock.AddComponent<SpriteRenderer>();
            ghostRenderers.Add(spriteRenderer);
        }

        for (int i = 0; i < ghostRenderers.Count; i++)
        {
            ghostRenderers[i].gameObject.SetActive(i < targetCount);
        }
    }

    private void CopyCurrentAmmoVisualsToGhost()
    {
        if (currentAmmo == null || ghostRenderers.Count == 0) return;

        SpriteRenderer rootRenderer = currentAmmo.GetComponent<SpriteRenderer>();
        ApplyGhostRendererVisual(rootRenderer, ghostRenderers[0]);

        for (int i = 1; i < currentAmmoOffsets.Count && i < ghostRenderers.Count; i++)
        {
            SpriteRenderer sourceRenderer = currentAmmo.transform.GetChild(i - 1).GetComponent<SpriteRenderer>();
            ApplyGhostRendererVisual(sourceRenderer != null ? sourceRenderer : rootRenderer, ghostRenderers[i]);
        }
    }

    private void ApplyGhostRendererVisual(SpriteRenderer source, SpriteRenderer target)
    {
        if (source == null || target == null) return;

        target.sprite = source.sprite;
        target.sharedMaterial = source.sharedMaterial;
        target.sortingLayerID = source.sortingLayerID;
        target.sortingOrder = source.sortingOrder + ghostSortingOrderOffset;

        Color color = source.color;
        color.a = ghostAlpha;
        target.color = color;
    }

    private void UpdateGhostPreview()
    {
        if (!showGhostPreview || currentAmmo == null || gridManager == null || gridManager.gridContainer == null || gridManager.GetGrid() == null || currentAmmoOffsets.Count == 0)
        {
            HideGhostPreview();
            return;
        }

        if (!TryGetCurrentAmmoOriginX(out int originX) || !TryFindGhostOrigin(originX, out Vector2Int ghostOrigin))
        {
            HideGhostPreview();
            return;
        }

        EnsureGhostPreviewRoot();
        ghostPreviewRoot.SetParent(gridManager.gridContainer, false);
        ghostPreviewRoot.gameObject.SetActive(true);
        SetGhostRendererCount(currentAmmoOffsets.Count);

        for (int i = 0; i < currentAmmoOffsets.Count; i++)
        {
            Vector2Int ghostPos = ghostOrigin + currentAmmoOffsets[i];
            Transform ghostTransform = ghostRenderers[i].transform;
            ghostTransform.localPosition = gridManager.GetBrickWorldPosition(ghostPos, gridManager.blockSize);
            ghostTransform.localRotation = Quaternion.identity;
            ghostTransform.localScale = Vector3.one * gridManager.blockSize;
        }
    }

    private bool TryGetCurrentAmmoOriginX(out int originX)
    {
        originX = 0;

        if (currentAmmo == null || gridManager == null || gridManager.gridContainer == null) return false;

        float bSize = gridManager.blockSize;
        if (bSize <= 0f) return false;

        Vector3 localPos = gridManager.gridContainer.InverseTransformPoint(currentAmmo.transform.position);
        float startX = (gridManager.width - 1) * bSize / 2f;
        originX = Mathf.RoundToInt((localPos.x + startX) / bSize);
        return true;
    }

    private bool TryFindGhostOrigin(int originX, out Vector2Int ghostOrigin)
    {
        ghostOrigin = Vector2Int.zero;

        int minOffsetY = 0;
        int maxOffsetY = 0;
        foreach (Vector2Int offset in currentAmmoOffsets)
        {
            if (offset.y < minOffsetY) minOffsetY = offset.y;
            if (offset.y > maxOffsetY) maxOffsetY = offset.y;
        }

        int startY = gridManager.height - 1 - maxOffsetY;
        int topY = -minOffsetY;
        if (startY < topY) return false;

        bool foundOpenCell = false;
        Vector2Int lastOpenOrigin = Vector2Int.zero;

        for (int y = startY; y >= topY; y--)
        {
            Vector2Int candidateOrigin = new Vector2Int(originX, y);
            if (ShapeWouldCollide(candidateOrigin))
            {
                if (!foundOpenCell) return false;

                ghostOrigin = lastOpenOrigin;
                return true;
            }

            foundOpenCell = true;
            lastOpenOrigin = candidateOrigin;
        }

        if (!foundOpenCell) return false;

        ghostOrigin = lastOpenOrigin;
        return true;
    }

    private bool ShapeWouldCollide(Vector2Int origin)
    {
        foreach (Vector2Int offset in currentAmmoOffsets)
        {
            Vector2Int pos = origin + offset;

            if (pos.x < 0 || pos.x >= gridManager.width || pos.y < 0 || pos.y >= gridManager.height)
            {
                return true;
            }

            if (gridManager.IsPositionOccupied(pos))
            {
                return true;
            }
        }

        return false;
    }

    private void HideGhostPreview()
    {
        if (ghostPreviewRoot != null)
        {
            ghostPreviewRoot.gameObject.SetActive(false);
        }
    }

    private float GetPreviewBlockSize()
    {
        if (gridManager != null && gridManager.blockSize > 0f) return gridManager.blockSize;
        if (playScreen != null && playScreen.blockSize.HasValue) return playScreen.blockSize.Value;
        return 0f;
    }
}

using UnityEngine;
using VContainer;
using VContainer.Unity;

public class SpawnManager : MonoBehaviour {
    [Header("Dependencies")]
    public GameObject singleBlockPrefab;
    public GameObject projectilePrefab;

    [Header("Play Area")]
    [SerializeField] private Sprite visibleGroundMaskSprite;
    [SerializeField] private int visibleGroundStartRow = 5;
    [SerializeField] private int visibleGroundEndRow = 21;
    [SerializeField] private int upperBoundRow = 4;
    [SerializeField] private int lowerBoundRow = 21;

    [Header("Vcontainer")]
    private BlockFactory blockFactory;
    private GridManager gridManager;
    private PlayScreen playScreen;
    private IObjectResolver resolver;

    [Header("const")]
    const int column = 10;
    const int row = 23;
    const string upperBoundTag = "UpperBound";
    const string lowerBoundTag = "LowerBound";
    const string upperBoundName = "UpperBound";
    const string lowerBoundName = "LowerBound";
    const string visiblePlayGroundName = "VisiblePlayGround";

    float blockSize;

    //Events
    public event System.Action<Vector2Int, GameObject> RegisterBlock;

    [Inject]
    public void Construct( BlockFactory factory, GridManager grid, PlayScreen playScreen, IObjectResolver resolver ) {
        this.blockFactory = factory;
        this.gridManager = grid;
        this.playScreen = playScreen;
        this.resolver = resolver;
    }

    public void Start() {
        blockSize = playScreen.blockSize.Value;
        this.gridManager.OnBlockSpawnNeeded += SpawnFallingShape;
        this.RegisterBlock += gridManager.RegisterBlock;

        SpawnUpperBound();
        SpawnLowerBound();
        SpawnVisiblePlayGround();
    }

    #region Setup Bounds and Play Area
    public void SpawnUpperBound() {
        GameObject upperBound = GetOrCreateGameObject(upperBoundName);

        Vector3 topRowCenter = GetGridWorldPosition(new Vector2Int((column / 2), upperBoundRow));
        upperBound.transform.position = new Vector3(GetGridWorldCenterX(), topRowCenter.y + blockSize / 2f, 0f);
        upperBound.transform.localScale = Vector3.one;
        TrySetTag(upperBound, upperBoundTag);

        BoxCollider2D boxCollider2D = upperBound.GetComponent<BoxCollider2D>();
        if ( boxCollider2D == null ) boxCollider2D = upperBound.AddComponent<BoxCollider2D>();
        boxCollider2D.isTrigger = true;
        boxCollider2D.size = new Vector2(blockSize * column, blockSize);
        boxCollider2D.offset = Vector2.zero;
    }

    public void SpawnLowerBound() {
        GameObject lowerBound = GetOrCreateGameObject(lowerBoundName);

        Vector3 lowerRowCenter = GetGridWorldPosition(new Vector2Int((column / 2), lowerBoundRow));
        lowerBound.transform.position = new Vector3(GetGridWorldCenterX(), lowerRowCenter.y - blockSize / 2f, 0f);
        lowerBound.transform.localScale = Vector3.one;
        TrySetTag(lowerBound, lowerBoundTag);

        BoxCollider2D boxCollider2D = lowerBound.GetComponent<BoxCollider2D>();
        if ( boxCollider2D == null ) boxCollider2D = lowerBound.AddComponent<BoxCollider2D>();
        boxCollider2D.isTrigger = true;
        boxCollider2D.size = new Vector2(blockSize * column, Mathf.Max(blockSize * 0.1f, 0.01f));
        boxCollider2D.offset = Vector2.zero;
    }

    public void SpawnVisiblePlayGround() {
        GameObject playGround = GetOrCreateGameObject(visiblePlayGroundName);

        int startRow = Mathf.Clamp(visibleGroundStartRow, 0, row - 1);
        int endRow = Mathf.Clamp(visibleGroundEndRow, startRow, row - 1);
        float topEdge = GetGridWorldPosition(new Vector2Int(0, startRow)).y + blockSize / 2f;
        float bottomEdge = GetGridWorldPosition(new Vector2Int(0, endRow)).y - blockSize / 2f;
        Vector2 targetSize = new Vector2(blockSize * column, topEdge - bottomEdge);

        playGround.transform.position = new Vector3(GetGridWorldCenterX(), (topEdge + bottomEdge) / 2f, 0f);

        SpriteMask spriteMask = playGround.GetComponent<SpriteMask>();
        if ( spriteMask == null ) spriteMask = playGround.AddComponent<SpriteMask>();

        Sprite maskSprite = GetVisibleGroundMaskSprite();
        if ( maskSprite == null ) {
            Debug.LogWarning("SpawnManager: VisiblePlayGround needs a sprite mask sprite. Assign one or provide a SpriteRenderer on the single block prefab.");
            return;
        }

        spriteMask.sprite = maskSprite;
        spriteMask.alphaCutoff = 0f;
        playGround.transform.localScale = GetScaleForSpriteSize(maskSprite, targetSize);
    }
    #endregion

    #region Spawn Projectiles
    public Projectile SpawnPlayerProjectile( Transform spawnPoint ) {
        GameObject block = resolver.Instantiate(projectilePrefab, spawnPoint.position, Quaternion.identity);
        block.transform.SetParent(spawnPoint);
        block.transform.localPosition = Vector3.zero;
        block.transform.localRotation = Quaternion.identity;
        float size = gridManager.blockSize > 0f ? gridManager.blockSize : playScreen.blockSize.Value;
        block.transform.localScale = Vector3.one * size;
        Color shapeColor = blockFactory.GetRandomColor();
        block.GetComponent<SpriteRenderer>().color = shapeColor;

        if ( blockFactory.IsReady ) {
            TetrominoData data = blockFactory.GetRandomShapeData();
            block.name = $"Projectile_{data.shapeName}";

            foreach ( Vector2Int pos in data.blockPositions ) {
                if ( pos == Vector2Int.zero ) continue;

                CreateProjectileBlock(block.transform, pos, shapeColor);
            }
        }

        // We add the PlayerController (formerly ShapeController/ShotBlock)
        Projectile projectile = block.GetComponent<Projectile>();
        if ( projectile == null ) projectile = block.AddComponent<Projectile>();
        resolver.Inject(projectile);
        return projectile;
    }

    private void CreateProjectileBlock( Transform parent, Vector2Int offset, Color color ) {
        SpriteRenderer rootRenderer = parent.GetComponent<SpriteRenderer>();
        BoxCollider2D rootCollider = parent.GetComponent<BoxCollider2D>();

        GameObject visualObj = new GameObject($"ProjectileBlock_{offset.x}_{offset.y}");
        visualObj.transform.SetParent(parent);
        visualObj.transform.localPosition = new Vector3(offset.x, -offset.y, 0f);
        visualObj.transform.localRotation = Quaternion.identity;
        visualObj.transform.localScale = Vector3.one;

        SpriteRenderer spriteRenderer = visualObj.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = rootRenderer.sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingLayerID = rootRenderer.sortingLayerID;
        spriteRenderer.sortingOrder = rootRenderer.sortingOrder;
        spriteRenderer.sharedMaterial = rootRenderer.sharedMaterial;

        BoxCollider2D collider = visualObj.AddComponent<BoxCollider2D>();
        collider.size = rootCollider.size;
        collider.offset = rootCollider.offset;
        collider.isTrigger = rootCollider.isTrigger;
    }
    #endregion

    #region Spawn Falling Shapes
    public void SpawnFallingShape( Transform parentContainer, Vector2Int gridPos ) {
        if ( !blockFactory.IsReady ) return; // Wait until the BlockFactory has loaded assets

        BlockData[,] currentGrid = gridManager.GetGrid();
        TetrominoData data = blockFactory.GetRandomShapeData();
        Color shapeColor = blockFactory.GetRandomColor();

        // Create the empty steering wheel
        GameObject shapeContainer = new GameObject($"Shape_{data.shapeName}");
        shapeContainer.transform.SetParent(parentContainer);

        // Position it locally
        shapeContainer.transform.localPosition = Vector3.zero;

        // Build the blocks inside the shape
        foreach ( Vector2Int pos in data.blockPositions ) {
            Vector2Int gridPosWithOffset = new Vector2Int(gridPos.x + pos.x, gridPos.y + pos.y);

            // 2. Check the global coordinates against the grid bounds, NOT the local 'pos'
            if ( gridPosWithOffset.x < 0 || gridPosWithOffset.x >= currentGrid.GetLength(0) ||
                 gridPosWithOffset.y < 0 || gridPosWithOffset.y >= currentGrid.GetLength(1) ) {

                Debug.LogWarning($"SpawnManager: Skipping block at {pos} for shape {data.shapeName} because it's out of bounds.");
                continue;
            }

            if ( currentGrid[gridPosWithOffset.x, gridPosWithOffset.y].isOccupied ) continue;

            GameObject block = resolver.Instantiate(singleBlockPrefab, shapeContainer.transform);
            block.transform.localPosition = GetBrickWorldPosition(gridPosWithOffset, blockSize);
            block.transform.localScale = new Vector3(blockSize, blockSize, 1);
            block.GetComponent<SpriteRenderer>().color = shapeColor;

            RegisterBlock?.Invoke(gridPosWithOffset, block);
        }
    }
    #endregion

    public Vector3 GetBrickWorldPosition( Vector2Int pos, float blockSize ) {
        float startX = (column - 1) * blockSize / 2f;
        float startY = (row - 1) * blockSize / 2f;

        return new Vector3(
            -startX + pos.x * blockSize,
            startY - pos.y * blockSize,
            0
        );
    }

    private GameObject GetOrCreateGameObject( string objectName ) {
        GameObject obj = GameObject.Find(objectName);
        return obj != null ? obj : new GameObject(objectName);
    }

    private Vector3 GetGridWorldPosition( Vector2Int pos ) {
        Vector3 localPosition = GetBrickWorldPosition(pos, blockSize);
        return gridManager.gridContainer != null
            ? gridManager.gridContainer.TransformPoint(localPosition)
            : localPosition;
    }

    private float GetGridWorldCenterX() {
        return gridManager.gridContainer != null
            ? gridManager.gridContainer.TransformPoint(Vector3.zero).x
            : 0f;
    }

    private Sprite GetVisibleGroundMaskSprite() {
        if ( visibleGroundMaskSprite != null ) return visibleGroundMaskSprite;

        if ( singleBlockPrefab == null ) return null;

        SpriteRenderer spriteRenderer = singleBlockPrefab.GetComponent<SpriteRenderer>();
        return spriteRenderer != null ? spriteRenderer.sprite : null;
    }

    private Vector3 GetScaleForSpriteSize( Sprite sprite, Vector2 targetSize ) {
        Vector2 spriteSize = sprite.bounds.size;
        if ( spriteSize.x <= 0f || spriteSize.y <= 0f ) return Vector3.one;

        return new Vector3(targetSize.x / spriteSize.x, targetSize.y / spriteSize.y, 1f);
    }

    private void TrySetTag( GameObject target, string tagName ) {
        try {
            target.tag = tagName;
        }
        catch ( UnityException ) {
            Debug.LogWarning($"SpawnManager: Tag '{tagName}' is not defined in Project Settings.");
        }
    }
}

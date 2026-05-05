using UnityEngine;
using VContainer;
using VContainer.Unity;
using static UnityEngine.Rendering.DebugUI.Table;

public class SpawnManager : MonoBehaviour {
    [Header("Dependencies")]
    public GameObject singleBlockPrefab;

    [Header("Vcontainer")]
    private BlockFactory blockFactory;
    private GridManager gridManager;
    private IObjectResolver resolver;

    [Header("const")]
    const int column = 10;
    const int row = 23;
    //Events
    public event System.Action<Vector2Int, GameObject> RegisterBlock;

    [Inject]
    public void Construct(BlockFactory factory, GridManager grid, IObjectResolver resolver) {
        this.blockFactory = factory;
        this.gridManager = grid;
        this.resolver = resolver;
    }

    public void Start() {
        this.gridManager.OnBlockSpawnNeeded += SpawnFallingShape;
        this.RegisterBlock += gridManager.RegisterBlock;
    }


    public Projectile SpawnPlayerProjectile(Transform spawnPoint) {
        GameObject block = resolver.Instantiate(singleBlockPrefab, spawnPoint.position, Quaternion.identity);
        block.GetComponent<SpriteRenderer>().color = blockFactory.GetRandomColor();

        // We add the PlayerController (formerly ShapeController/ShotBlock)
        return block.AddComponent<Projectile>();
    }

    public void SpawnFallingShape(Transform parentContainer, float blockSize, Vector2Int gridPos) {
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

    public Vector3 GetBrickWorldPosition(Vector2Int pos, float blockSize) {
        float startX = (column - 1) * blockSize / 2f;
        float startY = (row - 1) * blockSize / 2f;

        return new Vector3(
            -startX + pos.x * blockSize,
            startY - pos.y * blockSize,
            0
        );
    }
}

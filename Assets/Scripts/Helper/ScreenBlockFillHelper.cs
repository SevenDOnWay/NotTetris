using UnityEngine;
using VContainer;

public class ScreenBlockFillHelper : MonoBehaviour {
    [System.Serializable]
    private class RowColorOverride {
        [Min(0)]
        public int row;
        public Color color = Color.white;
    }

    private enum BlockSizeSource {
        GridArguments,
        PlayScreen
    }

    private enum FitMode {
        Width,
        Height,
        Smallest
    }

    [Header("References")]
    [SerializeField] private GameObject blockPrefab;
    [SerializeField] private Transform parentContainer;
    [SerializeField] private Camera targetCamera;

    [Header("Runtime Grid Arguments")]
    [SerializeField] private BlockSizeSource blockSizeSource = BlockSizeSource.GridArguments;
    [SerializeField] private FitMode fitMode = FitMode.Width;
    [Min(1)]
    [SerializeField] private int columns = 10;
    [Min(1)]
    [SerializeField] private int rows = 27;
    [Range(0.1f, 1f)]
    [SerializeField] private float padding = 0.8f;

    [Header("Options")]
    [SerializeField] private bool fillOnStart = true;
    [SerializeField] private bool autoRefreshWhilePlaying = true;
    [SerializeField] private bool clearBeforeFill = true;
    [SerializeField] private Color blockColor = Color.white;
    [SerializeField] private RowColorOverride[] rowColorOverrides;

    private PlayScreen playScreen;
    private string lastFillSignature;

    [Inject]
    public void Construct( PlayScreen playScreen ) {
        this.playScreen = playScreen;
    }

    private void Start() {
        if ( fillOnStart ) {
            FillScreenWithBlocks();
        }
    }

    private void Update() {
        if ( !autoRefreshWhilePlaying ) return;

        string currentSignature = GetFillSignature();
        if ( currentSignature == lastFillSignature ) return;

        FillScreenWithBlocks();
    }

    [ContextMenu("Fill Grid With Blocks")]
    public void FillScreenWithBlocks() {
        if ( blockPrefab == null ) {
            Debug.LogError("ScreenBlockFillHelper: Block prefab is not assigned.");
            return;
        }

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if ( cam == null ) {
            Debug.LogError("ScreenBlockFillHelper: No camera assigned and Camera.main was not found.");
            return;
        }

        float blockSize = GetBlockSize(cam);
        if ( blockSize <= 0f ) {
            Debug.LogError("ScreenBlockFillHelper: Block size must be greater than zero.");
            return;
        }

        Transform container = parentContainer != null ? parentContainer : transform;
        if ( clearBeforeFill ) {
            ClearContainer(container);
        }

        for ( int y = 0; y < rows; y++ ) {
            for ( int x = 0; x < columns; x++ ) {
                GameObject block = Instantiate(blockPrefab, container);
                block.name = $"FitBlock_{x}_{y}";
                block.transform.localPosition = GetBrickWorldPosition(new Vector2Int(x, y), blockSize);
                block.transform.localRotation = Quaternion.identity;
                block.transform.localScale = new Vector3(blockSize, blockSize, 1f);

                SpriteRenderer spriteRenderer = block.GetComponent<SpriteRenderer>();
                if ( spriteRenderer != null ) {
                    spriteRenderer.color = GetColorForRow(y);
                }
            }
        }

        lastFillSignature = GetFillSignature();
        Debug.Log($"ScreenBlockFillHelper: Spawned {columns * rows} grid blocks at size {blockSize}.");
    }

    [ContextMenu("Clear Filled Blocks")]
    public void ClearFilledBlocks() {
        Transform container = parentContainer != null ? parentContainer : transform;
        ClearContainer(container);
    }

    private void ClearContainer( Transform container ) {
        for ( int i = container.childCount - 1; i >= 0; i-- ) {
            Transform child = container.GetChild(i);
            if ( !child.name.StartsWith("FitBlock_") ) continue;

            if ( Application.isPlaying ) {
                Destroy(child.gameObject);
            }
            else {
                DestroyImmediate(child.gameObject);
            }
        }
    }

    private float GetBlockSize( Camera cam ) {
        if ( blockSizeSource == BlockSizeSource.PlayScreen ) {
            return playScreen?.blockSize ?? PlayScreen.Current?.blockSize ?? 1f;
        }

        float screenHeight = cam.orthographicSize * 2f;
        float screenWidth = screenHeight * cam.aspect;
        float widthSize = screenWidth * padding / Mathf.Max(1, columns);
        float heightSize = screenHeight * padding / Mathf.Max(1, rows);

        switch ( fitMode ) {
            case FitMode.Height:
                return heightSize;
            case FitMode.Smallest:
                return Mathf.Min(widthSize, heightSize);
            default:
                return widthSize;
        }
    }

    private Vector3 GetBrickWorldPosition( Vector2Int pos, float blockSize ) {
        float startX = (columns - 1) * blockSize / 2f;
        float startY = (rows - 1) * blockSize / 2f;

        return new Vector3(
            -startX + pos.x * blockSize,
            startY - pos.y * blockSize,
            0f
        );
    }

    private Color GetColorForRow( int row ) {
        if ( rowColorOverrides == null ) return blockColor;

        for ( int i = 0; i < rowColorOverrides.Length; i++ ) {
            RowColorOverride rowColorOverride = rowColorOverrides[i];
            if ( rowColorOverride != null && rowColorOverride.row == row ) {
                return rowColorOverride.color;
            }
        }

        return blockColor;
    }

    private string GetFillSignature() {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        string cameraSignature = cam == null
            ? "no-camera"
            : $"{cam.orthographicSize}:{cam.aspect}:{cam.transform.position}";

        return string.Join("|",
            blockPrefab != null ? blockPrefab.GetInstanceID().ToString() : "no-prefab",
            parentContainer != null ? parentContainer.GetInstanceID().ToString() : "self",
            cameraSignature,
            blockSizeSource,
            fitMode,
            columns,
            rows,
            padding,
            blockColor,
            GetRowColorOverrideSignature());
    }

    private string GetRowColorOverrideSignature() {
        if ( rowColorOverrides == null || rowColorOverrides.Length == 0 ) {
            return "no-row-overrides";
        }

        string signature = string.Empty;
        for ( int i = 0; i < rowColorOverrides.Length; i++ ) {
            RowColorOverride rowColorOverride = rowColorOverrides[i];
            if ( rowColorOverride == null ) continue;

            signature += $"{rowColorOverride.row}:{rowColorOverride.color}|";
        }

        return signature;
    }
}

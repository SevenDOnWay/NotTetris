using System;
using DG.Tweening;
using UnityEngine;
using VContainer;
using static UnityEngine.Rendering.DebugUI.Table;

public class GridManager : MonoBehaviour {
    [Header("Dependency")]
    private BlockFactory blockFactory;
    private PlayScreen playScreen;

    [Header("Grid Settings")]
    public Transform gridContainer;
    public float fallSpeed = 0.5f;
    public readonly int width = 10;
    public readonly int height = 20;

    [Header("Line Clear Feedback")]
    [SerializeField] private float lineClearDeleteDuration = 0.12f;
    [SerializeField] private Ease lineClearDeleteEase = Ease.InBack;
    [SerializeField] private float lineClearDropDuration = 0.15f;
    [SerializeField] private Ease lineClearDropEase = Ease.OutCubic;

    private BlockData[,] grid;

    // Track how far we've fallen
    private float fallAccumulator = 0f;
    public float blockSize { get; private set; }


    //Event
    public event Action<Transform, Vector2Int> OnBlockSpawnNeeded;


    [Inject]
    public void Construct( BlockFactory blockFactory, PlayScreen playScreen ) {
        Debug.Log("GridManager Injected");
        this.blockFactory = blockFactory;
        this.playScreen = playScreen;
    }

    private void Start() {
        grid = new BlockData[width, height]; // 3 for spawn buffer above the visible grid
        if ( playScreen == null ) {
            Debug.LogError("play screen is null");
            return;
        }
        blockSize = playScreen.blockSize.Value;
        // Populate initial grid here if needed
    }

    private void Update() {
        float dropThisFrame = fallSpeed * Time.deltaTime;
        gridContainer.Translate(Vector3.down * dropThisFrame, Space.World);
        fallAccumulator += dropThisFrame;

        while ( fallAccumulator >= blockSize ) {
            PerformTreadmillShift();
            fallAccumulator -= blockSize;
        }
    }

    private void PerformTreadmillShift() {
        gridContainer.Translate(Vector3.up * blockSize, Space.World);
        ShiftAllBlocksDown();
        SpawnNewRowAtTop();
    }

    private void ShiftAllBlocksDown() {
        //Temp fix for the visual objects not being cleared when they hit the bottom row. The logical data is cleared, but the visual objects remain until the next shift, which causes a visual glitch.
        // FIX 1: Clear the bottom row's visual objects BEFORE shifting
        for ( int x = 0; x < width; x++ ) {
            if ( grid[x, height - 1].isOccupied && grid[x, height - 1].visualObj != null ) {
                Destroy(grid[x, height - 1].visualObj);
            }
        }


        // Loop from bottom to top so we don't overwrite data
        for ( int y = height - 2; y >= 0; y-- ) {
            for ( int x = 0; x < width; x++ ) {

                if ( grid[x, y].isOccupied ) {

                    // Get a copy of the struct
                    BlockData blockData = grid[x, y];

                    // FIX 3: Update the position on the local copy FIRST
                    blockData.gridPos.y += 1;

                    // Then assign it to the new array index
                    grid[x, y + 1] = blockData;

                    // Clear the old position
                    grid[x, y] = new BlockData();

                    // Update the visual object's transform
                    if ( blockData.visualObj != null ) {
                        blockData.visualObj.transform.localPosition = GetBrickWorldPosition(blockData.gridPos, blockSize);
                    }

                    // Check Game Over condition (if needed based on your game rules)
                    // if (blockData.gridPos.y >= gridHeight - 1) { ... }
                }
            }
        }

    }

    public Vector3 GetBrickWorldPosition( Vector2Int pos, float blocksSize ) {
        float startX = (width - 1) * blocksSize / 2f;
        float startY = (height - 1) * blocksSize / 2f;

        return new Vector3(
            -startX + pos.x * blocksSize,
            startY - pos.y * blocksSize,
            0
        );
    }


    private void SpawnNewRowAtTop() {
        if ( blockFactory == null ) {
            Debug.LogError("block factory this is null");
            return; // Safety check, should be injected properly
        }
        if ( !blockFactory.IsReady ) return;

        //Optional: We can randomize the spawn X position for more variety, but for now we'll just spawn in the middle top of the grid
        for ( int x = 0; x < width; x++ ) {
            //optional: Add difficulty curve logic here to increase spawn chance of blocks as time goes on, or to spawn different shapes based on score/time, etc
            if ( UnityEngine.Random.Range(0f, 1f) < 0.5f ) { // 30% chance to spawn a block in this column (tune as needed)
                OnBlockSpawnNeeded?.Invoke(gridContainer, new Vector2Int(x, 0));
            }
        }

        //OnBlockSpawnNeeded?.Invoke(gridContainer, blockSize, new Vector2Int(0, 0));

    }




    public void RegisterBlock( Vector2Int pos, GameObject visual ) {
        if ( IsOutOfBounds(pos) ) return;

        // Create the struct and save it in the array
        grid[pos.x, pos.y] = new BlockData {
            gridPos = pos,
            visualObj = visual,
            isOccupied = true
        };

        // Run line check here!
        CheckForLine(pos.y);
    }

    private bool IsOutOfBounds( Vector2Int pos ) {
        return pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= grid.GetLength(1);
    }

    public void ProcessLines( int startRow, int endRow ) {

        // We MUST check from Top to Bottom (y--).
        // If we checked from Bottom to Top, clearing the bottom row would shift 
        // the top row down, messing up our loop index!
        for ( int y = endRow; y >= startRow; y-- ) {
            CheckForLine(y);
        }
    }

    private void CheckForLine( int rowToCheck ) {
        bool isLineFull = true;

        for ( int x = 0; x < width; x++ ) {
            // Check the struct boolean!
            if ( !grid[x, rowToCheck].isOccupied ) {
                isLineFull = false;
                break;
            }
        }

        if ( isLineFull ) {
            ClearLine(rowToCheck);
        }
    }

    private void ClearLine( int row ) {
        // 1. Destroy the visual blocks
        for ( int x = 0; x < width; x++ ) {
            if ( grid[x, row].isOccupied ) {
                if ( grid[x, row].visualObj != null ) {
                    PlayLineClearDeleteVisual(grid[x, row].visualObj);
                }

                grid[x, row] = new BlockData(); // Reset the struct
            }
        }

        // 2. Shift all blocks ABOVE this row down by 1 logically and visually
        for ( int y = row + 1; y < grid.GetLength(1); y++ ) {
            for ( int x = 0; x < width; x++ ) {
                if ( grid[x, y].isOccupied ) {
                    BlockData blockData = grid[x, y];

                    grid[x, y] = new BlockData(); // clear old

                    blockData.gridPos.y -= 1;
                    grid[x, y - 1] = blockData; // assign new

                    if ( blockData.visualObj != null ) {
                        blockData.visualObj.transform.DOKill();
                        blockData.visualObj.transform
                            .DOLocalMove(GetBrickWorldPosition(blockData.gridPos, blockSize), lineClearDropDuration)
                            .SetDelay(lineClearDeleteDuration)
                            .SetEase(lineClearDropEase);
                    }
                }
            }
        }
    }

    private void PlayLineClearDeleteVisual( GameObject visualObj ) {
        Transform visualTransform = visualObj.transform;
        visualTransform.DOKill();

        Sequence sequence = DOTween.Sequence();
        sequence.Join(visualTransform.DOScale(Vector3.zero, lineClearDeleteDuration).SetEase(lineClearDeleteEase));

        SpriteRenderer[] renderers = visualObj.GetComponentsInChildren<SpriteRenderer>();
        foreach ( SpriteRenderer spriteRenderer in renderers ) {
            sequence.Join(spriteRenderer.DOFade(0f, lineClearDeleteDuration));
        }

        sequence.OnComplete(() => {
            if ( visualObj != null ) Destroy(visualObj);
        });
    }

    private void TriggerGameOver() {
        Debug.Log("A block hit the bottom! GAME OVER.");
        fallSpeed = 0; // Stop the game
    }

    public BlockData[,] GetGrid() => grid;


    public void HelperSpawnBlock( Vector2Int spawnPosition ) {
        OnBlockSpawnNeeded?.Invoke(gridContainer, spawnPosition);
    }

    public bool IsPositionOccupied( Vector2Int pos ) {
        if ( IsOutOfBounds(pos) ) return true; // Treat out-of-bounds as occupied to prevent spawning there
        return grid[pos.x, pos.y].isOccupied;
    }
}

using UnityEngine;

// 1. Purely Geometry
[CreateAssetMenu(fileName = "NewTetromino", menuName = "Game/Tetromino Data")]
public class TetrominoData : ScriptableObject {
    public string shapeName;
    public Vector2Int[] blockPositions;
}
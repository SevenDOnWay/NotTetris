using UnityEngine;

public class BlockView : MonoBehaviour {
    // The logical coordinates of this block in the grid
    public Vector2Int gridPos;

    // Optional: Add methods for animations, particle effects on destroy, etc.
    public void DestroyBlock() {
        // Play particle effect here, then destroy or return to object pool
        Destroy(gameObject);
    }
}

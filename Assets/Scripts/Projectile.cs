using UnityEngine;
using VContainer;
using DG.Tweening;

public class Projectile : MonoBehaviour {
    [Header("Settings")]
    public float shootSpeed = 15f;
    public float offScreenY = 15f;

    private bool isFired = false;
    private Tween flightTween;
    private GridManager gridManager;

    [Inject]
    public void Construct(GridManager gridManager) {
        this.gridManager = gridManager;
    }

    public void Launch() {
        transform.SetParent(null);
        isFired = true;

        flightTween = transform.DOMoveY(offScreenY, shootSpeed)
            .SetSpeedBased(true)
            .SetEase(Ease.Linear)
            .OnComplete(OnMissedGrid);
    }

    private void OnTriggerEnter2D(Collider2D collision) {
        if ( !isFired ) return;

        // We hit the bottom of the grid mass!
        LockShapeIntoGrid(hitTop: false);
    }

    private void OnMissedGrid() {
        // Reached the top without hitting anything
        LockShapeIntoGrid(hitTop: true);
    }

    private void LockShapeIntoGrid(bool hitTop) {
        // 1. Stop movement instantly
        flightTween?.Kill();
        this.enabled = false;

        float bSize = gridManager.blockSize;

        // 2. Find exactly where the Shape's pivot is in the Grid's local space
        Vector3 localPos = gridManager.gridContainer.InverseTransformPoint(transform.position);

        int originX = Mathf.RoundToInt(localPos.x / bSize);
        int originY;

        if ( hitTop ) {
            // Snap to the very highest visible row
            originY = gridManager.height - 1;
        }
        else {
            // We subtract 0.4f before rounding. This is a safety measure! 
            // If the block is moving super fast and overlaps the target slightly 
            // (e.g., Y is 4.6), subtracting 0.4 ensures it rounds DOWN to 4, 
            // staying safely underneath the block it hit.
            originY = Mathf.RoundToInt((localPos.y / bSize) - 0.4f);
        }

        // Track which rows we touched so we only check those for completed lines
        int highestRowModified = -1;
        int lowestRowModified = 999;

        // 3. Loop through all 1x1 child blocks (Iterating BACKWARDS because we are unparenting!)
        for ( int i = transform.childCount - 1 ; i >= 0 ; i-- ) {
            Transform child = transform.GetChild(i);

            // Find this specific child's offset from the parent pivot
            int childOffsetX = Mathf.RoundToInt(child.localPosition.x / bSize);
            int childOffsetY = Mathf.RoundToInt(child.localPosition.y / bSize);

            Vector2Int finalPos = new Vector2Int(originX + childOffsetX, originY + childOffsetY);

            // Move the child into the grid container and snap its visual position
            child.SetParent(gridManager.gridContainer);
            child.localPosition = new Vector3(finalPos.x * bSize, finalPos.y * bSize, 0);

            // Log it in the data array
            gridManager.RegisterBlock(finalPos, child.gameObject);

            // Update our row tracking
            if ( finalPos.y > highestRowModified ) highestRowModified = finalPos.y;
            if ( finalPos.y < lowestRowModified ) lowestRowModified = finalPos.y;
        }

        // 4. All blocks are safely registered. NOW tell the grid to check for lines!
        gridManager.ProcessLines(lowestRowModified, highestRowModified);

        // 5. Destroy the empty shape container
        Destroy(gameObject);
    }
}
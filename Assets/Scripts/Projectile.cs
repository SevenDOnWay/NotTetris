using UnityEngine;
using VContainer;
using DG.Tweening;

public class Projectile : MonoBehaviour
{
    private const string BlockTag = "Block";
    private const string UpperBoundTag = "UpperBound";

    [Header("Settings")]
    public float shootSpeed = 15f;
    public float offScreenY = 15f;

    private bool isFired = false;
    private bool isLocked = false;
    private Tween flightTween;
    private GridManager gridManager;

    [Inject]
    public void Construct(GridManager gridManager)
    {
        this.gridManager = gridManager;
    }

    public void Launch()
    {
        transform.SetParent(null);
        isFired = true;

        flightTween = transform.DOMoveY(offScreenY, shootSpeed)
            .SetSpeedBased(true)
            .SetEase(Ease.Linear)
            .OnComplete(OnMissedGrid);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isFired || isLocked) return;

        if (collision.CompareTag(BlockTag))
        {
            LockShapeIntoGrid(hitTop: false);
            return;
        }

        if (collision.CompareTag(UpperBoundTag))
        {
            LockShapeIntoGrid(hitTop: false);
        }
    }

    private void OnMissedGrid()
    {
        if (isLocked) return;
        LockShapeIntoGrid(hitTop: true);
    }

    private void LockShapeIntoGrid(bool hitTop)
    {
        isLocked = true;
        flightTween?.Kill();
        this.enabled = false;

        float bSize = gridManager.blockSize;

        // 2. Find exactly where the Shape's pivot is in the Grid's local space
        Vector3 localPos = gridManager.gridContainer.InverseTransformPoint(transform.position);

        float startX = (gridManager.width - 1) * bSize / 2f;
        float startY = (gridManager.height - 1) * bSize / 2f;

        int originX = Mathf.RoundToInt((localPos.x + startX) / bSize);
        int originY;

        if (hitTop)
        {
            // Snap to the very highest visible row
            originY = 0;
        }
        else
        {
            // We subtract 0.4f before rounding. This is a safety measure! 
            // If the block is moving super fast and overlaps the target slightly 
            // (e.g., Y is 4.6), subtracting 0.4 ensures it rounds DOWN to 4, 
            // staying safely underneath the block it hit.
            originY = Mathf.RoundToInt(((startY - localPos.y) / bSize) + 0.4f);
        }

        // Track which rows we touched so we only check those for completed lines
        int highestRowModified = -1;
        int lowestRowModified = 999;

        if (transform.childCount == 0)
        {
            Vector2Int finalPos = new Vector2Int(originX, originY);
            transform.SetParent(gridManager.gridContainer);
            transform.localPosition = gridManager.GetBrickWorldPosition(finalPos, bSize);
            BecomeLockedBlock();
            gridManager.RegisterBlock(finalPos, gameObject);
            highestRowModified = finalPos.y;
            lowestRowModified = finalPos.y;
            gridManager.ProcessLines(lowestRowModified, highestRowModified);
            return;
        }

        Vector2Int rootFinalPos = new Vector2Int(originX, originY);
        transform.SetParent(gridManager.gridContainer);
        transform.localPosition = gridManager.GetBrickWorldPosition(rootFinalPos, bSize);
        BecomeLockedBlock();
        gridManager.RegisterBlock(rootFinalPos, gameObject);
        highestRowModified = rootFinalPos.y;
        lowestRowModified = rootFinalPos.y;

        // 3. Loop through all 1x1 child blocks (Iterating BACKWARDS because we are unparenting!)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            // Find this specific child's offset from the parent pivot
            int childOffsetX = Mathf.RoundToInt(child.localPosition.x * transform.localScale.x / bSize);
            int childOffsetY = Mathf.RoundToInt(-child.localPosition.y * transform.localScale.y / bSize);

            Vector2Int finalPos = new Vector2Int(originX + childOffsetX, originY + childOffsetY);

            // Move the child into the grid container and snap its visual position
            child.SetParent(gridManager.gridContainer);
            child.localPosition = gridManager.GetBrickWorldPosition(finalPos, bSize);
            child.gameObject.tag = BlockTag;
            SetCollidersTrigger(child.gameObject, true);

            // Log it in the data array
            gridManager.RegisterBlock(finalPos, child.gameObject);

            // Update our row tracking
            if (finalPos.y > highestRowModified) highestRowModified = finalPos.y;
            if (finalPos.y < lowestRowModified) lowestRowModified = finalPos.y;
        }

        // 4. All blocks are safely registered. NOW tell the grid to check for lines!
        gridManager.ProcessLines(lowestRowModified, highestRowModified);
    }

    private void BecomeLockedBlock()
    {
        gameObject.tag = BlockTag;
        SetCollidersTrigger(gameObject, true);
    }

    private void SetCollidersTrigger(GameObject target, bool isTrigger)
    {
        Collider2D[] colliders = target.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D blockCollider in colliders)
        {
            blockCollider.isTrigger = isTrigger;
        }
    }
}

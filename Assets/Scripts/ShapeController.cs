using UnityEngine;
using VContainer;

public class ShapeController : MonoBehaviour {
    private GridManager gridManager;
    


    [Inject]
    public void Construct(GridManager gridManager) {
        this.gridManager = gridManager;
    }

    //private void Update() {
    //    // 1. Handle Player Input
    //    if ( Input.GetKeyDown(KeyCode.LeftArrow) ) {
    //        MoveHorizontal(-1);
    //    }
    //    else if ( Input.GetKeyDown(KeyCode.RightArrow) ) {
    //        MoveHorizontal(1);
    //    }
    //    else if ( Input.GetKeyDown(KeyCode.UpArrow) ) {
    //        RotateShape();
    //    }

    //    // Note: NO FALLING LOGIC HERE! 
    //    // The GridManager's Treadmill moves our parent container, dragging us with it.
    //}

    //private void MoveHorizontal(int direction) {
    //    // Calculate where we WANT to move
    //    //Vector3 potentialPosition = transform.localPosition + new Vector3(direction, 0, 0);

    //    //// Check with the GridManager if that spot is legally open
    //    //if ( gridManager.IsValidPosition(this, potentialPosition) ) {
    //    //    transform.localPosition = potentialPosition;
    //    //}
    //}

    //private void RotateShape() {
    //    // Rotate the parent steering wheel 90 degrees.
    //    // Because the 1x1 blocks are children, they naturally orbit the pivot point!
    //    transform.Rotate(0, 0, -90);

    //    // If the rotation pushed us into a wall or another block, undo it immediately.
    //    if ( !gridManager.IsValidPosition(this, transform.localPosition) ) {
    //        transform.Rotate(0, 0, 90);
    //    }
    //}
}

using UnityEngine;

public class PlayScreen {
    public static PlayScreen Current { get; private set; }
    public float? blockSize { get; private set; }

    public PlayScreen(Camera cam, int cols, int rows, float padding = 0.9f) {
        Current = this;
        blockSize = CalculateBlockSize(cam, cols, rows, padding);
    }

    public float CalculateBlockSize(Camera cam, int cols, int rows, float padding = 0.9f) {
        // Return cached value if already calculated
        if ( blockSize.HasValue ) return blockSize.Value;

        // Get camera dimensions in world units
        float screenHeight = cam.orthographicSize * 2.0f;
        float screenWidth = screenHeight * cam.aspect;

        // Calculate size based on width and height constraints
        //float sizeX = (screenWidth - (padding * (cols + 1))) / cols;
        //float sizeY = (screenHeight - (padding * (rows + 1))) / rows;
            
        float sizeX = (screenWidth * padding) / cols;
        float sizeY = (screenHeight * padding) / rows;
        blockSize = Mathf.Min(sizeX, sizeY);

        Debug.Log("blocksize: " + blockSize.Value);
        return blockSize.Value;
    }
}

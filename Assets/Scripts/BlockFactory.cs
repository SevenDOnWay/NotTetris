using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class BlockFactory : MonoBehaviour {
    public TetrominoData[] availableShapes;
    public AssetReferenceT<ColorPalette> colorPaletteRef;
    private ColorPalette activePalette;
    public bool IsReady { get; private set; } = false;



    private void Start() {
        LoadVisualAssets();
    }

    private void LoadVisualAssets() {
        // Load the color palette asynchronously from Addressables
        colorPaletteRef.LoadAssetAsync<ColorPalette>().Completed += handle => {
            if ( handle.Status == AsyncOperationStatus.Succeeded ) {
                activePalette = handle.Result;
                IsReady = true;
                Debug.Log("BlockFactory: Visual assets loaded via Addressables.");
            }
            else {
                Debug.LogError("BlockFactory: Failed to load Color Palette!");
            }
        };
    }

    public Color GetRandomColor() {
        if ( !IsReady || activePalette == null || activePalette.colors.Length == 0 )
            return Color.white; // Fallback

        return activePalette.colors[Random.Range(0, activePalette.colors.Length)];
    }

    public TetrominoData GetRandomShapeData() {
        return availableShapes[Random.Range(0, availableShapes.Length)];
    }


}
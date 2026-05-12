using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class BlockFactory : MonoBehaviour {
    public TetrominoData[] availableShapes;
    public AssetReferenceT<ColorPalette> colorPaletteRef;
    private ColorPalette activePalette;
    public bool IsReady { get; private set; } = false;



    private async void Start() {
        await LoadVisualAssets();
    }

    private async Task LoadVisualAssets() {
        var handle = colorPaletteRef.LoadAssetAsync<ColorPalette>();
        await handle.Task;

        if ( handle.Status == AsyncOperationStatus.Succeeded ) {
            activePalette = handle.Result;
            IsReady = true;
            Debug.Log("BlockFactory: Visual assets loaded via Addressables.");
        }
        else {
            Debug.LogError("BlockFactory: Failed to load Color Palette!");
        }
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

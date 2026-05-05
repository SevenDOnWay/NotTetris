using UnityEngine;

[CreateAssetMenu(fileName = "NewPalette", menuName = "Game/Color Palette")]
public class ColorPalette : ScriptableObject {
    public Color[] colors;
}

using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Every colour of the board in one place. Provisional until the visual identity work.</summary>
    [CreateAssetMenu(menuName = "Game/Palette")]
    public sealed class Palette : ScriptableObject
    {
        public Color Background = new Color32(0x12, 0x67, 0x6b, 0xff);
        public Color Tile = new Color32(0x2a, 0x93, 0x91, 0xff);
        public Color PoweredTile = new Color32(0x37, 0xa6, 0x9c, 0xff);
        public Color Rim = new Color32(0xcf, 0xe3, 0xda, 0xff);
        public Color DimLine = new Color32(0x0c, 0x47, 0x4e, 0xff);
        public Color PoweredLine = new Color32(0xff, 0xe6, 0xa0, 0xff);
        public Color DimMark = new Color32(0x2a, 0x93, 0x91, 0xff);
        public Color PoweredMark = new Color32(0xa0, 0x6a, 0x00, 0xff);
    }
}

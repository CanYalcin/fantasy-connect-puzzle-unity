using Game.Core;
using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>The colours of one kind of stone and of the energy in it.</summary>
    [CreateAssetMenu(menuName = "Game/Palette")]
    public sealed class Palette : ScriptableObject
    {
        public Color Wall = new Color32(0x3a, 0x32, 0x2b, 0xff);
        public Color Background = new Color32(0x12, 0x67, 0x6b, 0xff);
        public Color Tile = new Color32(0x2a, 0x93, 0x91, 0xff);
        public Color Rim = new Color32(0xcf, 0xe3, 0xda, 0xff);
        public Color Deck = new Color32(0x74, 0xc4, 0xb8, 0xff);
        public Color DimLine = new Color32(0x0c, 0x47, 0x4e, 0xff);
        public Color DimMark = new Color32(0x2a, 0x93, 0x91, 0xff);

        [Header("Sun")]
        public Color PoweredLine = new Color32(0xff, 0xe6, 0xa0, 0xff);
        public Color PoweredTile = new Color32(0x37, 0xa6, 0x9c, 0xff);
        public Color PoweredMark = new Color32(0xa0, 0x6a, 0x00, 0xff);
        public Color SunGlow = new Color32(0xff, 0x9d, 0x1f, 0xff);

        [Header("Moon")]
        public Color MoonLine = new Color32(0xc4, 0xdc, 0xff, 0xff);
        public Color MoonTile = new Color32(0x3a, 0x86, 0xb4, 0xff);
        public Color MoonMark = new Color32(0x24, 0x55, 0x9c, 0xff);
        public Color MoonGlow = new Color32(0x3d, 0x6b, 0xff, 0xff);

        public Color LineOf(EnergyType type) => type == EnergyType.None ? DimLine : type == EnergyType.Moon ? MoonLine : PoweredLine;

        public Color GlowOf(EnergyType type) => type == EnergyType.Moon ? MoonGlow : SunGlow;

        public Color TileOf(EnergyType type) => type == EnergyType.None ? Tile : type == EnergyType.Moon ? MoonTile : PoweredTile;

        public Color MarkOf(EnergyType type) => type == EnergyType.None ? DimMark : type == EnergyType.Moon ? MoonMark : PoweredMark;
    }
}

using System;
using System.IO;
using Game.Core;
using Game.Runtime.View;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Draws the board's sprites from distance functions, white so that the palette can tint them.</summary>
    public static class LineArtBaker
    {
        private const string k_Folder = "Assets/_Project/Art/Lines";
        private const string k_Asset = "Assets/_Project/Art/LineArt.asset";
        private const int k_Size = 432;

        // In hex sides. The sprite reaches past the hex so that glow and line ends are not cut off.
        private const float k_Reach = 1.3f;
        private const float k_LineWidth = 0.09f;
        private const float k_GlowWidth = 0.19f;
        private const float k_GlowStrength = 0.55f;
        private const float k_TileGap = 0.03f;
        private const float k_RimInset = 0.09f;
        private const float k_RimWidth = 0.035f;

        private const float k_DeckWidth = 0.21f;
        private const float k_DeckLength = 0.5f;
        private const float k_DeckShadow = 0.16f;
        private const float k_MoonRadius = 0.52f;

        // Lengths of the spikes, from one end of the fan to the other; uneven, so that it looks wild
        private static readonly float[] s_BurstTips = { 0.5f, 0.85f, 0.6f, 1.05f, 0.75f, 1.2f, 0.7f, 0.95f, 0.55f, 0.8f, 0.45f };
        private static readonly float[] s_CoreTips = { 0.55f, 0.4f, 0.62f, 0.36f, 0.5f, 0.42f, 0.6f, 0.38f, 0.52f };
        private static readonly Vector2[] s_BridgeUnder = { SideMiddle(1), SideMiddle(4) };

        // Pixels added around the outline Unity cuts from the alpha; without them it trims tips and glow.
        private const uint k_OutlineMargin = 32;

        [MenuItem("Tools/Bake Line Art")]
        public static void Bake()
        {
            Directory.CreateDirectory(k_Folder);
            var art = AssetDatabase.LoadAssetAtPath<LineArt>(k_Asset);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<LineArt>();
                AssetDatabase.CreateAsset(art, k_Asset);
            }
            art.Tile = Draw("Tile", p => Fill(HexDistance(p) + k_TileGap));
            art.Rim = Draw("Rim", p => Fill(Mathf.Abs(HexDistance(p) + k_RimInset) - k_RimWidth));
            art.HintRing = Draw("HintRing", p => Fill(Mathf.Abs(p.magnitude - 0.6f) - k_RimWidth));
            art.Rune = Draw("Rune", p => Fill(p.magnitude - 0.38f));
            art.SunMark = Draw("SunMark", p => Fill(SunDistance(p)));
            art.MoonMark = Draw("MoonMark", p => Fill(CrescentDistance(p, 0.25f)));
            art.SunSource = Draw("SunSource", p => Fill(StarDistance(p, 8, 0.56f, 0.32f)));
            art.MoonSource = Draw("MoonSource", p => Fill(p.magnitude - k_MoonRadius));
            art.MoonShade = Draw("MoonShade", p => Fill(Mathf.Max(p.magnitude - k_MoonRadius + 0.05f, (p - new Vector2(0.22f, 0.1f)).magnitude - 0.42f)));
            art.SparkBurst = Draw("SparkBurst", p => Fill(Mathf.Max(BurstDistance(p, s_BurstTips, Mathf.PI, 0.36f), -p.x - 0.05f)));
            art.SparkCore = Draw("SparkCore", p => Mathf.Max(Fill(BurstDistance(p, s_CoreTips, 2 * Mathf.PI, 0.26f)), Mathf.Exp(-p.sqrMagnitude / 0.09f)));
            art.BridgeDeck = Draw("BridgeDeck", p => Fill(Mathf.Max(Mathf.Abs(p.x) - k_DeckWidth, Mathf.Abs(p.y) - k_DeckLength)));
            art.BridgeUnder = Draw("BridgeUnder", p => Fill(Mathf.Max(PathDistance(p, s_BridgeUnder) - k_LineWidth, k_DeckWidth - Mathf.Abs(p.x))) * Mathf.Lerp(0.35f, 1, OutOfShadow(p)));
            art.BridgeUnderGlow = Draw("BridgeUnderGlow", p => Glow(PathDistance(p, s_BridgeUnder)) * OutOfShadow(p));
            art.Shapes = new LineArt.Shape[PieceShapes.All.Length];
            for (int i = 0; i < art.Shapes.Length; i++)
            {
                byte sides = PieceShapes.All[i];
                Vector2[] path = Path(sides);
                art.Shapes[i] = new LineArt.Shape
                {
                    Sides = sides,
                    Line = Draw($"Line{sides:00}", p => Fill(PathDistance(p, path) - k_LineWidth)),
                    Glow = Draw($"Glow{sides:00}", p => Glow(PathDistance(p, path)))
                };
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
        }

        private static float Fill(float distance) => Mathf.Clamp01(0.5f - distance * k_Size / (2 * k_Reach));

        private static float Glow(float distance) => k_GlowStrength * Mathf.Exp(-distance * distance / (k_GlowWidth * k_GlowWidth));

        private static float HexDistance(Vector2 p)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            return Mathf.Max(p.y, p.x * 0.8660254f + p.y * 0.5f) - 0.8660254f;
        }

        // A small disc with eight rays
        private static float SunDistance(Vector2 p)
        {
            float ray = Mathf.Repeat(Mathf.Atan2(p.y, p.x), Mathf.PI / 4) - Mathf.PI / 8;
            var folded = new Vector2(Mathf.Cos(ray), Mathf.Sin(ray)) * p.magnitude;
            return Mathf.Min(p.magnitude - 0.12f, SegmentDistance(folded, new Vector2(0.19f, 0), new Vector2(0.26f, 0)) - 0.025f);
        }

        // A disc with a second one cut out of it
        private static float CrescentDistance(Vector2 p, float radius)
        {
            p.x -= radius * 0.15f; // looks centred
            return Mathf.Max(p.magnitude - radius, radius * 0.8f - (p - new Vector2(0.45f, 0.2f) * radius).magnitude);
        }

        private static float StarDistance(Vector2 p, int points, float outer, float inner)
        {
            float half = Mathf.PI / points;
            float turn = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.y, p.x), half * 2) - half);
            var folded = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * p.magnitude;
            var tip = new Vector2(Mathf.Cos(half), Mathf.Sin(half)) * outer;
            var notch = new Vector2(inner, 0);
            Vector2 edge = (tip - notch).normalized;
            return Vector2.Dot(folded - notch, new Vector2(edge.y, -edge.x));
        }

        // 0 at the edge of the deck, 1 where its shadow ends
        private static float OutOfShadow(Vector2 p) => Mathf.Clamp01((Mathf.Abs(p.x) - k_DeckWidth) / k_DeckShadow);

        // Spikes in a fan around +x. Straight edges between tips and notches, measured along the ray.
        private static float BurstDistance(Vector2 p, float[] tips, float fan, float notch)
        {
            float place = Mathf.Clamp01(Mathf.Atan2(p.y, p.x) / fan + 0.5f) * tips.Length;
            int spike = Mathf.Min((int)place, tips.Length - 1);
            float fromTip = Mathf.Abs(place - spike - 0.5f) * 2;
            float edge = 1 / Mathf.Lerp(1 / tips[spike], 1 / notch, fromTip);
            return (p.magnitude - edge) * 0.5f;
        }

        private static float PathDistance(Vector2 p, Vector2[] path)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < path.Length; i += 2)
                nearest = Mathf.Min(nearest, SegmentDistance(p, path[i], path[i + 1]));
            return nearest;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return (p - a - (b - a) * t).magnitude;
        }

        /// <summary>Line segments in pairs: a curve through the middle for two sides, spokes for any other number.</summary>
        private static Vector2[] Path(byte sides)
        {
            int[] open = Array.FindAll(new[] { 0, 1, 2, 3, 4, 5 }, side => (sides >> side & 1) != 0);
            Vector2[] ends = Array.ConvertAll(open, SideMiddle);
            if (ends.Length != 2)
            {
                var spokes = new Vector2[ends.Length * 2];
                for (int i = 0; i < ends.Length; i++)
                    spokes[i * 2] = ends[i];
                return spokes;
            }
            const int pieces = 32;
            var curve = new Vector2[pieces * 2];
            for (int i = 0; i < pieces; i++)
            {
                curve[i * 2] = Bend(ends[0], ends[1], (float)i / pieces);
                curve[i * 2 + 1] = Bend(ends[0], ends[1], (i + 1f) / pieces);
            }
            return curve;
        }

        private static Vector2 Bend(Vector2 a, Vector2 b, float t) => a * ((1 - t) * (1 - t)) + b * (t * t);

        private static Vector2 SideMiddle(int side)
        {
            float angle = Mathf.PI / 2 - side * Mathf.PI / 3;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.8660254f;
        }

        private static Sprite Draw(string name, Func<Vector2, float> alpha)
        {
            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[k_Size * k_Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = new Vector2(i % k_Size + 0.5f, i / k_Size + 0.5f) * (2 * k_Reach / k_Size) - Vector2.one * k_Reach;
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha(p) * 255));
            }
            texture.SetPixels32(pixels);
            string path = $"{k_Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = k_Size / (2 * k_Reach);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // the atlas compresses
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteExtrude = k_OutlineMargin;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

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
        private const float k_Bevel = 0.07f;
        private const int k_IconSize = 144;
        private const float k_IconLine = 0.055f;
        private const float k_BevelLight = 0.15f;

        // Its own texture, outside the atlas
        private const string k_Wall = "Assets/_Project/Art/Wall.png";
        private const int k_WallWidth = 512;
        private const int k_WallHeight = 1120;
        private const float k_WallSide = 8; // half its height

        private static readonly Vector2 s_Light = new Vector2(-0.45f, 0.89f);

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
            art.Tile = Draw("Tile", p => Grey(Relief(p)) + new Color(0, 0, 0, Fill(HexDistance(p) + k_TileGap)));
            art.Wall = Draw(k_Wall, k_WallWidth, k_WallHeight, k_WallSide, p => Grey(WallLight(p)) + new Color(0, 0, 0, 1));
            art.Rim = Draw("Rim", p => Fill(Mathf.Abs(HexDistance(p) + k_RimInset) - k_RimWidth));
            art.HintRing = Draw("HintRing", p => Fill(Mathf.Abs(p.magnitude - 0.6f) - k_RimWidth));
            art.Rune = Draw("Rune", p => Fill(p.magnitude - 0.38f));
            art.SunMark = Draw("SunMark", p => Fill(SunDistance(p)));
            art.MoonMark = Draw("MoonMark", p => Fill(CrescentDistance(p, 0.25f)));
            art.SunSource = Draw("SunSource", p => Fill(StarDistance(p, 8, 0.56f, 0.32f)));
            art.MoonSource = Draw("MoonSource", p => Fill(p.magnitude - k_MoonRadius));
            art.MoonShade = Draw("MoonShade", p => Fill(Mathf.Max(p.magnitude - k_MoonRadius + 0.05f, (p - new Vector2(0.22f, 0.1f)).magnitude - 0.42f)));
            art.SparkBeam = Draw("SparkBeam", p => 0.9f * Mathf.Exp(-(p.x - 0.2f) * (p.x - 0.2f) / 0.13f - p.y * p.y / 0.06f));
            art.SparkCore = Draw("SparkCore", p => Mathf.Clamp01(1.3f * Mathf.Exp(-p.sqrMagnitude / 0.025f) + 0.5f * Mathf.Exp(-p.sqrMagnitude / 0.1f)));
            art.SparkRing = Draw("SparkRing", p => Mathf.Exp(-(p.magnitude - 0.9f) * (p.magnitude - 0.9f) / 0.003f));
            art.BridgeDeck = Draw("BridgeDeck", p => Fill(Mathf.Max(Mathf.Abs(p.x) - k_DeckWidth, Mathf.Abs(p.y) - k_DeckLength)));
            art.BridgeUnder = Draw("BridgeUnder", p => Fill(Mathf.Max(PathDistance(p, s_BridgeUnder) - k_LineWidth, k_DeckWidth - Mathf.Abs(p.x))) * Mathf.Lerp(0.35f, 1, OutOfShadow(p)));
            art.BridgeUnderGlow = Draw("BridgeUnderGlow", p => Glow(PathDistance(p, s_BridgeUnder)) * OutOfShadow(p));
            BakeIcons();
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

        /// <summary>Buttons, drawn with one thin line each, and the plate behind the settings.</summary>
        private static void BakeIcons()
        {
            Icon("Settings", p => Mathf.Min(Slider(p - new Vector2(0, 0.3f), 0.25f), Slider(p + new Vector2(0, 0.3f), -0.25f)));
            Icon("Close", p => Mathf.Min(Stroke(p, -0.45f, -0.45f, 0.45f, 0.45f), Stroke(p, -0.45f, 0.45f, 0.45f, -0.45f)));
            Icon("Restart", p => Mathf.Min(Arc(p, 0.58f, 100, 395), Mathf.Min(Stroke(p, -0.1f, 0.571f, 0.16f, 0.8f), Stroke(p, -0.1f, 0.571f, 0.16f, 0.34f))));
            Icon("Home", p => Mathf.Min(
                Mathf.Min(Stroke(p, -0.66f, 0.02f, 0, 0.62f), Stroke(p, 0.66f, 0.02f, 0, 0.62f)),
                Mathf.Min(Mathf.Min(Stroke(p, -0.44f, 0.2f, -0.44f, -0.56f), Stroke(p, 0.44f, 0.2f, 0.44f, -0.56f)), Stroke(p, -0.44f, -0.56f, 0.44f, -0.56f))));
            Icon("Sound", p => Mathf.Min(Speaker(p), Mathf.Min(Arc(p - new Vector2(0.05f, 0), 0.36f, -45, 45), Arc(p - new Vector2(0.05f, 0), 0.64f, -45, 45))));
            Icon("Music", p => Mathf.Min(
                Mathf.Min(Mathf.Abs((p - new Vector2(-0.4f, -0.48f)).magnitude - 0.18f), Mathf.Abs((p - new Vector2(0.36f, -0.34f)).magnitude - 0.18f)),
                Mathf.Min(Stroke(p, -0.22f, -0.48f, -0.22f, 0.46f), Mathf.Min(Stroke(p, -0.22f, 0.46f, 0.54f, 0.62f), Stroke(p, 0.54f, 0.62f, 0.54f, -0.34f)))));
            Icon("Vibration", p => Mathf.Min(Mathf.Abs(Box(p, 0.28f, 0.56f, 0.1f)), Mathf.Min(Stroke(p, -0.58f, -0.26f, -0.58f, 0.26f), Stroke(p, 0.58f, -0.26f, 0.58f, 0.26f))));
            Icon("Strike", p => Stroke(p, -0.62f, -0.62f, 0.62f, 0.62f));
            Icon("Circle", p => Mathf.Abs(p.magnitude - 0.9f));
            Draw($"{k_Folder}/Plate.png", 96, 96, 1, p => Grey(Box(p, 0.9f, 0.9f, 0.4f) > -0.06f ? 1 : 0.6f) + new Color(0, 0, 0, Mathf.Clamp01(0.5f - 48 * Box(p, 0.95f, 0.95f, 0.42f))), 44);
        }

        // Distances to the middle of the line
        private static void Icon(string name, Func<Vector2, float> distance) =>
            Draw($"{k_Folder}/Icon{name}.png", k_IconSize, k_IconSize, 1, p => new Color(1, 1, 1, Mathf.Clamp01(0.5f - (distance(p) - k_IconLine) * k_IconSize / 2)));

        private static float Stroke(Vector2 p, float fromX, float fromY, float toX, float toY) => SegmentDistance(p, new Vector2(fromX, fromY), new Vector2(toX, toY));

        private static float Slider(Vector2 p, float knob)
        {
            float circle = Mathf.Abs((p - new Vector2(knob, 0)).magnitude - 0.17f);
            float line = Mathf.Abs(p.x - knob) < 0.17f ? float.MaxValue : Stroke(p, -0.7f, 0, 0.7f, 0);
            return Mathf.Min(circle, line);
        }

        private static float Speaker(Vector2 p)
        {
            Vector2[] outline = { new Vector2(-0.68f, 0.2f), new Vector2(-0.42f, 0.2f), new Vector2(-0.08f, 0.5f), new Vector2(-0.08f, -0.5f), new Vector2(-0.42f, -0.2f), new Vector2(-0.68f, -0.2f) };
            float nearest = float.MaxValue;
            for (int i = 0; i < outline.Length; i++)
                nearest = Mathf.Min(nearest, SegmentDistance(p, outline[i], outline[(i + 1) % outline.Length]));
            return nearest;
        }

        /// <summary>From one angle to the other, in degrees against the clock.</summary>
        private static float Arc(Vector2 p, float radius, float from, float to)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg - from, 360);
            return angle <= to - from ? Mathf.Abs(p.magnitude - radius) : Mathf.Min((p - Point(radius, from)).magnitude, (p - Point(radius, to)).magnitude);
        }

        private static Vector2 Point(float radius, float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;

        private static float Box(Vector2 p, float halfWidth, float halfHeight, float corner)
        {
            var past = new Vector2(Mathf.Abs(p.x) - halfWidth + corner, Mathf.Abs(p.y) - halfHeight + corner);
            return Vector2.Max(past, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(past.x, past.y), 0) - corner;
        }

        private static float Fill(float distance) => Mathf.Clamp01(0.5f - distance * k_Size / (2 * k_Reach));

        private static Color Grey(float light) => new Color(light, light, light, 0);

        /// <summary>How light the tile is: rough stone with a bevel that catches light from the upper left.</summary>
        private static float Relief(Vector2 p)
        {
            float nearest = float.MinValue;
            Vector2 normal = default;
            for (int side = 0; side < Hex.Sides; side++)
            {
                Vector2 middle = SideMiddle(side);
                float distance = Vector2.Dot(p, middle.normalized) - middle.magnitude;
                if (distance <= nearest)
                    continue;
                nearest = distance;
                normal = middle.normalized;
            }
            float light = LineArt.TileShade + 0.05f * (Rough(p * 3) - 0.5f);
            bool isBevel = nearest > -k_TileGap - k_Bevel;
            return Mathf.Clamp01(isBevel ? light + k_BevelLight * Vector2.Dot(normal, s_Light) : light);
        }

        /// <summary>A plain gradient: light behind the board, dark at the edges. The fine noise hides its steps.</summary>
        private static float WallLight(Vector2 p)
        {
            var fromCentre = new Vector2(p.x / (k_WallSide * 1.1f), p.y / k_WallSide);
            float light = Mathf.Lerp(0.8f, 0.3f, Mathf.SmoothStep(0, 1, fromCentre.magnitude));
            float noise = Mathf.Repeat(Mathf.Sin(Vector2.Dot(p, new Vector2(1291.7f, 7823.3f))) * 43758.5f, 1) - 0.5f;
            return light + 0.025f * noise;
        }

        // Noise in three sizes, around 0.5
        private static float Rough(Vector2 p) => (Mathf.PerlinNoise(p.x + 20, p.y + 20) * 4 + Mathf.PerlinNoise(p.x * 3 + 70, p.y * 3 + 70) * 2 + Mathf.PerlinNoise(p.x * 9 + 90, p.y * 9 + 90)) / 7;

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

        private static Sprite Draw(string name, Func<Vector2, float> alpha) => Draw(name, p => new Color(1, 1, 1, alpha(p)));

        private static Sprite Draw(string name, Func<Vector2, Color> colour) => Draw($"{k_Folder}/{name}.png", k_Size, k_Size, k_Reach, colour);

        /// <summary>The sprite reaches this far up and down from its middle.</summary>
        private static Sprite Draw(string path, int width, int height, float reach, Func<Vector2, Color> colour, float border = 0)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = colour(new Vector2(i % width + 0.5f - width / 2f, i / width + 0.5f - height / 2f) * (2 * reach / height));
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = height / (2 * reach);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // the atlas compresses
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteExtrude = k_OutlineMargin;
            settings.spriteBorder = Vector4.one * border;
            settings.spriteMeshType = border > 0 ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

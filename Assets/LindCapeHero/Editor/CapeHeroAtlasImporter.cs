using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Lind.CapeHero.Editor
{
    [ScriptedImporter(9, "lindcapeatlas")]
    public sealed class CapeHeroAtlasImporter : ScriptedImporter
    {
        // Source rows run from top to bottom. Unity sprite rectangles start at the bottom.
        private static readonly string[] Views =
        {
            "South", "SouthEast", "East", "NorthEast",
            "North", "NorthWest", "West", "SouthWest"
        };

        public override void OnImportAsset(AssetImportContext context)
        {
            string directory = Path.GetDirectoryName(context.assetPath);
            string[] lines = File.ReadAllLines(context.assetPath);
            if (lines.Length != 1 && lines.Length != 3 && lines.Length != 4)
            {
                context.LogImportError("Specify the source PNG, optional facing names, and optional Walk cycle type.");
                return;
            }

            bool isCycle = lines.Length > 1;
            string cycleName = lines.Length == 4 ? lines[3].Trim() : "Run";
            if (isCycle && (System.Array.IndexOf(Views, lines[1]) < 0 ||
                            System.Array.IndexOf(Views, lines[2]) < 0 || lines[1] == lines[2] ||
                            (cycleName != "Run" && cycleName != "Walk")))
            {
                context.LogImportError("Movement sheets require two different facing names and a Run or Walk cycle.");
                return;
            }

            string sourcePath = Path.GetFullPath(Path.Combine(directory, lines[0].Trim()));
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string assetPath = Path.GetRelativePath(projectRoot, sourcePath).Replace('\\', '/');
            context.DependsOnSourceAsset(assetPath);

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(sourcePath)) ||
                texture.width % 4 != 0 || texture.height % 2 != 0)
            {
                Object.DestroyImmediate(texture);
                context.LogImportError("Facing sheets must be transparent PNGs arranged as four columns and two rows.");
                return;
            }

            int columns = isCycle && cycleName == "Run" && texture.width == 3072 && texture.height == 1024 ? 8 : 4;
            int width = texture.width / columns;
            int height = texture.height / 2;
            bool originalSheet = Path.GetFileNameWithoutExtension(sourcePath) == "CapeHeroSheet";
            texture.name = originalSheet ? "CapeHeroViews" : Path.GetFileNameWithoutExtension(context.assetPath);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            context.AddObjectToAsset("Texture", texture);
            context.SetMainObject(texture);

            // In this project the player's collider is centred 0.5 units above its base.
            // The swordsman sheet has 38 px of space below the boots in each 512 px row.
            float bottomPadding = originalSheet ? 0f : 38f / 512f - 9f / 416f;
            var pivot = new Vector2(0.5f, 136f / 416f + bottomPadding);
            float pixelsPerUnit = 256f * height / 416f;
            for (int i = 0; i < columns * 2; i++)
            {
                var rect = new Rect((i % columns) * width, (1 - i / columns) * height, width, height);
                var view = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                view.name = isCycle ? $"{lines[i / columns + 1]}_{cycleName}{i % columns}" : Views[i];
                context.AddObjectToAsset(view.name, view);
            }

            if (originalSheet) BakeArmPoses(context, texture, width, height, pivot, pixelsPerUnit);
            texture.Apply(false, true);
        }
        private static void BakeArmPoses(AssetImportContext context, Texture2D source, int w, int h, Vector2 pivot, float ppu)
        {
            // Hand centres in the eight original facing cells, in bottom-left coordinates.
            float[] handX = { .67f, .47f, .52f, .64f, .67f, .37f, .48f, .54f };
            float[] swing = { 0f, -26f, -15f, 25f, 48f, 26f, 0f };
            var sourcePixels = source.GetPixels32();
            var pixels = new Color32[w * h];
            for (int facing = 0; facing < Views.Length; facing++)
            {
                var sheet = new Texture2D(w * swing.Length, h, TextureFormat.RGBA32, false)
                { name = Views[facing] + "_Swing", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
                context.AddObjectToAsset(sheet.name, sheet);
                int left = facing % 4 * w, bottom = (1 - facing / 4) * h;
                float sign = facing >= 5 ? -1f : 1f;
                for (int frame = 0; frame < swing.Length; frame++)
                {
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // Rotate the sleeve region around the shoulder with a continuous falloff.
                        float dx = x - handX[facing] * w, dy = y - .51f * h;
                        float radius = Mathf.Sqrt(dx * dx + dy * dy);
                        float weight = 1f - Mathf.SmoothStep(0f, 1f, (radius / h - .15f) / .13f);
                        weight *= Mathf.Clamp01(-dy / (.055f * h));
                        float angle = swing[frame] * sign * weight * Mathf.Deg2Rad;
                        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                        int u = Mathf.Clamp(Mathf.RoundToInt(handX[facing] * w + cos * dx + sin * dy), 0, w - 1);
                        int v = Mathf.Clamp(Mathf.RoundToInt(.51f * h - sin * dx + cos * dy), 0, h - 1);
                        pixels[y * w + x] = sourcePixels[(bottom + v) * source.width + left + u];
                    }
                    sheet.SetPixels32(frame * w, 0, w, h, pixels);
                    var sprite = Sprite.Create(sheet, new Rect(frame * w, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect);
                    sprite.name = $"{Views[facing]}_Swing_{frame}";
                    context.AddObjectToAsset(sprite.name, sprite);
                }
                sheet.Apply(false, true);
            }
        }
    }
}

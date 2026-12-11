using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Lind.CapeHero.Editor
{
    [ScriptedImporter(3, "lindcapeatlas")]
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

            int width = texture.width / 4;
            int height = texture.height / 2;
            bool originalSheet = Path.GetFileNameWithoutExtension(sourcePath) == "CapeHeroSheet";
            texture.name = originalSheet ? "CapeHeroViews" : Path.GetFileNameWithoutExtension(context.assetPath);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            context.AddObjectToAsset("Texture", texture);
            context.SetMainObject(texture);

            // In this project the player's collider is centred 0.5 units above its base.
            // The swordsman sheet has 38 px of space below the boots in each 512 px row.
            float bottomPadding = originalSheet ? 0f : 38f / 512f - 9f / 416f;
            var pivot = new Vector2(0.5f, 136f / 416f + bottomPadding);
            float pixelsPerUnit = 256f * height / 416f;
            for (int i = 0; i < Views.Length; i++)
            {
                var rect = new Rect((i % 4) * width, (1 - i / 4) * height, width, height);
                var view = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                view.name = isCycle ? $"{lines[i / 4 + 1]}_{cycleName}{i % 4}" : Views[i];
                context.AddObjectToAsset(view.name, view);
            }

            texture.Apply(false, true);
        }
    }
}

using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Lind.CapeHero.Editor
{
    [ScriptedImporter(1, "lindcapeatlas")]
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
            string sourcePath = Path.GetFullPath(Path.Combine(directory, File.ReadAllText(context.assetPath).Trim()));
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string assetPath = Path.GetRelativePath(projectRoot, sourcePath).Replace('\\', '/');
            context.DependsOnSourceAsset(assetPath);

            const int width = 352;
            const int height = 416;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(sourcePath)) ||
                texture.width != width * 4 || texture.height != height * 2)
            {
                Object.DestroyImmediate(texture);
                context.LogImportError("CapeHeroSheet.png must be a 1408 x 832 PNG.");
                return;
            }

            texture.name = "CapeHeroViews";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            context.AddObjectToAsset("Texture", texture);
            context.SetMainObject(texture);

            // In this project the player's collider is centred 0.5 units above its base.
            var pivot = new Vector2(0.5f, 136f / height);
            for (int i = 0; i < Views.Length; i++)
            {
                var rect = new Rect((i % 4) * width, (1 - i / 4) * height, width, height);
                var view = Sprite.Create(texture, rect, pivot, 256f, 0, SpriteMeshType.FullRect);
                view.name = Views[i];
                context.AddObjectToAsset(Views[i], view);
            }

            texture.Apply(false, true);
        }
    }
}

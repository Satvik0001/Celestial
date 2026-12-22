using UnityEditor;

namespace Celestial.EditorTools
{
    public sealed class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Celestial/Resources/Sky/")) return;
            var texture = (TextureImporter)assetImporter;
            bool atlas = assetPath.Contains("/Worlds") || assetPath.Contains("/Horizons");
            bool opaque = atlas || assetPath.EndsWith("Night.png") || assetPath.EndsWith("Icon.png") || assetPath.EndsWith("Marble.png");
            texture.textureType = TextureImporterType.Default;
            texture.alphaSource = opaque ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            texture.alphaIsTransparency = !opaque;
            texture.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.isReadable = false;
            texture.mipmapEnabled = false;
            texture.maxTextureSize = assetPath.EndsWith("Star.png") ? 128 : atlas || assetPath.EndsWith("Night.png") ? 2048 : 1024;
            foreach (string target in new[] { "Android", "iPhone" })
            {
                var settings = texture.GetPlatformTextureSettings(target);
                settings.overridden = true;
                settings.maxTextureSize = texture.maxTextureSize;
                settings.format = target == "Android" ? (opaque ? TextureImporterFormat.ETC2_RGB4 : TextureImporterFormat.ETC2_RGBA8)
                    : TextureImporterFormat.ASTC_6x6;
                texture.SetPlatformTextureSettings(settings);
            }
        }
    }
}

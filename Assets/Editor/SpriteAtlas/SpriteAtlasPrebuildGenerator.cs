// [UNITY-SKILL:SPRITEATLAS]
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using System.IO;

public class SpriteAtlasPrebuildGenerator : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
        GenerateSolitaireAtlas("Assets/MainAtlas.spriteatlasv2");
    }

    private void GenerateSolitaireAtlas(string path)
    {
        var atlasAsset = new SpriteAtlasAsset();

        Object spritesFolder = AssetDatabase.LoadAssetAtPath<Object>("Assets/Sprites");
        if (spritesFolder != null)
        {
            atlasAsset.Add(new[] { spritesFolder });
        }

        SpriteAtlasAsset.Save(atlasAsset, path);
        AssetDatabase.ImportAsset(path);

        SpriteAtlasImporter importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
        if (importer != null)
        {
            importer.includeInBuild = true;

            var packingSettings = importer.packingSettings;
            packingSettings.enableRotation = false;
            packingSettings.enableTightPacking = false;
            packingSettings.padding = 4;
            importer.packingSettings = packingSettings;

            TextureImporterPlatformSettings iosSettings = new TextureImporterPlatformSettings
            {
                name = "iPhone",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_6x6
            };
            importer.SetPlatformSettings(iosSettings);
            importer.SaveAndReimport();
        }
    }
}

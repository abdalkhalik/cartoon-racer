using System;
using System.IO;
using CartoonRacer;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace CartoonRacerEditor
{
    // Opt in only our meshes. Other .bytes files retain Unity's standard TextAsset importer.
    [ScriptedImporter(2, new string[] { }, new[] { "bytes" })]
    public sealed class CraftedModelImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string name = Path.GetFileNameWithoutExtension(ctx.assetPath);
            byte[] packed = CraftedAsset.PackForImport(File.ReadAllBytes(ctx.assetPath), name);
            var asset = new TextAsset(packed.AsSpan()) { name = name };
            ctx.AddObjectToAsset("mesh", asset);
            ctx.SetMainObject(asset);
        }

        [MenuItem("Cartoon Racer/Art/Pack and verify crafted models")]
        public static void PackAndVerify()
        {
            string[] models = Directory.GetFiles("Assets/Resources/Crafted", "*.bytes");
            if (models.Length == 0) throw new FileNotFoundException("No crafted models");
            using (new AssetDatabase.AssetEditingScope())
                foreach (string file in models)
                {
                    string path = file.Replace('\\', '/');
                    if (AssetDatabase.GetImporterOverride(path) != typeof(CraftedModelImporter))
                        AssetDatabase.SetImporterOverride<CraftedModelImporter>(path);
                }
            long bytes = 0;
            foreach (string file in models)
            {
                string path = file.Replace('\\', '/');
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                var expected = CraftedAsset.PackForImport(File.ReadAllBytes(path), path);
                if (asset == null || !expected.AsSpan().SequenceEqual(asset.bytes))
                    throw new InvalidDataException("Model import mismatch: " + path);
                bytes += expected.Length;
            }
            Debug.Log($"Verified {models.Length} packed models ({bytes} bytes)");
        }
    }
}

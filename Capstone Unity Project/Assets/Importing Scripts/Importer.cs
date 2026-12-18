using Unity.USDToolkit;
using System.IO;
using UnityEngine;

public class Importer : MonoBehaviour
{
    [SerializeField] private string usdPath;
    public bool importIT = false;
    int scanNum = 1;

    private string path1 = "/Users/bella/Downloads/Creature-Scanner/Capstone/scan_";
    private string path2 = ".usdz";

    private async void Update()
    {
        usdPath = path1 + scanNum + path2;
        if(importIT == true || File.Exists(usdPath))
        {
            scanNum++;
            Import();
            importIT = false;
        }
    }

    async void Import()
    {
        UsdImportPreviewInfo preview = UsdImporter.GetPreviewInfo(usdPath);
        Debug.Log($"{preview.MeshCount} meshes, {preview.TriangleCount} triangles, up axis {preview.UpAxis}");

        UsdImportResult result = await UsdImporter.ImportAsync(usdPath, new UsdImportOptions
        {
            Parent = transform,
            ImportMaterials = true,
            ImportTextures = true
        });

        // ImportAsync returns once the objects are built; textures keep streaming in.
        await result.TexturesReady;
        Debug.Log(result.ToString());
    }
}


using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using UnityEngine;
using Unity.USDToolkit;
using System.IO;

public class ObjectManager : MonoBehaviour
{
    const int Capacity = 200;
    static readonly Interactable[] masterList = new Interactable[Capacity];
    public static readonly ReadOnlyCollection<Interactable> MasterList =
        new ReadOnlyCollection<Interactable>(masterList);
    public static int Count { get; private set; }
    public Creature prefab;
    public float creatureScale = 1f;
    public float spawnY = 0.5f;
    public float baseOffsetAdjust = 0f;
    public bool spawn = false;

    [SerializeField] private string usdPath;
    public bool importIT = false;
    int scanNum = 1;

    private string path1 = "/Users/bella/Downloads/Creature-Scanner/Capstone/scan_";
    private string path2 = ".usdz";

    void Awake()
    {
        Array.Clear(masterList, 0, masterList.Length);
        Count = 0;
    }

    void Update()
    {
        if (spawn)
        {
            SpawnCreature(null);
            spawn = false;
        }

        usdPath = path1 + scanNum + path2;
        if (importIT == true || File.Exists(usdPath))
        {
            scanNum++;
            importIT = false;
            ImportAndSpawn(usdPath);
        }
    }

    async void ImportAndSpawn(string path)
    {
        GameObject scan = await Import(path);
        SpawnCreature(scan);
    }

    void SpawnCreature(GameObject scan)
    {
        if (Count >= Capacity)
        {
            Debug.LogWarning("MasterList is full");
            return;
        }
        Creature creature = Instantiate(prefab, new Vector3(0f, spawnY, 0f), Quaternion.identity);
        creature.transform.localScale = Vector3.one * creatureScale;
        masterList[Count] = creature;
        Count++;

        if (scan == null) return;

        // Swap the creature's mesh and material for the scanned ones
        MeshFilter scanFilter = scan.GetComponentInChildren<MeshFilter>();
        MeshRenderer scanRenderer = scan.GetComponentInChildren<MeshRenderer>();
        MeshFilter creatureFilter = creature.GetComponentInChildren<MeshFilter>();
        MeshRenderer creatureRenderer = creature.GetComponentInChildren<MeshRenderer>();

        // fix height
        if (scanFilter != null && creatureFilter != null)
        {
            creatureFilter.sharedMesh = scanFilter.sharedMesh;

            Bounds b = creatureFilter.sharedMesh.bounds;
            if (creatureFilter.transform != creature.transform)
            {
                Vector3 s = creatureFilter.transform.localScale;
                creatureFilter.transform.localPosition =
                    new Vector3(-b.center.x * s.x, -b.min.y * s.y, -b.center.z * s.z);
            }
            else
            {
                var agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null) agent.baseOffset = -b.min.y * creatureScale + baseOffsetAdjust;
            }
        }
        if (scanRenderer != null && creatureRenderer != null)
            creatureRenderer.sharedMaterials = scanRenderer.sharedMaterials;

        Destroy(scan); // only needed it for its mesh
    }

    public static bool Register(Interactable obj)
    {
        if (obj == null || Count >= Capacity) return false;

        for (int i = 0; i < Count; i++)
            if (masterList[i] == obj) return false;

        masterList[Count] = obj;
        Count++;
        return true;
    }

    async Task<GameObject> Import(string path)
    {
        UsdImportPreviewInfo preview = UsdImporter.GetPreviewInfo(path);
        Debug.Log($"{preview.MeshCount} meshes, {preview.TriangleCount} triangles, up axis {preview.UpAxis}");

        // Import into a temporary holder so we can grab the mesh from it
        GameObject holder = new GameObject("Scan Import");

        UsdImportResult result = await UsdImporter.ImportAsync(path, new UsdImportOptions
        {
            Parent = holder.transform,
            ImportMaterials = true,
            ImportTextures = true
        });

        // ImportAsync returns once the objects are built; textures keep streaming in.
        await result.TexturesReady;
        return holder;
    }
}
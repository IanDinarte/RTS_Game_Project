using UnityEditor;
using UnityEngine;

public static class CreateDiamondMesh
{
    [MenuItem("Tools/Create Diamond Mesh Prefab")]
    static void Create()
    {
        // cell size (1, 0.5): losango com largura 1 e altura 0.5
        var mesh = new Mesh { name = "DiamondMesh" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, 0f, 0f),    // esquerda
            new Vector3(0f, 0.25f, 0f),    // topo
            new Vector3(0.5f, 0f, 0f),     // direita
            new Vector3(0f, -0.25f, 0f),   // baixo
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        AssetDatabase.CreateAsset(mesh, "Assets/Prefabs/DiamondMesh.asset");

        var go = new GameObject("DiamondMeshPrefab");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/DiamondMeshPrefab.prefab");
        Object.DestroyImmediate(go);

        AssetDatabase.SaveAssets();
        Debug.Log("Criado: Assets/Prefabs/DiamondMesh.asset e Assets/Prefabs/DiamondMeshPrefab.prefab");
    }
}
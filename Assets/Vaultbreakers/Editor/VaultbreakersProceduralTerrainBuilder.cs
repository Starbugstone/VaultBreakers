using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vaultbreakers.Dungeon;
using Vaultbreakers.Zones;

namespace Vaultbreakers.Editor
{
    public static class VaultbreakersProceduralTerrainBuilder
    {
        public const string ScenePath = "Assets/Vaultbreakers/Scenes/Prototype/Dock9_Procedural.unity";
        private const string MeshFolder = "Assets/Vaultbreakers/Art/Environments/Procedural";

        [MenuItem("Vaultbreakers/Setup/Rebuild Procedural Dock9 Terrain")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(VaultbreakersDungeonBuilder.ScenePath);
            var environment = GameObject.Find("Environment").transform;
            // Keep the established gate references; the procedural geometry owns all other collision.
            for (var i = environment.childCount - 1; i >= 0; i--)
            {
                var child = environment.GetChild(i);
                if (child.name.StartsWith("Dock9 exit ") || child.name.StartsWith("Dock9 entrance ")) continue;
                Object.DestroyImmediate(child.gameObject);
            }
            var names = new[] { "DG_Tile", "DG_VaultTile", "DG_BlackGlass", "DG_Ink", "DG_Stone", "DG_Steel",
                "DG_Gold", "DG_Rune", "DG_Hood", "DG_Cape", "DG_Flame", "DG_StoneLight" };
            var palette = new Material[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                palette[i] = VaultbreakersRenderSetup.LoadMaterial(names[i]);
                if (palette[i] == null) throw new FileNotFoundException("Missing terrain material: " + names[i]);
            }
            var terrain = Object.FindAnyObjectByType<ZoneController>().gameObject.AddComponent<ProceduralDungeonTerrain>();
            terrain.Configure(palette); terrain.Regenerate(9001);
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Vaultbreakers/Art/Environments", "Procedural");
            foreach (var filter in terrain.GeneratedRoot.GetComponentsInChildren<MeshFilter>())
            {
                var generated = filter.sharedMesh;
                var path = MeshFolder + "/" + generated.name + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (saved == null) { AssetDatabase.CreateAsset(generated, path); saved = generated; }
                else { EditorUtility.CopySerialized(generated, saved); Object.DestroyImmediate(generated); }
                filter.sharedMesh = saved;
            }
            terrain.TransferPreviewMeshOwnership();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Procedural Dock9 preview baked with seed 9001.");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Vaultbreakers.Zones;

namespace Vaultbreakers.Dungeon
{
    [DefaultExecutionOrder(-120)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ZoneController))]
    public sealed class ProceduralDungeonTerrain : MonoBehaviour
    {
        [SerializeField] private int seed = 9001;
        [SerializeField] private bool randomizeNewRuns = true;
        [SerializeField] private Material[] materials;
        [SerializeField, HideInInspector] private GameObject generatedRoot;
        private List<Mesh> ownedMeshes = new();
        private ZoneController zone;
        private bool startedRun, fixedCommandSeed;
        private int commandSeed;
        public int ActiveSeed { get; private set; }
        public ProceduralDungeonLayout Layout { get; private set; }
        public GameObject GeneratedRoot => generatedRoot;
        public bool RandomizeNewRuns => randomizeNewRuns && !fixedCommandSeed;

        public void Configure(Material[] palette, int initialSeed = 9001, bool randomize = true)
        { materials = palette; seed = initialSeed; randomizeNewRuns = randomize; }

        private void Awake()
        {
            zone = GetComponent<ZoneController>();
            fixedCommandSeed = ProceduralDungeonLayout.TryReadSeed(Environment.GetCommandLineArgs(), out commandSeed);
            zone.Resetting += OnReset;
        }

        private void OnReset(ZoneResetReason reason)
        {
            if (reason != ZoneResetReason.Run) return;
            var next = fixedCommandSeed ? commandSeed : !randomizeNewRuns ? seed : startedRun
                ? ProceduralDungeonLayout.NextSeed(ActiveSeed) : unchecked(Environment.TickCount ^ Guid.NewGuid().GetHashCode());
            Regenerate(next); startedRun = true;
            Debug.Log($"Dock9 terrain v{ProceduralDungeonLayout.Version}, seed {ActiveSeed}, {Layout.CellCount} floor cells.");
        }

        /// <summary>Used by setup to bake the preview and by run resets before encounters spawn.</summary>
        public void Regenerate(int terrainSeed)
        {
            if (materials == null || materials.Length != 12 || Array.Exists(materials, m => m == null))
                throw new InvalidOperationException("Procedural terrain requires the twelve Dock9 materials. Run project setup.");
            var layout = new ProceduralDungeonLayout(terrainSeed);
            var next = new GameObject("Generated Dock9 terrain");
            next.transform.SetParent(transform, false);
            var meshes = DungeonTerrainGeometry.Build(layout, materials, next.transform);
            if (generatedRoot != null) { generatedRoot.SetActive(false); Release(generatedRoot); }
            foreach (var mesh in ownedMeshes) Release(mesh);
            generatedRoot = next; ownedMeshes = meshes; Layout = layout; ActiveSeed = terrainSeed;
            Physics.SyncTransforms();
        }

        /// <summary>Setup has saved these meshes as assets and now owns their lifetime.</summary>
        public void TransferPreviewMeshOwnership() => ownedMeshes.Clear();

        private static void Release(UnityEngine.Object value)
        {
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }

        private void OnDestroy()
        {
            if (zone != null) zone.Resetting -= OnReset;
            foreach (var mesh in ownedMeshes) if (mesh != null) Release(mesh);
            ownedMeshes.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vaultbreakers.Dungeon;

namespace Vaultbreakers.Tests.EditMode
{
    public sealed class ProceduralTerrainTests
    {
        private static string Signature(ProceduralDungeonLayout layout) => string.Join(";", layout.Rows.Select(r => $"{r.Z},{r.MinX},{r.MaxX}"));

        [TestCase(0)] [TestCase(9001)] [TestCase(-17)] [TestCase(int.MinValue)] [TestCase(int.MaxValue)]
        public void SeedReproducesTheSameLayoutWithoutConsumingUnityRandom(int seed)
        {
            var state = UnityEngine.Random.state;
            var a = new ProceduralDungeonLayout(seed); var b = new ProceduralDungeonLayout(seed);
            Assert.That(Signature(a), Is.EqualTo(Signature(b)));
            Assert.That(UnityEngine.Random.state, Is.EqualTo(state));
            Assert.That(ProceduralDungeonLayout.NextSeed(seed), Is.Not.EqualTo(seed));
        }

        [Test]
        public void SeedsProduceDifferentRoomOutlinesAndBridgeWidths()
        {
            var signatures = new HashSet<string>(); var widths = new HashSet<int>();
            for (var seed = 0; seed < 128; seed++)
            {
                var layout = new ProceduralDungeonLayout(seed); signatures.Add(Signature(layout));
                foreach (var row in layout.Rows) if (row.Bridge) widths.Add(row.MaxX - row.MinX);
            }
            Assert.That(signatures.Count, Is.GreaterThan(120));
            CollectionAssert.AreEquivalent(new[] { 6, 8, 10 }, widths);
        }

        [Test]
        public void ManySeedsKeepEveryCellConnectedAndAllCombatAnchorsOnSolidGround()
        {
            var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            for (var seed = -128; seed < 128; seed++)
            {
                var layout = new ProceduralDungeonLayout(seed);
                var visited = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>();
                queue.Enqueue(Vector2Int.zero); visited.Add(Vector2Int.zero);
                while (queue.Count > 0)
                {
                    var point = queue.Dequeue();
                    foreach (var direction in directions)
                    {
                        var next = point + direction;
                        if (layout.Contains(next.x, next.y) && visited.Add(next)) queue.Enqueue(next);
                    }
                }
                Assert.That(visited.Count, Is.EqualTo(layout.CellCount), "Disconnected seed " + seed);
                for (var room = 0; room < 3; room++)
                    for (var x = -10; x < 10; x++) for (var z = -10; z < 10; z++)
                        Assert.That(layout.Contains(x, z + room * 28), Is.True, "Reserved combat footprint changed.");
                for (var z = -9; z <= 64; z++) for (var x = -2; x < 2; x++)
                    Assert.That(layout.Contains(x,z), Is.True, "The centre route must never have holes.");
                Assert.That(layout.Contains(DungeonLayout.CorePosition), Is.True);
                Assert.That(layout.Rows.Count, Is.EqualTo(76));
                Assert.That(layout.CellCount, Is.LessThan(1750), "Generation must remain bounded.");
            }
        }

        [Test]
        public void PickupClampingStaysOnTerrainWithClearanceIncludingTaperedCorners()
        {
            for (var seed = 0; seed < 32; seed++)
            {
                var layout = new ProceduralDungeonLayout(seed);
                for (var room = 0; room < 3; room++)
                    for (var x = -30; x <= 30; x += 3) for (var z = -15; z <= 15; z += 3)
                    {
                        var point = layout.ClampPickup(new Vector3(x,.5f,z + room * DungeonLayout.RoomSpacing), room);
                        foreach (var direction in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                            Assert.That(layout.Contains(point + direction * .7f), Is.True);
                        Assert.That(point.y, Is.EqualTo(.5f));
                    }
            }
        }

        [TestCase("0", true, 0)] [TestCase("-2147483648", true, int.MinValue)]
        [TestCase("2147483647", true, int.MaxValue)] [TestCase("oops", false, 0)] [TestCase("2147483648", false, 0)]
        public void FixedSeedArgumentAcceptsSignedIntegersAndRejectsInvalidValues(string text, bool valid, int expected)
        {
            Assert.That(ProceduralDungeonLayout.TryReadSeed(new[] { "game", "--terrain-seed", text }, out var seed), Is.EqualTo(valid));
            Assert.That(seed, Is.EqualTo(expected));
        }

        [Test]
        public void MissingSeedArgumentDoesNotLockGeneration()
        {
            Assert.That(ProceduralDungeonLayout.TryReadSeed(Array.Empty<string>(), out _), Is.False);
            Assert.That(ProceduralDungeonLayout.TryReadSeed(new[] { "--terrain-seed" }, out _), Is.False);
        }

        [Test]
        public void DarkFoundationsDoNotOverlapTheVisibleDeckSurface()
        {
            foreach (var key in new[] { 3, 19, 35 })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Vaultbreakers/Art/Environments/Procedural/Dock9_Terrain_{key}.asset");
                Assert.That(mesh, Is.Not.Null);
                var vertices = mesh.vertices; var normals = mesh.normals;
                Assert.That(Enumerable.Range(0, vertices.Length).Any(i => Mathf.Abs(vertices[i].y) < .001f && normals[i].y > .99f), Is.False,
                    "Upward foundation faces must not share y=0 with deck panels; that causes z-fighting.");
            }
        }

        [Test]
        public void ProceduralSceneIsTheEntryPointAndAllPreviewMeshesHaveUpwardFloors()
        {
            Assert.That(EditorBuildSettings.scenes.First(s => s.enabled).path, Is.EqualTo(Vaultbreakers.Editor.VaultbreakersProceduralTerrainBuilder.ScenePath));
            foreach (var key in new[] { 0, 17, 34 })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Vaultbreakers/Art/Environments/Procedural/Dock9_Terrain_{key}.asset");
                Assert.That(mesh, Is.Not.Null);
                var vertices = mesh.vertices; var normals = mesh.normals;
                Assert.That(vertices.Length, Is.GreaterThan(100));
                Assert.That(mesh.tangents.Length, Is.EqualTo(vertices.Length), "The shared normal-mapped materials require mesh tangents.");
                Assert.That(Enumerable.Range(0, vertices.Length).Any(i => Mathf.Abs(vertices[i].y) < .0001f && normals[i].y > .99f), Is.True);
            }
        }
    }
}

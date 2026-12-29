using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Vaultbreakers.Combat;
using Vaultbreakers.Core;
using Vaultbreakers.Dungeon;
using Vaultbreakers.Gems;
using Vaultbreakers.Player;
using Vaultbreakers.Zones;

namespace Vaultbreakers.Tests.PlayMode
{
    public sealed class ProceduralTerrainPlayModeTests
    {
        private ZoneController zone;
        private ProceduralDungeonTerrain terrain;
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("Dock9_Procedural"); yield return null;
            zone = Object.FindAnyObjectByType<ZoneController>(); terrain = zone.GetComponent<ProceduralDungeonTerrain>();
            zone.Player.SetInvulnerable(true); terrain.Regenerate(9001); yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup() { Time.timeScale = 1; yield return IsolatedTestBed.Load(); }
        private IEnumerator Fight()
        {
            var deadline = Time.realtimeSinceStartup + 6;
            while (zone.State != ZoneState.Fighting && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(zone.State, Is.EqualTo(ZoneState.Fighting));
        }
        private void Move(Vector3 point)
        {
            var body = zone.Player.GetComponent<CharacterController>(); body.enabled = false;
            zone.Player.transform.position = point; body.enabled = true; Physics.SyncTransforms();
        }
        private void Clear()
        {
            foreach (var enemy in zone.Spawner.Roster.Instances)
                if (enemy.gameObject.activeSelf && !enemy.Health.IsDead) enemy.Health.ReceiveDamage(new DamageInfo(10000));
        }

        [UnityTest] public IEnumerator AllCellsHavePhysicalFloorsAndEveryExposedEdgeHasABarrier()
        {
            foreach (var seed in new[] { 9001, -42, int.MinValue, int.MaxValue })
            {
                terrain.Regenerate(seed); yield return null;
                foreach (var row in terrain.Layout.Rows)
                    for (var x = row.MinX; x < row.MaxX; x++)
                    {
                        var point = ProceduralDungeonLayout.CellCenter(x, row.Z);
                        Assert.That(Physics.Raycast(point + Vector3.up * .1f, Vector3.down, out var floor, .3f, 1 << GameLayers.Environment), Is.True);
                        Assert.That(floor.point.y, Is.EqualTo(0).Within(.01f));
                        foreach (var direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up })
                        {
                            if (terrain.Layout.Contains(x + direction.x, row.Z + direction.y)) continue;
                            var ray = new Vector3(direction.x,0,direction.y);
                            Assert.That(Physics.Raycast(point + Vector3.up * .5f, ray, .75f, 1 << GameLayers.Environment), Is.True,
                                "Missing boundary at " + x + "," + row.Z);
                        }
                    }
            }
        }

        [Test] public void SolidPropsDoNotOverlapEachOther()
        {
            var props = terrain.GeneratedRoot.GetComponentsInChildren<BoxCollider>()
                .Where(c => c.name is "Crate collision" or "Lamp collision" or "Pillar collision" or "Core cache collision").ToArray();
            Assert.That(props.Length, Is.EqualTo(46), "Eleven furnishings and four gate jambs per room, plus the vault core.");
            for (var i = 0; i < props.Length; i++) for (var j = i + 1; j < props.Length; j++)
                Assert.That(props[i].bounds.Intersects(props[j].bounds), Is.False,
                    $"{props[i].name} at {props[i].bounds.center} overlaps {props[j].name} at {props[j].bounds.center}");
        }

        [UnityTest] public IEnumerator RetryDeathAndTrainingKeepTerrainWhileNewRunsReleaseOldMeshes()
        {
            yield return Fight();
            var seed = terrain.ActiveSeed; var root = terrain.GeneratedRoot;
            var meshes = root.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh).ToArray();
            zone.RestartWave(); yield return Fight();
            Assert.That(terrain.GeneratedRoot, Is.SameAs(root)); Assert.That(terrain.ActiveSeed, Is.EqualTo(seed));
            zone.Player.SetInvulnerable(false); zone.Player.ReceiveDamage(new DamageInfo(10000)); yield return Fight();
            Assert.That(terrain.GeneratedRoot, Is.SameAs(root));
            zone.EnterTraining(); yield return null; Assert.That(terrain.GeneratedRoot, Is.SameAs(root));
            zone.RestartRun(); yield return null;
            Assert.That(terrain.ActiveSeed, Is.EqualTo(ProceduralDungeonLayout.NextSeed(seed)));
            Assert.That(root == null, Is.True, "The old hierarchy must be released after a frame.");
            Assert.That(meshes.All(m => m == null), Is.True, "Runtime meshes must not leak on replay.");
            Assert.That(zone.GetComponentsInChildren<ProceduralDungeonTerrain>().Length, Is.EqualTo(1));
            Assert.That(zone.transform.Cast<Transform>().Count(t => t.name == "Generated Dock9 terrain"), Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator GeneratedRouteKeepsGatesTraversableAndAwardsCoreThenResetsLoot()
        {
            var body = zone.Player.GetComponent<CharacterController>();
            for (var room = 0; room < 3; room++)
            {
                yield return Fight(); Assert.That(zone.WaveNumber, Is.EqualTo(room + 1));
                foreach (var enemy in zone.Spawner.Roster.Instances)
                    if (enemy.gameObject.activeSelf) Assert.That(terrain.Layout.Contains(enemy.transform.position), Is.True);
                Move(zone.RoomOrigin + new Vector3(0,0,10)); body.Move(Vector3.forward * 4);
                Assert.That(zone.Player.transform.position.z, Is.LessThan(zone.RoomOrigin.z + 11.5f));
                Clear(); yield return null; yield return new WaitForSeconds(zone.TransitionRemaining + .1f);
                Assert.That(GameObject.Find("Dock9 exit " + room), Is.Null);
                if (room == 2) break;
                var destination = zone.RoomOrigin.z + DungeonLayout.AdvanceOffset + .4f;
                zone.Player.GetComponent<PlayerMotor>().enabled = false;
                var deadline = Time.realtimeSinceStartup + 8;
                while (zone.Player.transform.position.z < destination && Time.realtimeSinceStartup < deadline)
                {
                    body.Move(new Vector3(0,-.04f,.2f)); yield return null;
                    Assert.That(zone.Player.transform.position.y, Is.GreaterThan(-.2f), "The bridge must support the controller.");
                }
                Assert.That(zone.Player.transform.position.z, Is.GreaterThanOrEqualTo(destination), "A generated bridge blocked progression.");
                zone.Player.GetComponent<PlayerMotor>().enabled = true;
            }
            Assert.That(zone.State, Is.EqualTo(ZoneState.Complete)); Move(DungeonLayout.CorePosition + Vector3.back * 1.5f); yield return null;
            var journey = zone.GetComponent<DungeonJourney>(); Assert.That(journey.TreasureClaimed, Is.True);
            zone.RestartRun(); yield return Fight();
            Assert.That(journey.TreasureClaimed, Is.False); Assert.That(journey.Score, Is.Zero);
            Assert.That(zone.GetComponent<DungeonLoot>().Wallet.Total, Is.Zero);
        }

        [UnityTest] public IEnumerator PerimeterStopsTheControllerAndLootWorksInExpandedRoomWings()
        {
            yield return Fight(); Clear(); yield return null;
            zone.Player.GetComponent<PlayerMotor>().enabled = false;
            var row = terrain.Layout.Rows.First(r => r.Z == 0);
            var edge = row.MaxX * ProceduralDungeonLayout.CellSize;
            Move(new Vector3(edge - 1,0,.6f)); zone.Player.GetComponent<CharacterController>().Move(Vector3.right * 4);
            Assert.That(zone.Player.transform.position.x, Is.LessThan(edge - .2f));
            var loot = zone.GetComponent<DungeonLoot>(); loot.enabled = false; loot.Pool.Clear();
            var position = new Vector3(edge - 1.4f,0,1.2f); loot.Pool.Spawn(position, GemKind.Gold, 3);
            Assert.That(loot.Pool.TryNearest(position, out var gem), Is.True);
            Assert.That(gem.x, Is.GreaterThan(11.2f), "Expanded wings must not clamp gems back to the old arena.");
            Move(gem); for (var i = 0; i < 60; i++) loot.Pool.Tick(.02f, zone.Player.transform.position, true);
            Assert.That(loot.Wallet.Total, Is.EqualTo(3)); yield return null;
        }

        [UnityTest] public IEnumerator GeneratedCachesBreakAndCheckpointRetryRestoresThem()
        {
            yield return Fight();
            var loot = zone.GetComponent<DungeonLoot>(); var crate = loot.Containers.First(c => c.Room == 0);
            crate.GetComponent<Health>().ReceiveDamage(new DamageInfo(10000,zone.Player.gameObject));
            Assert.That(crate.IsBroken, Is.True); Assert.That(loot.Pool.ActiveValue, Is.EqualTo(loot.Balance.crateGems));
            var root = terrain.GeneratedRoot; zone.RestartWave(); yield return Fight();
            Assert.That(crate.IsBroken, Is.False); Assert.That(loot.Pool.ActiveCount, Is.Zero);
            Assert.That(terrain.GeneratedRoot, Is.SameAs(root));
        }
    }
}

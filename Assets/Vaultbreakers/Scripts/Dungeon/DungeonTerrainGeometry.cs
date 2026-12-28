using System.Collections.Generic;
using UnityEngine;
using Vaultbreakers.Core;

namespace Vaultbreakers.Dungeon
{
    internal sealed class DungeonTerrainGeometry
    {
        // Order is shared with the editor's existing-material palette.
        private const int Tile = 0, Vault = 1, Glass = 2, Ink = 3, Stone = 4, Steel = 5,
            Gold = 6, Cyan = 7, Cargo = 8, Orange = 9, Lamp = 10, Trim = 11;
        private readonly Dictionary<int, DungeonTerrainMesh> batches = new();
        private readonly Transform root;
        private int room;
        private DungeonTerrainMesh Mesh(int material)
        {
            var key = room * 16 + material;
            if (!batches.TryGetValue(key, out var mesh)) { mesh = new DungeonTerrainMesh(); batches.Add(key, mesh); }
            return mesh;
        }
        private void Box(int material, Vector3 center, Vector3 size, float bevel = .025f) => Mesh(material).Box(center, size, bevel);
        private void Solid(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name) { layer = GameLayers.Environment };
            go.transform.SetParent(root, false);
            var collider = go.AddComponent<BoxCollider>(); collider.center = center; collider.size = size;
        }
        private DungeonTerrainGeometry(Transform parent) => root = parent;

        public static List<Mesh> Build(ProceduralDungeonLayout layout, Material[] palette, Transform parent)
        {
            var builder = new DungeonTerrainGeometry(parent);
            builder.Floors(layout);
            for (var i = 0; i < ProceduralDungeonLayout.RoomCount; i++) { builder.room = i; builder.Furnish(layout); }
            var meshes = new List<Mesh>();
            foreach (var pair in builder.batches)
            {
                var mesh = pair.Value.Build("Dock9_Terrain_" + pair.Key);
                var go = new GameObject(mesh.name) { layer = GameLayers.Environment };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = palette[pair.Key % 16];
                meshes.Add(mesh);
            }
            return meshes;
        }

        private void Floors(ProceduralDungeonLayout layout)
        {
            const float cell = ProceduralDungeonLayout.CellSize;
            var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };
            foreach (var row in layout.Rows)
            {
                room = row.Room;
                var center = new Vector3((row.MinX + row.MaxX) * .5f * cell, -.32f, (row.Z + .5f) * cell);
                var size = new Vector3((row.MaxX - row.MinX) * cell, .64f, cell);
                Solid(row.Bridge ? "Bridge floor" : "Room floor", center, size);
                // Foundation top is -0.10m; the visible deck is at zero. Coplanar tops flicker.
                Box(Ink, center + Vector3.down * .24f, size + Vector3.up * .28f, .03f);
                for (var x = row.MinX; x < row.MaxX; x++)
                {
                    var point = ProceduralDungeonLayout.CellCenter(x, row.Z);
                    // Broad 2.4m slabs: seams are quiet, with occasional flush service plates.
                    var material = row.Bridge ? Vault : room == 0 ? Tile : room == 1 ? Vault : Glass;
                    var seamX = x % 2 == 0 ? .018f : .002f;
                    var seamZ = row.Z % 2 == 0 ? .018f : .002f;
                    Box(material, point + Vector3.down * .06f, new Vector3(cell - seamX, .12f, cell - seamZ), .008f);
                    if (ProceduralDungeonLayout.Hash(layout.Seed, x, row.Z) % 31 == 0 && Mathf.Abs(point.x) > 4)
                    {
                        Box(Ink, point + new Vector3(.36f,.007f,.3f), new Vector3(.3f,.014f,.22f), .004f);
                        Box(Steel, point + new Vector3(.36f,.017f,.3f), new Vector3(.2f,.01f,.035f), .002f);
                    }
                    foreach (var direction in directions)
                    {
                        if (layout.Contains(x + direction.x, row.Z + direction.y)) continue;
                        var alongX = direction.y != 0;
                        var edge = point + new Vector3(direction.x, 0, direction.y) * (cell * .5f);
                        var railSize = alongX ? new Vector3(cell + .02f, .65f, .24f) : new Vector3(.24f, .65f, cell + .02f);
                        Box(Stone, edge + Vector3.up * .325f, railSize, .03f);
                        Box(Ink, edge + Vector3.up * .69f, new Vector3(railSize.x + .035f, .08f, railSize.z + .035f));
                        Solid("Terrain boundary", edge + Vector3.up * 1.3f, new Vector3(railSize.x, 2.6f, railSize.z));
                        if ((x + row.Z) % 3 == 0)
                            Box(room == 2 ? Cyan : Gold, edge + Vector3.up * .738f,
                                alongX ? new Vector3(.45f,.016f,.07f) : new Vector3(.07f,.016f,.45f), .002f);
                    }
                    if (row.Bridge && x == 0 && row.Z % 2 == 0)
                        Box(Gold, point + new Vector3(-.5f,.014f,0), new Vector3(.09f,.025f,.7f), .005f);
                }
            }
        }

        private void Furnish(ProceduralDungeonLayout layout)
        {
            var z = room * DungeonLayout.RoomSpacing;
            foreach (var x in new[] { -9.6f, 9.6f }) foreach (var offset in new[] { -9.6f, 9.6f })
                Support(new Vector3(x, 0, z + offset), offset > 0 ? 2.4f : 1.5f, .95f);
            foreach (var x in new[] { -6.528f, 6.528f }) foreach (var offset in new[] { -9.6f, 9.6f })
            {
                var p = new Vector3(x, 0, z + offset);
                Solid("Lamp collision", p + Vector3.up * .5f, new Vector3(.78f,1,.78f));
                Box(Ink, p + Vector3.up * .5f, new Vector3(.76f,1,.76f), .04f);
                Box(room == 2 ? Cyan : Lamp, p + Vector3.up * .86f, new Vector3(.8f,.15f,.8f));
                Box(Steel, p + Vector3.up * 1.02f, new Vector3(.87f,.09f,.87f));
            }
            foreach (var point in new[] { new Vector2(-9.6f,-3.6f), new Vector2(9.6f,3.6f), new Vector2(-7.2f,9.6f) })
            {
                var p = new Vector3(point.x,.48f,z + point.y);
                Solid("Crate collision", p, new Vector3(1.44f,.96f,1.2f));
                Box(Steel, p, new Vector3(1.44f,.96f,1.2f), .07f);
                Box(Ink, p + Vector3.up * .51f, new Vector3(1.46f,.1f,1.22f));
                foreach (var side in new[] { -.48f,.48f }) Box(Stone, p + Vector3.right * side, new Vector3(.10f,1.05f,1.24f));
            }
            // Both ends have jambs so the gate cannot be bypassed at the bridge shoulders.
            foreach (var end in new[] { -12f, 12f })
            {
                foreach (var x in new[] { -3.36f, 3.36f }) Support(new Vector3(x, 0, z + end), 3, 1.02f);
                Box(Ink, new Vector3(0,3.15f,z + end), new Vector3(7.6f,.4f,.88f), .06f);
                Box(Stone, new Vector3(0,3.15f,z + end - .46f), new Vector3(5.8f,.25f,.045f));
                foreach (var x in new[] { -2.5f,2.5f }) Box(Cyan, new Vector3(x,3.16f,z + end - .49f), new Vector3(.27f,.12f,.04f));
                for (var i = -5; i <= 5; i++) Box(Gold, new Vector3(i * .44f,.018f,z + end + (end < 0 ? .75f : -.75f)), new Vector3(.18f,.024f,.5f), .004f);
            }
            for (var side = -1; side <= 1; side += 2)
            {
                var limits = layout.CameraLimits(room);
                var edge = side < 0 ? limits.x - 4.2f : limits.y + 4.2f;
                for (var i = 0; i < 3; i++)
                {
                    var p = new Vector3(edge + side * 2.1f, 0, z - 7 + i * 7);
                    var hash = ProceduralDungeonLayout.Hash(layout.Seed, room * 20 + side, i);
                    Box(Stone, p + Vector3.down * 1.1f, new Vector3(4.8f,.5f,5.8f), .09f);
                    if (room == 0)
                    {
                        var stacks = 1 + (int)(hash % 2);
                        for (var k = 0; k < stacks; k++)
                        {
                            var center = p + Vector3.up * (.12f + k * 1.15f);
                            Box(k == 0 ? Orange : Cargo, center, new Vector3(3,1.04f,4.9f), .07f);
                            for (var rib = -3; rib <= 3; rib++) Box(Ink, center + new Vector3(0,.54f,rib * .65f), new Vector3(3.05f,.09f,.08f));
                            Box(Trim, center + new Vector3(0,0,-2.46f), new Vector3(1.1f,.18f,.025f));
                        }
                    }
                    else if (room == 1)
                    {
                        foreach (var x in new[] { -.8f,.8f })
                        {
                            var center = p + new Vector3(x,1.15f,0);
                            Mesh(Steel).Cylinder(center, .7f, 3.6f);
                            foreach (var y in new[] { -.25f, .8f, 2.7f }) Mesh(Ink).Cylinder(p + new Vector3(x,y,0), .73f, .13f);
                            Box(Gold, p + new Vector3(x,2.97f,-.8f), new Vector3(.19f,.19f,1.65f));
                        }
                        Box(Stone, p + new Vector3(0,.42f,1.8f), new Vector3(2.8f,1.3f,.85f), .04f);
                    }
                    else
                    {
                        var height = 3.8f + (hash % 3) * .4f;
                        Box(Glass, p + Vector3.up * (height * .5f - .7f), new Vector3(2.7f,height,4), .2f);
                        foreach (var x in new[] { -.85f,.85f }) Box(Trim, p + new Vector3(x,1.3f,-2.04f), new Vector3(.11f,3.5f,.13f));
                        Box(Cyan, p + new Vector3(0,1.3f,-2.06f), new Vector3(.09f,2.7f,.03f), .005f);
                    }
                    Box(Glass, p + new Vector3(side * 3,-2,0), new Vector3(1.1f,9,1.2f), .07f);
                }
            }
            if (room != 2) return;
            var core = DungeonLayout.CorePosition;
            Solid("Core cache collision", core + Vector3.up * .65f, new Vector3(2.34f,1.3f,1.26f));
            Box(Vault, core + Vector3.up * .045f, new Vector3(4.8f,.09f,3.6f), .025f);
            Box(Ink, core + Vector3.up * .6f, new Vector3(2.2f,1,1.2f), .1f);
            Box(Steel, core + Vector3.up * 1.15f, new Vector3(2.34f,.3f,1.26f), .07f);
            foreach (var x in new[] { -.8f,.8f }) Box(Gold, core + new Vector3(x,.78f,0), new Vector3(.16f,1.05f,1.3f));
            Box(Cyan, core + new Vector3(0,.78f,-.66f), new Vector3(.3f,.3f,.04f));
        }

        private void Support(Vector3 point, float height, float width)
        {
            Solid("Pillar collision", point + Vector3.up * height / 2, new Vector3(width,height,width));
            Box(Ink, point + Vector3.up * height / 2, new Vector3(width,height,width), .07f);
            Box(Stone, point + Vector3.up * .14f, new Vector3(width + .08f,.28f,width + .08f), .035f);
            Box(Steel, point + Vector3.up * (height - .16f), new Vector3(width + .05f,.32f,width + .05f), .025f);
            Box(room == 2 ? Cyan : Gold, point + new Vector3(0,height * .62f,-width * .51f), new Vector3(.12f,height * .35f,.025f), .004f);
        }
    }
}

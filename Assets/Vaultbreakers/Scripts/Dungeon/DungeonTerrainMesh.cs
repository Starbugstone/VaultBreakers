using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vaultbreakers.Dungeon
{
    /// <summary>Small code-native mesh authoring helper, used only during terrain generation.</summary>
    internal sealed class DungeonTerrainMesh
    {
        private readonly List<Vector3> vertices = new(), normals = new();
        private readonly List<Vector2> uv = new();
        private readonly List<int> triangles = new();

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var first = vertices.Count;
            var normal = Vector3.Cross(b - a, c - a).normalized;
            foreach (var p in new[] { a, b, c, d })
            {
                vertices.Add(p); normals.Add(normal);
                uv.Add(Mathf.Abs(normal.y) > .5f ? new Vector2(p.x, p.z) * .5f :
                    Mathf.Abs(normal.x) > .5f ? new Vector2(p.z, p.y) * .5f : new Vector2(p.x, p.y) * .5f);
            }
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
        }

        // A bevelled top catches the existing key light without a separate bevel modifier.
        public void Box(Vector3 center, Vector3 size, float bevel = 0)
        {
            var h = size * .5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .8f);
            var low = new Vector3[4]; var rim = new Vector3[4]; var top = new Vector3[4];
            for (var i = 0; i < 4; i++)
            {
                var x = i < 2 ? -1 : 1; var z = i == 0 || i == 3 ? -1 : 1;
                low[i] = center + new Vector3(x * h.x, -h.y, z * h.z);
                rim[i] = center + new Vector3(x * h.x, h.y - bevel, z * h.z);
                top[i] = center + new Vector3(x * (h.x - bevel), h.y, z * (h.z - bevel));
            }
            Quad(top[0], top[1], top[2], top[3]);
            Quad(low[3], low[2], low[1], low[0]);
            for (var i = 0; i < 4; i++)
            {
                var j = (i + 1) % 4;
                Quad(low[i], low[j], rim[j], rim[i]);
                if (bevel > 0) Quad(rim[i], rim[j], top[j], top[i]);
            }
        }

        public void Cylinder(Vector3 center, float radius, float height)
        {
            for (var i = 0; i < 16; i++)
            {
                var a = i * Mathf.PI / 8; var b = (i + 1) * Mathf.PI / 8;
                var p = center + new Vector3(Mathf.Cos(a) * radius, -height / 2, Mathf.Sin(a) * radius);
                var q = center + new Vector3(Mathf.Cos(b) * radius, -height / 2, Mathf.Sin(b) * radius);
                var up = Vector3.up * height;
                Quad(q, p, p + up, q + up);
                Quad(center + up / 2, q + up, p + up, center + up / 2);
                Quad(center - up / 2, p, q, center - up / 2);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.UploadMeshData(false);
            return mesh;
        }
    }
}

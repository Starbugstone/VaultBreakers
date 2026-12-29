using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vaultbreakers.Dungeon
{
    /// <summary>Versioned, integer-only layout rules. No scene state or global random state.</summary>
    public sealed class ProceduralDungeonLayout
    {
        public const int Version = 1;
        public const int RoomCount = 3;
        public const float CellSize = DungeonLayout.ArtScale;
        public const int RoomStride = 28;
        public const int CoreHalfCells = 10;
        public readonly struct Row
        {
            public readonly int Z, MinX, MaxX, Room;
            public readonly bool Bridge;
            public Row(int z, int minX, int maxX, int room, bool bridge)
            { Z = z; MinX = minX; MaxX = maxX; Room = room; Bridge = bridge; }
        }

        private readonly List<Row> rows = new();
        private readonly HashSet<Vector2Int> cells = new();
        private readonly int[] west = new int[RoomCount], east = new int[RoomCount];
        public int Seed { get; }
        public IReadOnlyList<Row> Rows => rows;
        public int CellCount => cells.Count;

        public ProceduralDungeonLayout(int seed)
        {
            Seed = seed;
            for (var room = 0; room < RoomCount; room++)
            {
                west[room] = 1 + (int)(Hash(seed, room, 0) % 4);
                east[room] = 1 + (int)(Hash(seed, room, 1) % 4);
                for (var z = -CoreHalfCells; z < CoreHalfCells; z++)
                {
                    var taper = Math.Min(z + CoreHalfCells, CoreHalfCells - 1 - z);
                    AddRow(new Row(room * RoomStride + z,
                        -CoreHalfCells - Math.Min(west[room], taper),
                        CoreHalfCells + Math.Min(east[room], taper), room, false));
                }
                if (room == RoomCount - 1) continue;
                var width = 3 + (int)(Hash(seed, room, 2) % 3);
                for (var z = 10; z < 18; z++)
                {
                    var half = Math.Min(width, 3 + Math.Min(z - 10, 17 - z));
                    AddRow(new Row(room * RoomStride + z, -half, half, room, true));
                }
            }
        }

        private void AddRow(Row row)
        {
            rows.Add(row);
            for (var x = row.MinX; x < row.MaxX; x++) cells.Add(new Vector2Int(x, row.Z));
        }

        public bool Contains(int x, int z) => cells.Contains(new Vector2Int(x, z));
        public bool Contains(Vector3 point) => Contains(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize));
        public static Vector3 CellCenter(int x, int z) => new((x + .5f) * CellSize, 0, (z + .5f) * CellSize);

        public Vector2 CameraLimits(int room)
        {
            room = Mathf.Clamp(room, 0, RoomCount - 1);
            return new Vector2(-(CoreHalfCells + west[room]) * CellSize + 4.2f,
                (CoreHalfCells + east[room]) * CellSize - 4.2f);
        }

        public Vector3 ClampPickup(Vector3 point, int room)
        {
            room = Mathf.Clamp(room, 0, RoomCount - 1);
            var origin = room * RoomStride * CellSize;
            point.z = Mathf.Clamp(point.z, origin - 11.2f, origin + 11.2f);
            var rowIndex = Mathf.FloorToInt(point.z / CellSize);
            // Keep a full metre of clearance, also accounting for the neighbouring tapered row.
            var min = int.MinValue; var max = int.MaxValue;
            for (var i = rowIndex - 1; i <= rowIndex + 1; i++)
            {
                var index = i + CoreHalfCells;
                if (index < 0 || index >= rows.Count) continue;
                var row = rows[index];
                if (row.Bridge || row.Room != room) continue;
                min = Math.Max(min, row.MinX); max = Math.Min(max, row.MaxX);
            }
            point.x = Mathf.Clamp(point.x, min * CellSize + 1, max * CellSize - 1);
            return point;
        }

        public static int NextSeed(int seed) => unchecked((int)((uint)seed * 1664525u + 1013904223u));

        public static uint Hash(int seed, int x, int z)
        {
            unchecked
            {
                var value = (uint)seed ^ (uint)x * 0x9e3779b9u ^ (uint)z * 0x85ebca6bu;
                value ^= value >> 16; value *= 0x7feb352du;
                value ^= value >> 15; value *= 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }

        public static bool TryReadSeed(string[] args, out int seed)
        {
            seed = 0;
            var index = Array.IndexOf(args, "--terrain-seed");
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1],
                System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out seed);
        }
    }
}

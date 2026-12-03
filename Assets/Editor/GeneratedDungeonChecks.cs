#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GeneratedDungeonChecks
{
    [MenuItem("Dungeon/Check Generated Dungeons")]
    public static void Run()
    {
        int checkedCount = 0;
        for (int count = 2; count <= 12; count++)
        for (int seed = -10; seed < 10; seed++)
        {
            var a = ProceduralDungeon.Create(seed, count);
            var b = ProceduralDungeon.Create(seed, count);
            var grid = a.Room.Grid;
            Require(grid.Width == 12 && grid.Height == count * 9 + 1, "Dimensions");
            Require(a.Areas.Count == count && a.Encounter.Enemies.Count == count, "Roster");
            Require(a.Player.Grid == grid, "Player placement");
            int doors = 0;
            foreach (WallProp prop in grid.WallObjects)
            {
                var door = prop as Door;
                if (door == null) continue;
                doors++;
                Require(!door.IsOpen && grid.IsBlocked(door.XPos, door.YPos), "Closed door");
                Require(door.TryOpen(), "Open door");
            }
            Require(doors == count - 1, "Door count");
            var visited = new HashSet<(int, int)>();
            var queue = new Queue<(int, int)>();
            queue.Enqueue((a.Player.XPos, a.Player.YPos));
            visited.Add((a.Player.XPos, a.Player.YPos));
            int[] dx = {1,-1,0,0}, dy = {0,0,1,-1};
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int x = p.Item1 + dx[i], y = p.Item2 + dy[i];
                    if (grid.IsBlocked(x,y) || grid.GetOccupant(x,y) is PropObject || !visited.Add((x,y))) continue;
                    queue.Enqueue((x,y));
                }
            }
            foreach (var area in a.Areas)
                Require(visited.Contains((4,area.MinY + 1)), "Chamber reachable");
            for (int i = 0; i < count; i++)
            {
                var e = a.Encounter.Enemies[i];
                var other = b.Encounter.Enemies[i];
                Require(e.XPos == other.XPos && e.YPos == other.YPos && e.AttackRange == other.AttackRange, "Seed reproducibility");
            }
            checkedCount++;
        }
        Debug.Log("Generated dungeon checks passed: " + checkedCount);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Generated dungeon check failed: " + message);
    }
}
#endif

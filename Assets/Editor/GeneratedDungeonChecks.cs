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
            var layout = new DungeonLayout(seed, count);
            Require(grid.Width == layout.Width && grid.Height == layout.Height, "Dimensions");
            for (int i = 0; i < count; i++)
            {
                Require(a.Areas[i].MinY == layout.Chambers[i].Bottom + 1, "Area bottom");
                Require(a.Areas[i].MaxY == layout.Chambers[i].Top - 1, "Area top");
            }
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


    [MenuItem("Dungeon/Check Branching Dungeons")]
    public static void RunBranching()
    {
        int checkedCount = 0;
        for (int count=2;count<=12;count++)
        for (int seed=-10;seed<10;seed++)
        {
            var setup=TestRoomSetup.CreateBranching(seed,count);
            var grid=setup.Room.Grid;
            Require(setup.Areas.Count==count && setup.Encounter.Enemies.Count==count,"Branch roster");
            int doors=0;
            foreach(var fixture in grid.WallObjects)
            {
                var door=fixture as Door;
                if(door==null) continue;
                Require(door.TryOpen(),"Branch door opens");
                doors++;
            }
            Require(doors==count-1,"Branch tree door count");
            var visited=new HashSet<(int,int)>();
            var queue=new Queue<(int,int)>();
            var start=(setup.Player.XPos,setup.Player.YPos);
            visited.Add(start); queue.Enqueue(start);
            int[] dx={1,-1,0,0},dy={0,0,1,-1};
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                for(int d=0;d<4;d++)
                {
                    int x=p.Item1+dx[d],y=p.Item2+dy[d];
                    if(grid.IsBlocked(x,y)||grid.GetOccupant(x,y) is PropObject||!visited.Add((x,y))) continue;
                    queue.Enqueue((x,y));
                }
            }
            foreach(var area in setup.Areas)
                Require(visited.Contains((area.MinX+3,area.MinY+3)),"Branch chamber reachable");
            var other=new BranchingDungeonLayout(seed,count);
            var layout=new BranchingDungeonLayout(seed,count);
            for(int i=0;i<count;i++)
                Require(layout.Chambers[i].X==other.Chambers[i].X && layout.Chambers[i].Y==other.Chambers[i].Y && layout.Chambers[i].Parent==other.Chambers[i].Parent,"Branch seed reproducibility");
            checkedCount++;
        }
        Debug.Log("Branching dungeon checks passed: "+checkedCount);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Generated dungeon check failed: " + message);
    }
}
#endif

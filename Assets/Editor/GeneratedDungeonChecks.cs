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
            try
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
                var closedReachable = ReachableCells(a);
                Require(!closedReachable.Contains((a.ExitX,a.ExitY)), "Closed linear doors isolate exit");
                int doors = 0;
                foreach (WallProp prop in grid.WallObjects)
                {
                    var door = prop as Door;
                    if (door == null) continue;
                    doors++;
                    Require(!door.IsOpen && grid.IsBlocked(door.XPos, door.YPos), "Closed door");
                    Require(door.TryOpen(), "Open door");
                    Require(door.IsOpen && !grid.IsBlocked(door.XPos,door.YPos), "Open linear door clears anchor");
                }
                Require(doors == count - 1, "Door count");
                var visited = ReachableCells(a);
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
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Linear generation failed: seed={seed}, rooms={count}", ex);
            }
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
            try
            {
                var setup=TestRoomSetup.CreateBranching(seed,count);
                var grid=setup.Room.Grid;
                Require(setup.Areas.Count==count && setup.Encounter.Enemies.Count==count,"Branch roster");
                var closedReachable = ReachableCells(setup);
                Require(!closedReachable.Contains((setup.ExitX,setup.ExitY)), "Closed branching doors isolate exit");
                int doors=0;
                foreach(var fixture in grid.WallObjects)
                {
                    var door=fixture as Door;
                    if(door==null) continue;
                    Require(!door.IsOpen && grid.IsBlocked(door.XPos,door.YPos), "Closed branch door blocks anchor");
                    Require(door.TryOpen(),"Branch door opens");
                    Require(door.IsOpen && !grid.IsBlocked(door.XPos,door.YPos), "Open branch door clears anchor");
                    doors++;
                }
                Require(doors==count-1,"Branch tree door count");
                var visited = ReachableCells(setup);
                foreach(var area in setup.Areas)
                    Require(visited.Contains((area.MinX+3,area.MinY+3)),"Branch chamber reachable");
                var other=new BranchingDungeonLayout(seed,count);
                var layout=new BranchingDungeonLayout(seed,count);
                var unique = new HashSet<(int,int)>();
                for(int i=0;i<count;i++)
                {
                    var chamber = layout.Chambers[i];
                    Require(unique.Add((chamber.X,chamber.Y)), "Unique chamber coordinates");
                    Require(i==0 ? chamber.Parent==-1 : chamber.Parent>=0 && chamber.Parent<i, "Parent precedes child");
                    if(i>0)
                    {
                        var parent=layout.Chambers[chamber.Parent];
                        Require(Math.Abs(chamber.X-parent.X)+Math.Abs(chamber.Y-parent.Y)==1,"Cardinal parent adjacency");
                    }
                }
                for(int i=0;i<count;i++)
                    Require(layout.Chambers[i].X==other.Chambers[i].X && layout.Chambers[i].Y==other.Chambers[i].Y && layout.Chambers[i].Parent==other.Chambers[i].Parent,"Branch seed reproducibility");
                checkedCount++;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Branching generation failed: seed={seed}, rooms={count}", ex);
            }
        }
        Debug.Log("Branching dungeon checks passed: "+checkedCount);
    }

    [MenuItem("Dungeon/Check Floor Transfer")]
    public static void RunTransfer()
    {
        var a=TestRoomSetup.CreateBranching(1).Player;
        var b=TestRoomSetup.CreateBranching(2).Player;
        var weapon=new Weapon("test.weapon","Test blade",6,2);
        var armor=new Armor("test.armor","Test armor",2);
        var potion=new Consumable("test.potion","Test potion",8,2);
        Require(a.Inventory.TryAddRange(new InventoryItem[]{weapon,armor,potion}),"Initial inventory");
        Require(a.EquipWeapon(weapon)&&a.EquipArmor(armor),"Initial equipment");
        a.TakeDamage(10);
        int health=a.CurrentHealth;
        var tooSmall = new Player("Small",0,0,30,5,inventoryCapacity:1);
        bool rejected = false;
        try { tooSmall.CarryProgressFrom(a); }
        catch (InvalidOperationException) { rejected = true; }
        Require(rejected && a.Inventory.Items.Count == 3 && tooSmall.Inventory.Items.Count == 0,
            "Rejected transfer preserves inventory");
        Require(a.EquippedWeapon == weapon && a.EquippedArmor == armor && a.CurrentHealth == health,
            "Rejected transfer preserves equipment and health");
        b.CarryProgressFrom(a);
        Require(b.CurrentHealth==health,"Carry health");
        Require(b.EquippedWeapon==weapon && b.EquippedArmor==armor,"Carry equipment");
        Require(a.Inventory.Items.Count==0 && b.Inventory.Items.Count==3,"Unique ownership");
        Require(b.Inventory.Contains(potion),"Carry consumable");
        Debug.Log("Floor transfer checks passed.");
    }

    [MenuItem("Dungeon/Check Advanced Floors")]
    public static void RunAdvanced()
    {
        int checkedCount = 0;
        foreach(int floor in new[]{1,5,10,31})
        for(int count=2;count<=12;count++)
        for(int seed=-10;seed<10;seed++)
        foreach(bool branching in new[]{false,true})
        {
            try
            {
            var setup=branching?TestRoomSetup.CreateBranching(seed,count,floor):TestRoomSetup.CreateGenerated(seed,count,floor);
            var grid=setup.Room.Grid;
            Require(!grid.IsBlocked(setup.ExitX,setup.ExitY)&&grid.GetOccupant(setup.ExitX,setup.ExitY)==null,"Free exit");
            Require(!setup.CanDescend,"Uncleared exit");
            var boss=setup.Encounter.Enemies[count-1];
            Require(boss.FootprintWidth==(floor%5==0?2:1),"Guardian footprint");
            Require(boss.Grid==grid,"Guardian placement");
            Require(setup.Areas[count-1].Contains(boss),"Guardian in final area");
            var finalArea = setup.Areas[count-1];
            Require(boss.XPos >= finalArea.MinX && (long)boss.XPos + boss.FootprintWidth - 1 <= finalArea.MaxX && boss.YPos >= finalArea.MinY && (long)boss.YPos + boss.FootprintHeight - 1 <= finalArea.MaxY, "Entire guardian footprint in final area");
            Require(boss.FootprintHeight == (floor%5==0?2:1), "Guardian height");
            foreach(var enemy in setup.Encounter.Enemies)
            {
                Require(enemy.Grid == grid, "Enemy mounted");
                for(int x=enemy.XPos;x<enemy.XPos+enemy.FootprintWidth;x++)
                for(int y=enemy.YPos;y<enemy.YPos+enemy.FootprintHeight;y++)
                    Require(!grid.IsBlocked(x,y) && grid.GetOccupant(x,y)==enemy,"Enemy footprint occupancy");
            }
            foreach(var fixture in grid.WallObjects)
                if(fixture is Door door) Require(door.TryOpen(),"Advanced door opens");
            var visited = ReachableCells(setup);
            Require(visited.Contains((setup.ExitX,setup.ExitY)),"Exit reachable after combat");
            foreach (var area in setup.Areas)
            {
                bool reachable = false;
                foreach (var cell in visited)
                    if (cell.Item1 >= area.MinX && cell.Item1 <= area.MaxX && cell.Item2 >= area.MinY && cell.Item2 <= area.MaxY) { reachable = true; break; }
                Require(reachable, "Every advanced chamber reachable");
            }
            checkedCount++;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Advanced generation failed: seed={seed}, rooms={count}, floor={floor}, branching={branching}", ex);
            }
        }
        Debug.Log("Advanced floor checks passed: " + checkedCount);
    }

    [MenuItem("Dungeon/Check Partial Loot")]
    public static void RunPartialLoot()
    {
        var grid=new RoomGrid(5,5);
        var player=new Player("Test",1,1,30,5,inventoryCapacity:1);
        var first=new Weapon("test.a","A",4,1);
        var second=new Armor("test.b","B",1);
        var chest=new Chest("Test chest",2,1,new InventoryItem[]{first,second});
        Require(grid.TryAdd(player)&&grid.TryAdd(chest),"Placement");
        string message;
        Require(chest.TryInteract(player,out message)&&chest.RemainingItems==1,"Partial loot");
        Require(!chest.TryInteract(player,out message)&&chest.RemainingItems==1,"Full inventory");
        Require(player.Inventory.TryRemove(first),"Free slot");
        Require(chest.TryInteract(player,out message)&&chest.RemainingItems==0&&player.Inventory.Contains(second),"Remaining loot");
        Debug.Log("Partial loot checks passed.");
    }

    [MenuItem("Dungeon/Check Starter Supplies")]
    public static void RunStarterSupplies()
    {
        foreach (bool branching in new[]{false,true})
        {
            var setup = branching ? TestRoomSetup.CreateBranching(0,2) : TestRoomSetup.CreateGenerated(0,2);
            var player = setup.Player;
            var chest = setup.Chest;
            Require(chest.RemainingItems == 4, "Four starter supplies");
            Require(setup.Room.Grid.TryMove(player, chest.XPos+1, chest.YPos), "Approach starter chest");
            Require(setup.Room.Grid.AreAdjacent(player,chest), "Starter chest adjacency");
            string message;
            Require(chest.TryInteract(player,out message), "Collect starter supplies");
            int melee=0, ranged=0, armor=0, healing=0;
            foreach (var item in player.Inventory.Items)
            {
                if (item is Weapon weapon) { if (weapon.IsRanged) ranged++; else melee++; }
                else if (item is Armor) armor++;
                else if (item is Consumable) healing++;
            }
            Require(melee==1 && ranged==1 && armor==1 && healing==1, "Starter loadout parity");
        }
        Debug.Log("Starter supply checks passed.");
    }

    [MenuItem("Dungeon/Run All Generation Checks")]
    public static void RunAll()
    {
        Run();
        RunBranching();
        RunAdvanced();
        RunTransfer();
        RunPartialLoot();
        RunStarterSupplies();
        Debug.Log("All generation and progression checks passed.");
    }

    // Invoke with -batchmode -nographics -executeMethod GeneratedDungeonChecks.RunBatch.
    // Explicit exit codes make this suitable for unattended local validation.
    public static void RunBatch()
    {
        try
        {
            RunAll();
            Debug.Log("DUNGEON_VALIDATION_PASS");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            Debug.LogError("DUNGEON_VALIDATION_FAIL");
            EditorApplication.Exit(1);
        }
    }

    // Structural reachability ignores enemies (combat can remove them), but not props.
    private static HashSet<(int,int)> ReachableCells(TestRoomSetup setup)
    {
        var grid = setup.Room.Grid;
        var visited = new HashSet<(int,int)>();
        var queue = new Queue<(int,int)>();
        var start = (setup.Player.XPos, setup.Player.YPos);
        Require(!grid.IsBlocked(start.Item1,start.Item2), "Traversal starts on open tile");
        visited.Add(start);
        queue.Enqueue(start);
        int[] dx = {1,-1,0,0}, dy = {0,0,1,-1};
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            for (int d=0;d<4;d++)
            {
                int x=p.Item1+dx[d], y=p.Item2+dy[d];
                if (grid.IsBlocked(x,y) || grid.GetOccupant(x,y) is PropObject || !visited.Add((x,y))) continue;
                queue.Enqueue((x,y));
            }
        }
        return visited;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Generated dungeon check failed: " + message);
    }
}
#endif

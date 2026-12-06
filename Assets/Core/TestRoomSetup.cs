using System;
using System.Collections.Generic;

// Shared by the playable scene and integration checks: one authored test layout.
public class TestRoomSetup
{
    public int ExitX { get; private set; }
    public int ExitY { get; private set; }
    public bool CanDescend { get { return Encounter != null && Encounter.IsOver && Player.IsAlive && Player.XPos == ExitX && Player.YPos == ExitY; } }
    public Room Room { get; private set; }
    public Player Player { get; private set; }
    public Enemy Enemy { get; private set; }
    public Door Door { get; private set; }
    public WallProp Bookcase { get; private set; }
    public GridEncounter Encounter { get; private set; }
    public Chest Chest { get; private set; }
    public Chest SecondChest { get; private set; }
    public Enemy SecondEnemy { get; private set; }
    public bool Connected { get; private set; }
    private readonly List<DungeonArea> areas = new List<DungeonArea>();
    public IReadOnlyList<DungeonArea> Areas { get { return areas.AsReadOnly(); } }
    private readonly List<WallProp> lamps = new List<WallProp>();
    public IReadOnlyList<WallProp> Lamps { get { return lamps; } }

    private TestRoomSetup() { }

    public static TestRoomSetup Create(bool largeEnemy = false, bool rangedEnemy = false, bool connected = false)
    {
        TestRoomSetup setup = new TestRoomSetup();
        setup.Connected = connected;
        setup.Room = new Room(1, 12, connected ? 19 : 10);
        RoomGrid grid = setup.Room.Grid;
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
                grid.TrySetBlocked(x, y, x == 0 || y == 0 || x == grid.Width - 1 || y == grid.Height - 1);
        if (connected)
            for (int x = 1; x < grid.Width - 1; x++) grid.TrySetBlocked(x, 9, true);

        setup.Player = new Player("Hero", 4, 3, 30, 5);
        setup.Enemy = new Enemy(rangedEnemy ? "Skeletal archer" : largeEnemy ? "Large skeletal sentinel" : "Bone-club skeleton", 7, 6,
            largeEnemy ? 25 : 10, 3, largeEnemy ? 2 : 1, largeEnemy ? 2 : 1, largeEnemy ? 2 : 0, rangedEnemy ? 5 : 1);
        setup.Door = new Door("North door", 5, 9, WallFacing.North, connected ? 2 : 1);
        setup.Bookcase = new WallProp("Bookcase", 2, 9, WallFacing.North, true,
            "A faded note describes a sealed chamber.", 2, 1);

        if (!grid.TryAdd(setup.Player)) throw new InvalidOperationException("Test-room player placement failed.");
        setup.Room.AddNPC(setup.Enemy);
        setup.Chest = new Chest("Supply chest", 2, 2, new InventoryItem[] {
            new Weapon("weapon.copper_blade", "Copper-edged blade", 6, 2),
            new Weapon("weapon.shortbow", "Copper shortbow", 4, 1, 5),
            new Armor("armor.iron_vest", "Iron vest", 2),
            new Consumable("consumable.healing_draught", "Healing draught", 8, 2)
        });
        setup.Room.AddProp(setup.Chest);
        setup.Room.AddProp(new BlockingProp("Storage crate", 6, 3));
        setup.Room.AddProp(new BlockingProp("Storage crate", 8, 4));
        if (!grid.TryMount(setup.Door) || !grid.TryMount(setup.Bookcase))
            throw new InvalidOperationException("Test-room wall fixture placement failed.");
        setup.lamps.Add(new WallProp("Violet lamp", 0, 3, WallFacing.West));
        setup.lamps.Add(new WallProp("Violet lamp", 11, 6, WallFacing.East));
        setup.lamps.Add(new WallProp("Violet lamp", 8, 9, WallFacing.North));
        setup.lamps.Add(new WallProp("Violet lamp", 3, 0, WallFacing.South));
        foreach (WallProp lamp in setup.lamps)
            if (!grid.TryMount(lamp)) throw new InvalidOperationException("Test-room lamp placement failed.");
        var firstArea = new DungeonArea(1, 1, 8, true);
        firstArea.AddEnemy(setup.Enemy);
        setup.areas.Add(firstArea);
        var roster = new List<Enemy> { setup.Enemy };
        if (connected)
        {
            var secondArea = new DungeonArea(2, 10, 17);
            setup.SecondEnemy = new Enemy("Chamber archer", 7, 15, 14, 3, attackRange: 5);
            setup.Room.AddNPC(setup.SecondEnemy);
            secondArea.AddEnemy(setup.SecondEnemy);
            setup.areas.Add(secondArea);
            roster.Add(setup.SecondEnemy);
            setup.SecondChest = new Chest("Chamber chest", 2, 14, new InventoryItem[] {
                new Consumable("consumable.chamber_draught", "Chamber draught", 12, 2)
            });
            setup.Room.AddProp(setup.SecondChest);
            setup.Room.AddProp(new BlockingProp("Chamber crate", 5, 13));
            setup.Room.AddProp(new BlockingProp("Chamber crate", 8, 12));
            var lamp = new WallProp("Chamber lamp", 8, 18, WallFacing.North);
            if (!grid.TryMount(lamp)) throw new InvalidOperationException("Chamber lamp placement failed.");
            setup.lamps.Add(lamp);
        }
        setup.Encounter = new GridEncounter(grid, setup.Player, roster, enemy => {
            foreach (DungeonArea area in setup.areas) area.Observe(setup.Player);
            foreach (DungeonArea area in setup.areas)
                if (area.Owns(enemy)) return area.Awakened;
            return false;
        });
        return setup;
    }

    private static Enemy GenerateEnemy(Random random, int x, int y, int index, int floor, bool final)
    {
        int tier = Math.Min(30, Math.Max(0,floor-1));
        int attack = 3 + Math.Min(10,tier);
        if (final && floor % 5 == 0)
            return new Enemy("Skeletal guardian",x,y,35+index*2+tier*2,attack+2,2,2,2);
        bool ranged = random.Next(2)==0;
        return new Enemy(ranged?"Skeletal archer":"Bone-club skeleton",x,y,10+index*2+tier*2,attack,attackRange:ranged?5:1);
    }

    private static InventoryItem GenerateReward(Random random, int floor)
    {
        int tier = Math.Min(10, Math.Max(0, floor - 1));
        switch(random.Next(4))
        {
            case 0: return new Weapon("weapon.generated_blade", "Tempered blade", 6+tier, 2);
            case 1: return new Armor("armor.generated_vest", "Reinforced vest", 2+tier/2);
            case 2: return new Weapon("weapon.generated_bow", "Tempered bow", 4+tier, 1, 5);
            default: return new Consumable("consumable.generated_draught", "Greater draught", 12+tier, 2);
        }
    }

    public static TestRoomSetup CreateGenerated(int seed, int roomCount, int floor = 1)
    {
        if (roomCount < 2 || roomCount > 12) throw new ArgumentOutOfRangeException(nameof(roomCount));
        var random = new Random(seed);
        var layout = new DungeonLayout(seed, roomCount);
        var setup = new TestRoomSetup();
        setup.Connected = true;
        setup.Room = new Room(1, layout.Width, layout.Height);
        var grid = setup.Room.Grid;
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
                grid.TrySetBlocked(x, y, x == 0 || x == grid.Width - 1 || y == 0 || y == grid.Height - 1);
        foreach (var chamber in layout.Chambers)
            for (int x = 1; x < grid.Width - 1; x++) grid.TrySetBlocked(x, chamber.Top, true);
        setup.Player = new Player("Hero", 4, 2, 30, 5);
        if (!grid.TryAdd(setup.Player)) throw new InvalidOperationException("Player placement failed.");
        var roster = new List<Enemy>();
        for (int i = 0; i < roomCount; i++)
        {
            var chamber = layout.Chambers[i];
            int bottom = chamber.Bottom;
            if(i==roomCount-1) { setup.ExitX=4; setup.ExitY=bottom+4; }
            var area = new DungeonArea(i + 1, bottom + 1, chamber.Top - 1, i == 0);
            setup.areas.Add(area);
            var enemy = GenerateEnemy(random, random.Next(6, 10), bottom + 5, i, floor, i == roomCount-1);
            setup.Room.AddNPC(enemy);
            roster.Add(enemy);
            area.AddEnemy(enemy);
            if (i == 0) setup.Enemy = enemy;
            if (i == 1) setup.SecondEnemy = enemy;
            var loot = new List<InventoryItem>();
            if (i == 0)
            {
                loot.Add(new Weapon("weapon.copper_blade", "Copper-edged blade", 6, 2));
                loot.Add(new Weapon("weapon.shortbow", "Copper shortbow", 4, 1, 5));
                loot.Add(new Armor("armor.iron_vest", "Iron vest", 2));
            }
            loot.Add(i == 0 ? (InventoryItem)new Consumable("consumable.healing_draught", "Healing draught", 8, 2) : GenerateReward(random, floor));
            var chest = new Chest("Supply chest " + (i + 1), 2, bottom + 2, loot);
            setup.Room.AddProp(chest);
            if (i == 0) setup.Chest = chest;
            if (i == 1) setup.SecondChest = chest;
            setup.Room.AddProp(new BlockingProp("Storage crate", random.Next(7, 10), bottom + 3));
            var lamp = new WallProp("Violet lamp", 0, bottom + 4, WallFacing.West);
            if (!grid.TryMount(lamp)) throw new InvalidOperationException("Lamp placement failed.");
            setup.lamps.Add(lamp);
            if (i < roomCount - 1)
            {
                var door = new Door("Door " + (i + 1), chamber.DoorX, chamber.Top, WallFacing.North, 2);
                if (!grid.TryMount(door)) throw new InvalidOperationException("Door placement failed.");
                if (i == 0) setup.Door = door;
            }
        }
        setup.Encounter = new GridEncounter(grid, setup.Player, roster, enemy => {
            foreach (DungeonArea area in setup.areas) area.Observe(setup.Player);
            foreach (DungeonArea area in setup.areas)
                if (area.Owns(enemy)) return area.Awakened;
            return false;
        });
        return setup;
    }

    public static TestRoomSetup CreateBranching(int seed, int count = 4, int floor = 1)
    {
        var layout = new BranchingDungeonLayout(seed, count);
        var random = new Random(seed);
        int minX = 0, minY = 0, maxX = 0, maxY = 0;
        foreach (var c in layout.Chambers)
        {
            minX = Math.Min(minX,c.X); minY = Math.Min(minY,c.Y);
            maxX = Math.Max(maxX,c.X); maxY = Math.Max(maxY,c.Y);
        }
        const int stride = 9;
        var setup = new TestRoomSetup();
        setup.Connected = true;
        setup.Room = new Room(1,(maxX-minX+1)*stride+1,(maxY-minY+1)*stride+1);
        var grid = setup.Room.Grid;
        for (int x=0;x<grid.Width;x++)
            for (int y=0;y<grid.Height;y++) grid.TrySetBlocked(x,y,true);
        foreach (var c in layout.Chambers)
        {
            int x=(c.X-minX)*stride, y=(c.Y-minY)*stride;
            for(int dx=1;dx<stride;dx++)
                for(int dy=1;dy<stride;dy++) grid.TrySetBlocked(x+dx,y+dy,false);
        }
        var root=layout.Chambers[0];
        setup.Player=new Player("Hero",(root.X-minX)*stride+4,(root.Y-minY)*stride+2,30,5);
        if(!grid.TryAdd(setup.Player)) throw new InvalidOperationException("Player placement failed.");
        var roster=new List<Enemy>();
        for(int i=0;i<count;i++)
        {
            var c=layout.Chambers[i];
            int x=(c.X-minX)*stride,y=(c.Y-minY)*stride;
            if(i==count-1) { setup.ExitX=x+4; setup.ExitY=y+4; }
            var area=new DungeonArea(i+1,x+1,x+8,y+1,y+8,i==0);
            setup.areas.Add(area);
            var enemy=GenerateEnemy(random,x+random.Next(5,8),y+6,i,floor,i==count-1);
            setup.Room.AddNPC(enemy); roster.Add(enemy); area.AddEnemy(enemy);
            if(i==0) setup.Enemy=enemy;
            if(i==1) setup.SecondEnemy=enemy;
            var loot=new List<InventoryItem>();
            if(i==0) { loot.Add(new Weapon("weapon.copper_blade","Copper-edged blade",6,2)); loot.Add(new Weapon("weapon.shortbow","Copper shortbow",4,1,5)); loot.Add(new Armor("armor.iron_vest","Iron vest",2)); }
            loot.Add(i == 0 ? (InventoryItem)new Consumable("consumable.healing_draught","Healing draught",8,2) : GenerateReward(random, floor));
            var chest=new Chest("Supply chest "+(i+1),x+2,y+2,loot);
            setup.Room.AddProp(chest);
            if(i==0) setup.Chest=chest;
            if(i==1) setup.SecondChest=chest;
            setup.Room.AddProp(new BlockingProp("Storage crate",x+7,y+3));
            var lamp=new WallProp("Violet lamp",x,y+2,WallFacing.West);
            if(!grid.TryMount(lamp)) throw new InvalidOperationException("Lamp placement failed.");
            setup.lamps.Add(lamp);
            if(c.Parent>=0)
            {
                var p=layout.Chambers[c.Parent];
                bool horizontal=c.X!=p.X;
                int doorX=horizontal?Math.Max(x,(p.X-minX)*stride):x+4;
                int doorY=horizontal?y+4:Math.Max(y,(p.Y-minY)*stride);
                var door=new Door("Door "+i,doorX,doorY,horizontal?WallFacing.East:WallFacing.North,horizontal?1:2,horizontal?2:1);
                if(!grid.TryMount(door)) throw new InvalidOperationException("Door placement failed.");
                if(i==1) setup.Door=door;
            }
        }
        setup.Encounter=new GridEncounter(grid,setup.Player,roster,enemy=>{
            foreach(var area in setup.areas) area.Observe(setup.Player);
            foreach(var area in setup.areas) if(area.Owns(enemy)) return area.Awakened;
            return false;
        });
        return setup;
    }
}

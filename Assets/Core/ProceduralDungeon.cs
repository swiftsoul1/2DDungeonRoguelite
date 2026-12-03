using System;
using System.Collections.Generic;

// Layout data is independent of Unity and of live entities.
public sealed class ChamberLayout
{
    public int Bottom { get; private set; }
    public int Top { get; private set; }
    public int DoorX { get; private set; }
    public ChamberLayout(int bottom, int top, int doorX)
    {
        Bottom = bottom; Top = top; DoorX = doorX;
    }
}

public sealed class DungeonLayout
{
    public int Width { get { return 12; } }
    public int Height { get; private set; }
    public IReadOnlyList<ChamberLayout> Chambers { get; private set; }
    public DungeonLayout(int seed, int roomCount)
    {
        if (roomCount < 2 || roomCount > 12) throw new ArgumentOutOfRangeException(nameof(roomCount));
        var random = new Random(seed);
        var chambers = new List<ChamberLayout>();
        int bottom = 0;
        for (int i = 0; i < roomCount; i++)
        {
            int top = bottom + random.Next(9, 13);
            chambers.Add(new ChamberLayout(bottom, top, i == roomCount - 1 ? -1 : random.Next(3, 8)));
            bottom = top;
        }
        Height = bottom + 1;
        Chambers = chambers.AsReadOnly();
    }
}

public static class ProceduralDungeon
{
    public static TestRoomSetup Create(int seed, int roomCount = 4)
    {
        return TestRoomSetup.CreateGenerated(seed, roomCount);
    }
}

 // A connected tree of rectangular chambers on a coarse lattice.
public sealed class BranchingDungeonLayout
{
    public sealed class Chamber
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public int Parent { get; private set; }
        public Chamber(int x, int y, int parent) { X = x; Y = y; Parent = parent; }
    }
    public IReadOnlyList<Chamber> Chambers { get; private set; }
    public BranchingDungeonLayout(int seed, int count)
    {
        if (count < 2 || count > 12) throw new ArgumentOutOfRangeException(nameof(count));
        var random = new Random(seed);
        var rooms = new List<Chamber> { new Chamber(0, 0, -1) };
        var occupied = new HashSet<(int,int)> { (0,0) };
        int[] dx = {1,-1,0,0}, dy = {0,0,1,-1};
        while (rooms.Count < count)
        {
            var candidates = new List<Chamber>();
            for (int i = 0; i < rooms.Count; i++)
                for (int d = 0; d < 4; d++)
                {
                    int x = rooms[i].X + dx[d], y = rooms[i].Y + dy[d];
                    if (!occupied.Contains((x,y))) candidates.Add(new Chamber(x,y,i));
                }
            var next = candidates[random.Next(candidates.Count)];
            occupied.Add((next.X,next.Y));
            rooms.Add(next);
        }
        Chambers = rooms.AsReadOnly();
    }
}

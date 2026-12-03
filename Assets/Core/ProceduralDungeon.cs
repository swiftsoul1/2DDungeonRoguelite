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

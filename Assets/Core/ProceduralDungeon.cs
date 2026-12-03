using System;
using System.Collections.Generic;

// Seeded vertical dungeon prototype. Keeps the existing shared-grid combat model.
public static class ProceduralDungeon
{
    public static TestRoomSetup Create(int seed, int roomCount = 4)
    {
        if (roomCount < 2 || roomCount > 12) throw new ArgumentOutOfRangeException(nameof(roomCount));
        return TestRoomSetup.CreateGenerated(seed, roomCount);
    }
}

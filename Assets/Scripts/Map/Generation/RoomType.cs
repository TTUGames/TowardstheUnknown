public enum RoomType
{
    COMBAT,
    SPAWN,
    TREASURE,
    ANTECHAMBER,
    BOSS,
    UNDEFINED, 
    EMPTY
}

public static class RoomTypes
{
    /// <summary>
    /// The antechamber and the boss room are Drareg's garden: its ambience, its weather, its grading and its name
    /// </summary>
    public static bool IsGarden(this RoomType type) => type is RoomType.ANTECHAMBER or RoomType.BOSS;
}

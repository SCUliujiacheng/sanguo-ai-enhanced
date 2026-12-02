public static class CompensationEquipment
{
    public const int FirstId = 31;
    public const int Count = 10;

    // Two rewards for each existing equipment type. IDs are persisted in saves.
    private static readonly string[] names = {
        "守令简", "兵法简书", "道家书", "星占图", "行军方书",
        "汉军铁甲", "铁长刀", "铁长矛", "凉州战马", "辽西白马"
    };

    public static string GetName(int id)
    {
        return id >= FirstId && id < FirstId + Count ? names[id - FirstId] : string.Empty;
    }

    public static void Initialize(EquipmentInfo[] table)
    {
        SetPair(table, 31, 0, 6, 9);
        SetPair(table, 33, 1, 7, 10);
        SetPair(table, 35, 2, 7, 10);
        SetPair(table, 37, 3, 4, 8);
        SetPair(table, 39, 4, 1, 2);
    }

    private static void SetPair(EquipmentInfo[] table, int first, int type, int lesser, int greater)
    {
        for (int id = first; id < first + 2 && id < table.Length; id++)
        {
            table[id].type = type;
            table[id].data = id == first ? lesser : greater;
        }
    }

    // Zero uses the default horse. The two new mounts share shipped horse models.
    public static int GetHorseModel(int id)
    {
        if (id >= 27 && id <= 30) return id - 26;
        if (id == 39) return 4;
        if (id == 40) return 1;
        return 0;
    }
}

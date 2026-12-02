using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Xml;

public static class CompensationEquipment
{
    public const int FirstId = 31;
    public const int Count = 10;
    public const int ReplicaStart = FirstId + Count;

    // Two rewards for each existing equipment type. IDs are persisted in saves.
    private static readonly string[] names = {
        "守令简", "兵法简书", "道家书", "星占图", "行军方书",
        "汉军铁甲", "铁长刀", "铁长矛", "凉州战马", "辽西白马"
    };

    // Eight original names per effect family. A second run of eight uses a
    // different regional inscription, independent of the item's current owner.
    private static readonly string[] replicaNames = {
        "守城要术", "行阵图记", "军令简", "平乱策", "守关图", "兵阵书", "武备录", "行军记",
        "三星图", "太一书", "四时图", "星占简", "周天书", "日行记", "日月图", "天文录",
        "太平方", "行军简", "金创方", "军中方", "护心甲", "铁胄", "玄铁甲", "武卫甲",
        "雁羽刀", "青云剑", "双刃矛", "玄铁戟", "金环刀", "白虹剑", "飞星锤", "铁牙枪",
        "雁行", "青云", "玄兔", "飞沙", "流火", "赤电", "白鹭", "凌波"
    };

    private static readonly string[] regions = { "", "汝南", "上庸", "辽西", "北地", "武威", "武都", "汉阳" };

    public static string GetName(int id)
    {
        if (id < ReplicaStart)
            return id >= FirstId ? names[id - FirstId] : string.Empty;
        Informations world = Informations.Instance;
        int profile = GetProfile(world, id);
        if (profile < 0) return string.Empty;
        int kind = world.GetEquipmentInfo(profile).type;
        int ordinal = world.compensationNameOrdinals[id - ReplicaStart];
        string name = regions[(ordinal / 8) % regions.Length] + replicaNames[kind * 8 + ordinal % 8];
        int series = ordinal / (8 * regions.Length);
        return series == 0 ? name : name + (series + 1).ToString(CultureInfo.InvariantCulture);
    }

    // Profiles always refer directly to a shipped or fixed ID, even when an
    // edited save duplicates an earlier replacement. Item encoding uses 16 bits.
    public static int GetProfile(Informations world, int id)
    {
        if (id < ReplicaStart) return id;
        int index = id - ReplicaStart;
        return world.compensationProfiles != null && index < world.compensationProfiles.Count
            ? world.compensationProfiles[index] : -1;
    }

    public static int CreateReplica(Informations world, int originalId, string holder)
    {
        int profile = GetProfile(world, originalId);
        EquipmentInfo effect = world.GetEquipmentInfo(profile);
        if (effect == null) throw new ArgumentOutOfRangeException("originalId");
        if (world.compensationProfiles == null)
        {
            world.compensationProfiles = new List<int>();
            world.compensationNameOrdinals = new List<int>();
            world.compensationNameCounts = new int[5];
        }
        int id = ReplicaStart + world.compensationProfiles.Count;
        if (id > ushort.MaxValue) throw new InvalidOperationException("Equipment inventory ID space exhausted.");
        world.compensationProfiles.Add(profile);
        world.compensationNameOrdinals.Add(world.compensationNameCounts[effect.type]++);
        world.ConfigureEquipmentCatalog();
        return id;
    }

    public static void Reset(Informations world)
    {
        world.compensationProfiles = null;
        world.compensationNameOrdinals = null;
        world.compensationNameCounts = null;
        world.ConfigureEquipmentCatalog();
    }

    public static void Save(XmlElement mod)
    {
        List<int> profiles = Informations.Instance.compensationProfiles;
        if (profiles == null || profiles.Count == 0)
        {
            mod.RemoveAttribute("CompensationProfiles");
            return;
        }
        StringBuilder data = new StringBuilder();
        for (int i = 0; i < profiles.Count; i++)
        {
            if (i > 0) data.Append(',');
            data.Append(profiles[i].ToString(CultureInfo.InvariantCulture));
        }
        mod.SetAttribute("CompensationProfiles", data.ToString());
    }

    public static void Restore(XmlElement mod)
    {
        Informations world = Informations.Instance;
        string data = mod == null ? string.Empty : mod.GetAttribute("CompensationProfiles");
        if (data.Length == 0) { Reset(world); return; }
        string[] entries = data.Split(',');
        if (entries.Length > ushort.MaxValue - ReplicaStart + 1)
            throw new FormatException("Too many equipment profiles in save.");
        int[] profiles = new int[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            if (!int.TryParse(entries[i], NumberStyles.None, CultureInfo.InvariantCulture, out profiles[i])
                || profiles[i] < 0 || profiles[i] >= ReplicaStart)
                throw new FormatException("Invalid equipment profile in save.");
        }
        Reset(world);
        for (int i = 0; i < profiles.Length; i++) CreateReplica(world, profiles[i], null);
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
        if (id >= ReplicaStart) id = GetProfile(Informations.Instance, id);
        if (id >= 27 && id <= 30) return id - 26;
        if (id == 39) return 4;
        if (id == 40) return 1;
        return 0;
    }
}

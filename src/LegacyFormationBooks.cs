using System;
using System.Xml;

// A legacy edition has its own item identity and title, but teaches exactly
// one of the game's seven formations. Search only awards the original books.
public static class LegacyFormationBooks
{
    private const int FormationCount = 7;
    private static readonly int[] issued = new int[FormationCount];
    private static readonly string[] titles = {
        "布阵图", "操兵录", "行军策", "列阵记", "战法集", "进退法", "校兵录", "兵势"
    };

    public static int Create(int formationBit)
    {
        int index = 0;
        while (index < FormationCount && (1 << index) != formationBit) index++;
        if (index == FormationCount) throw new ArgumentException("Unknown formation.");
        int identity = issued[index] * FormationCount + index;
        if (identity > 65535) throw new InvalidOperationException("Formation book identities exhausted.");
        issued[index]++;
        return (4 << 16) | identity;
    }

    public static int GetFormation(int packed)
    {
        int id = packed & 65535;
        if ((packed >> 16) == 4) return 1 << (id % FormationCount);
        if ((packed >> 16) == 3 && id > 0 && id < (1 << FormationCount) && (id & (id - 1)) == 0)
            return id;
        return 0;
    }

    public static string GetName(int packed)
    {
        int formation = GetFormation(packed);
        if (formation == 0) return string.Empty;
        string name = ZhongWen.Instance.GetFormationName(formation);
        if ((packed >> 16) == 3) return name + ZhongWen.Instance.zhishu;
        int serial = (packed & 65535) / FormationCount;
        string title = name.Substring(0, name.Length - 2) + titles[serial % titles.Length];
        int sequel = serial / titles.Length;
        return sequel == 0 ? title : title + "续" + sequel;
    }

    public static bool Learn(GeneralInfo general, int packed)
    {
        int bit = GetFormation(packed);
        if (bit == 0 || (general.formation & bit) != 0) return false;
        general.formation |= bit;
        return true;
    }

    public static void Observe(int packed)
    {
        if ((packed >> 16) != 4) return;
        int id = packed & 65535, index = id % FormationCount;
        issued[index] = Math.Max(issued[index], id / FormationCount + 1);
    }

    public static void Restore(XmlElement mod)
    {
        Array.Clear(issued, 0, issued.Length);
        if (mod == null || !mod.HasAttribute("LegacyBookSeries")) return;
        string[] counts = mod.GetAttribute("LegacyBookSeries").Split(',');
        for (int i = 0; i < Math.Min(counts.Length, FormationCount); i++)
        {
            int n;
            if (int.TryParse(counts[i], out n) && n >= 0 && n <= (65535 - i) / FormationCount + 1)
                issued[i] = n;
        }
    }

    public static void Save(XmlElement mod)
    {
        string[] counts = new string[FormationCount];
        for (int i = 0; i < counts.Length; i++) counts[i] = issued[i].ToString();
        mod.SetAttribute("LegacyBookSeries", string.Join(",", counts));
    }
}

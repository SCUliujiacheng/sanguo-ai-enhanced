using System;
using System.Globalization;
using System.Xml;

public static class CampaignDifficulty
{
    // The menu displays the change from normal; saves store the actual rate.
    public const int MinPercent = 0;
    public const int NormalPercent = 100;
    public const int MaxPercent = 400;
    private static int aiPercent = NormalPercent;

    public static void Set(int percent)
    {
        aiPercent = Math.Max(MinPercent, Math.Min(MaxPercent, percent));
    }

    public static int PercentFor(int kingId)
    {
        if (aiPercent == NormalPercent || kingId == Controller.kingIndex || kingId < 0 || kingId >= Informations.Instance.kingNum)
            return NormalPercent;
        return aiPercent;
    }

    public static void Save(XmlElement mod)
    {
        mod.SetAttribute("Difficulty", aiPercent.ToString(CultureInfo.InvariantCulture));
    }

    public static void Restore(XmlElement mod)
    {
        string level = mod == null ? string.Empty : mod.GetAttribute("Difficulty");
        int rate;
        if (int.TryParse(level, NumberStyles.None, CultureInfo.InvariantCulture, out rate) &&
            rate >= MinPercent && rate <= MaxPercent)
        {
            Set(rate);
            return;
        }
        Set(level == "easy" ? 80 : level == "hard" ? 120 : NormalPercent);
    }
}

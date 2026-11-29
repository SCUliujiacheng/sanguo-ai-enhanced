using UnityEngine;

public static class OfficerRoleLabel
{
    public static void Set(exSpriteFont font, int generalIndex, bool commander)
    {
        font.anchor = exPlane.Anchor.MidLeft;
        font.scale = new Vector2(0.9f, 1f);
        font.text = Describe(generalIndex, commander);
    }

    public static string Describe(int generalIndex, bool commander)
    {
        GeneralInfo officer = Informations.Instance.GetGeneralInfo(generalIndex);
        ZhongWen labels = ZhongWen.Instance;
        string name = labels.GetGeneralName(generalIndex);
        // In the game's font two spaces occupy the width of one Chinese glyph.
        name += new string(' ', System.Math.Max(0, 4 - name.Length) * 2);
        int bonus = OfficerRoleRules.BonusPercent(commander ? officer.strength : officer.intellect);
        string effect;
        switch (bonus)
        {
            case 5: effect = "加半成"; break;
            case 10: effect = "加一成"; break;
            case 15: effect = "加一成半"; break;
            case 20: effect = "加二成"; break;
            default: effect = "无加成"; break;
        }
        int troops = officer.soldierCur + officer.knightCur;
        return name + " 级" + officer.level.ToString().PadLeft(2) +
            " 武" + officer.strength.ToString().PadLeft(3) +
            " 智" + officer.intellect.ToString().PadLeft(3) +
            " " + labels.GetArmsName(officer.armsCur) + troops.ToString().PadLeft(3) + labels.ren +
            (commander ? " 行军" : " 年入") + effect;
    }
}

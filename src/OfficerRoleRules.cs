using System.Collections.Generic;

public static class OfficerRoleRules
{
    public static int BonusPercent(int attribute)
    {
        if (attribute < 70) return 0;
        if (attribute >= 100) return 20;
        return (attribute / 10 - 6) * 5;
    }

    private static GeneralInfo Appointee(int king, List<int> roster, int officer)
    {
        Informations world = Informations.Instance;
        if (king < 0 || king >= world.kingNum || roster == null || !roster.Contains(officer))
            return null;
        GeneralInfo general = world.GetGeneralInfo(officer);
        return general != null && general.king == king && general.prisonerIdx == -1 ? general : null;
    }

    public static float MarchSpeed(float baseSpeed, ArmyInfo army)
    {
        if (army == null) return baseSpeed;
        GeneralInfo commander = Appointee(army.king, army.generals, army.commander);
        if (commander == null || commander.city >= 0) return baseSpeed;
        return baseSpeed * (100 + BonusPercent(commander.strength)) / 100f;
    }

    public static int TaxBonus(CityInfo city)
    {
        GeneralInfo governor = Appointee(city.king, city.generals, city.prefect);
        if (governor == null || Informations.Instance.GetCityInfo(governor.city) != city) return 0;
        return BonusPercent(governor.intellect);
    }

    public static int ChooseCommander(ArmyInfo army)
    {
        if (army.generals == null || army.generals.Count == 0) return -1;
        Informations world = Informations.Instance;
        KingInfo faction = world.GetKingInfo(army.king);
        int ruler = faction == null ? -1 : faction.generalIdx;
        int presentRuler = -1;
        int best = -1;
        int bestStrength = -1;
        for (int i = 0; i < army.generals.Count; i++)
        {
            int officer = army.generals[i];
            GeneralInfo general = world.GetGeneralInfo(officer);
            if (general == null || general.king != army.king || general.prisonerIdx != -1) continue;
            if (officer == army.commander) return officer;
            if (officer == ruler) presentRuler = officer;
            if (general.strength > bestStrength)
            {
                best = officer;
                bestStrength = general.strength;
            }
        }
        return presentRuler >= 0 ? presentRuler : best;
    }
}

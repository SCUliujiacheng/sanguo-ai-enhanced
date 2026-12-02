using System.Collections.Generic;

public static class OfficerRoleRules
{
    public static int BonusPercent(int attribute)
    {
        if (attribute < 70) return 0;
        if (attribute >= 100) return 20;
        return (attribute / 10 - 6) * 5;
    }

    // A city and an army may both temporarily reference the same officer during
    // a transfer. Check their current posting as well as their roster membership.
    private static int BestOfficer(int king, List<int> roster, int incumbent, CityInfo city)
    {
        Informations world = Informations.Instance;
        if (roster == null || king < 0 || king > world.kingNum) return -1;
        int rulerId = GetFreeRuler(world, king);
        int best = -1;
        int bestStat = int.MinValue;
        foreach (int id in roster)
        {
            GeneralInfo officer = world.GetGeneralInfo(id);
            if (officer == null || officer.king != king || officer.prisonerIdx != -1) continue;
            if (city == null ? officer.city != -1 : world.GetCityInfo(officer.city) != city) continue;
            if (id == rulerId) return id;
            int stat = city == null ? officer.strength : officer.intellect;
            if (best < 0 || stat > bestStat ||
                (stat == bestStat && (id == incumbent || (best != incumbent && id < best))))
            {
                best = id;
                bestStat = stat;
            }
        }
        return best;
    }

    public static int ChooseCommander(ArmyInfo army)
    {
        if (army == null) return -1;
        int officer = BestOfficer(army.king, army.generals, army.commander, null);
        army.commanderSlot = officer < 0 ? -1 : army.generals.IndexOf(officer);
        return officer;
    }

    public static int ChoosePrefect(CityInfo city)
    {
        return city == null ? -1 : BestOfficer(city.king, city.generals, city.prefect, city);
    }

    private static int GetFreeRuler(Informations world, int faction)
    {
        if (faction < 0 || faction >= world.kingNum) return -1;
        KingInfo kingdom = world.GetKingInfo(faction);
        if (kingdom == null || kingdom.active == 0) return -1;
        GeneralInfo ruler = world.GetGeneralInfo(kingdom.generalIdx);
        return ruler != null && ruler.king == faction && ruler.prisonerIdx == -1 ? kingdom.generalIdx : -1;
    }

    public static int GetAiRuler(int faction)
    {
        return faction == Controller.kingIndex ? -1 : GetBattleRuler(faction);
    }

    public static int GetBattleRuler(int faction)
    {
        return GetFreeRuler(Informations.Instance, faction);
    }

    public static int GetRulerSeatIndex(Informations world, int faction, out int rulerId)
    {
        rulerId = GetFreeRuler(world, faction);
        if (rulerId < 0) return -1;
        GeneralInfo ruler = world.GetGeneralInfo(rulerId);
        CityInfo city = world.GetCityInfo(ruler.city);
        if (city == null || city.king != faction || city.generals == null || !city.generals.Contains(rulerId))
            return -1;
        return ruler.city;
    }

    public static void AssignRulerRole(Informations world, int faction)
    {
        int rulerId;
        int seat = GetRulerSeatIndex(world, faction, out rulerId);
        if (seat >= 0)
        {
            world.GetCityInfo(seat).prefect = rulerId;
            return;
        }
        if (rulerId < 0 || world.GetGeneralInfo(rulerId).city != -1) return;
        foreach (ArmyInfo army in world.armys)
        {
            if (army == null || army.king != faction || army.generals == null) continue;
            int slot = army.generals.IndexOf(rulerId);
            if (slot < 0) continue;
            army.commander = rulerId;
            army.commanderSlot = slot;
            return;
        }
    }

    public static void RestoreRulerRoles(Informations world)
    {
        for (int faction = 0; faction < world.kingNum; faction++)
            AssignRulerRole(world, faction);
    }

    public static void InitializeOpening(Informations world)
    {
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city != null) city.prefect = ChoosePrefect(city);
        }
    }

    public static float MarchSpeed(float baseSpeed, ArmyInfo army)
    {
        Informations world = Informations.Instance;
        if (army == null || army.king < 0 || army.king >= world.kingNum) return baseSpeed;
        if (army.commander < 0 || army.generals == null || army.generals.Count == 0 || army.commanderSlot < 0)
            return baseSpeed;
        // A restored army starts with slot zero. Resolve its saved ID once without electing anyone.
        if (army.commanderSlot >= army.generals.Count || army.generals[army.commanderSlot] != army.commander)
        {
            army.commanderSlot = army.generals.IndexOf(army.commander);
            if (army.commanderSlot < 0) return baseSpeed;
        }
        GeneralInfo commander = world.GetGeneralInfo(army.commander);
        if (commander == null || commander.king != army.king || commander.prisonerIdx != -1 || commander.city != -1)
            return baseSpeed;
        return baseSpeed * (100 + BonusPercent(commander.strength)) / 100f;
    }

    public static int TaxBonus(CityInfo city)
    {
        Informations world = Informations.Instance;
        if (city == null || city.king < 0 || city.king >= world.kingNum) return 0;
        if (city.prefect < 0 || city.generals == null || !city.generals.Contains(city.prefect)) return 0;
        GeneralInfo governor = world.GetGeneralInfo(city.prefect);
        if (governor == null || governor.king != city.king || governor.prisonerIdx != -1 || world.GetCityInfo(governor.city) != city)
            return 0;
        return BonusPercent(governor.intellect);
    }
}

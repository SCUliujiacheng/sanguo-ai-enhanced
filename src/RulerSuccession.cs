using System;
using System.Collections.Generic;

public static class RulerSuccession
{
    private static Informations noticeWorld;
    private static readonly List<KeyValuePair<int, int>> notices = new List<KeyValuePair<int, int>>();

    // Called only after the battle's captures, ownership and retreat rosters are settled.
    public static void Resolve(int faction, int roll, FlagsController flags)
    {
        Informations world = Informations.Instance;
        if (faction < 0 || faction >= world.kingNum) return;
        KingInfo kingdom = world.GetKingInfo(faction);
        if (kingdom == null || kingdom.active == 0) return;
        int captured = kingdom.generalIdx;
        GeneralInfo ruler = world.GetGeneralInfo(captured);
        if (ruler == null || ruler.king != faction || ruler.prisonerIdx < 0 || ruler.prisonerIdx == faction) return;

        bool elect = (roll >= 0 && roll < 65) || HasSixOrdinaryCities(world, faction);
        int successor = elect ? FindSuccessor(world, faction, captured) : -1;
        if (successor < 0)
        {
            Disband(world, faction, flags);
            return;
        }
        kingdom.generalIdx = successor;
        OfficerRoleRules.AssignRulerRole(world, faction);
        if (!object.ReferenceEquals(noticeWorld, world)) ResetNotices();
        noticeWorld = world;
        notices.Add(new KeyValuePair<int, int>(captured, successor));
    }

    private static bool HasSixOrdinaryCities(Informations world, int faction)
    {
        int cities = 0;
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city != null && city.king == faction && !GateMapRules.IsGate(i))
            {
                cities++;
                if (cities == 6) return true;
            }
        }
        return false;
    }

    private static int FindSuccessor(Informations world, int faction, int captured)
    {
        int best = -1;
        int bestScore = int.MinValue;
        bool retainsCity = false;
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city == null || city.king != faction) continue;
            retainsCity = true;
            Consider(world, city.generals, faction, captured, i, ref best, ref bestScore);
        }
        if (!retainsCity) return -1;
        foreach (ArmyInfo army in world.armys)
            if (army.king == faction)
                Consider(world, army.generals, faction, captured, -1, ref best, ref bestScore);
        return best;
    }

    private static void Consider(Informations world, List<int> stationed, int faction, int captured,
                                 int city, ref int best, ref int bestScore)
    {
        foreach (int id in stationed)
        {
            GeneralInfo general = world.GetGeneralInfo(id);
            if (id == captured || general == null || general.king != faction ||
                general.prisonerIdx >= 0 || general.city != city) continue;
            int score = general.loyalty + Math.Max(general.intellect, general.strength) + general.level * 2;
            if (score > bestScore || (score == bestScore && id < best))
            {
                bestScore = score;
                best = id;
            }
        }
    }

    private static void Disband(Informations world, int faction, FlagsController flags)
    {
        int outlaws = world.kingNum;
        KingInfo bandits = world.GetKingInfo(outlaws);
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo officer = world.GetGeneralInfo(i);
            if (officer.prisonerIdx == faction) officer.prisonerIdx = outlaws;
            if (officer.king != faction) continue;
            officer.king = outlaws;
            if (officer.prisonerIdx < 0 && !bandits.generals.Contains(i)) bandits.generals.Add(i);
        }
        bool liveMap = !object.ReferenceEquals(flags, null);
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city.king != faction) continue;
            city.king = outlaws;
            if (!bandits.cities.Contains(i)) bandits.cities.Add(i);
            if (liveMap) flags.SetFlag(i);
        }
        foreach (ArmyInfo army in world.armys)
        {
            if (army.king != faction) continue;
            army.king = outlaws;
            if (liveMap && !object.ReferenceEquals(army.armyCtrl, null)) army.armyCtrl.SetArmyKingFlag();
        }
        KingInfo fallen = world.GetKingInfo(faction);
        fallen.generals.Clear();
        fallen.cities.Clear();
        fallen.active = 0;
    }

    public static void ResetNotices()
    {
        notices.Clear();
        noticeWorld = null;
    }

    public static bool TakeNotice(out int predecessor, out int successor)
    {
        predecessor = successor = -1;
        if (!object.ReferenceEquals(Informations.Instance, noticeWorld) || notices.Count == 0) return false;
        KeyValuePair<int, int> notice = notices[0];
        notices.RemoveAt(0);
        predecessor = notice.Key;
        successor = notice.Value;
        return true;
    }
}

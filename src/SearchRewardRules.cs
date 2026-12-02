using System;
using System.Collections.Generic;
using System.Xml;
using Random = UnityEngine.Random;

public static class SearchRewardRules
{
    public const int SealSearchPercent = 8;
    public const int Recruit = 1;
    public const int Equipment = 2;
    public const int Seal = 3;
    public const int FormationBook = 4;
    public const int Money = 5;
    public const int SearchableEquipmentCount = 31;

    private static int foundEquipment;
    private static int foundFormationBooks;
    private static int foundCompensation;

    public static void Restore(XmlElement mod)
    {
        LegacyFormationBooks.Restore(mod);
        foundEquipment = ReadMask(mod, "FoundEquipment");
        foundFormationBooks = ReadMask(mod, "FoundFormationBooks");
        foundCompensation = ReadMask(mod, "FoundCompensation");
        MarkWorldHoldings();
    }

    public static void Save(XmlElement mod)
    {
        MarkWorldHoldings();
        LegacyFormationBooks.Save(mod);
        mod.SetAttribute("FoundEquipment", foundEquipment.ToString());
        mod.SetAttribute("FoundFormationBooks", foundFormationBooks.ToString());
        mod.SetAttribute("FoundCompensation", foundCompensation.ToString());
    }

    public static void RestoreSave(XmlElement mod)
    {
        Restore(mod);
        TreasureMigration.Reconcile(Informations.Instance, ref foundCompensation);
    }

    private static int ReadMask(XmlElement mod, string attribute)
    {
        int mask;
        return mod != null && int.TryParse(mod.GetAttribute(attribute), out mask) && mask >= 0 ? mask : 0;
    }

    private static void MarkWorldHoldings()
    {
        Informations world = Informations.Instance;
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo general = world.GetGeneralInfo(i);
            if (general != null) MarkEquipment(general.equipment);
        }
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city == null || city.objects == null) continue;
            foreach (int item in city.objects) MarkItem(item);
        }
    }

    private static void MarkItem(int item)
    {
        int type = item >> 16, id = item & 0xffff;
        if (type == 1) MarkEquipment(id);
        if (type == 3) foundFormationBooks |= id;
        if (type == 4) LegacyFormationBooks.Observe(item);
    }

    private static void MarkEquipment(int id)
    {
        if (id < 0 || id >= Informations.Instance.equipmentNum) return;
        if (id < SearchableEquipmentCount) foundEquipment |= 1 << id;
        else if (id < CompensationEquipment.ReplicaStart) foundCompensation |= 1 << (id - SearchableEquipmentCount);
    }

    public static int GetSearchOutcome(int roll)
    {
        roll = Math.Max(0, Math.Min(99, roll));
        if (roll < 20) return Money;
        if (roll < 40) return Recruit;
        if (roll < 60) return Equipment;
        if (roll < 60 + SealSearchPercent) return Seal;
        if (roll < 80) return Money;
        return FormationBook;
    }

    // The CPU's city-needs decision has already handled recruitment.
    public static int GetComputerItemOutcome(int roll)
    {
        int outcome = GetSearchOutcome(roll);
        return outcome == Recruit ? Money : outcome;
    }

    private static int ChooseTreasure(bool equipment)
    {
        int seen = equipment ? foundEquipment : foundFormationBooks;
        int count = equipment ? Math.Min(SearchableEquipmentCount, Informations.Instance.equipmentNum) : Informations.Instance.formationNum;
        List<int> choices = new List<int>(count);
        for (int i = 0; i < count; i++)
        {
            int bit = 1 << i;
            if ((seen & bit) == 0) choices.Add(equipment ? 65536 + i : 196608 + bit);
        }
        return choices.Count == 0 ? 0 : choices[Random.Range(0, choices.Count)];
    }

    // Returns a packed inventory item, or zero for a cash reward. Gold is
    // the actual amount credited, including the city's treasury limit.
    public static int AwardSupplies(int cityIndex, int outcome, out int gold)
    {
        CityInfo city = Informations.Instance.GetCityInfo(cityIndex);
        gold = 0;
        if (city == null || city.king < 0 || city.king >= Informations.Instance.kingNum) return 0;
        int item = 0;
        if (city.objects.Count < 50)
        {
            if (outcome == Equipment || outcome == FormationBook)
            {
                // This also detects possessions added by the game's save editor.
                MarkWorldHoldings();
                bool equipment = outcome == Equipment;
                item = ChooseTreasure(equipment);
                if (item == 0) item = ChooseTreasure(!equipment);
            }
            else if (outcome == Seal)
            {
                int arms = ChooseSeal(cityIndex, Random.Range(0, 6));
                if (arms != 0) item = 131072 + arms;
            }
        }
        if (item != 0)
        {
            city.objects.Add(item);
            MarkItem(item);
            return item;
        }
        gold = (int)Math.Min(Random.Range(100, 301), Math.Max(0L, (long)CampaignEconomy.CityMoneyCap - city.money));
        city.money += gold;
        return 0;
    }

    public static int GetMissingLearners(int king, int arms)
    {
        Informations info = Informations.Instance;
        if (king < 0 || king >= info.kingNum) return 0;
        int count = 0;
        for (int i = 0; i < info.generalNum; i++)
        {
            GeneralInfo general = info.GetGeneralInfo(i);
            if (general == null || general.king != king || general.prisonerIdx != -1) continue;
            int known = TroopRules.NormalizeArms(general.arms | general.armsCur);
            if ((known & arms) == 0) count++;
        }
        return count;
    }

    public static int GetFactionSealStock(int king, int arms)
    {
        Informations info = Informations.Instance;
        int count = 0;
        for (int i = 0; i < info.cityNum; i++)
        {
            CityInfo city = info.GetCityInfo(i);
            if (city == null || city.king != king || city.objects == null) continue;
            for (int j = 0; j < city.objects.Count; j++)
            {
                int item = city.objects[j];
                if ((item >> 16) == 2 && (TroopRules.NormalizeItem(item) & 0xffff) == arms) count++;
            }
        }
        return count;
    }

    public static int GetReserveLimit(int missingLearners)
    {
        return missingLearners <= 0 ? 0 : Math.Min(3, (missingLearners + 5) / 6);
    }

    public static int ChooseSeal(int cityIndex, int choice)
    {
        Informations info = Informations.Instance;
        if (cityIndex < 0 || cityIndex >= info.cityNum) return 0;
        CityInfo city = info.GetCityInfo(cityIndex);
        if (city == null || city.king < 0 || city.king >= info.kingNum || city.objects == null || city.objects.Count >= 50) return 0;
        // Iterate two times instead of allocating arrays in this frequent path.
        int candidates = 0;
        for (int i = 0; i < 3; i++)
        {
            int arms = TroopRules.GetRecruitableArms(i);
            if (GetFactionSealStock(city.king, arms) < GetReserveLimit(GetMissingLearners(city.king, arms))) candidates++;
        }
        if (candidates == 0) return 0;
        int selected = Math.Max(0, choice) % candidates;
        for (int i = 0; i < 3; i++)
        {
            int arms = TroopRules.GetRecruitableArms(i);
            if (GetFactionSealStock(city.king, arms) >= GetReserveLimit(GetMissingLearners(city.king, arms))) continue;
            if (selected-- == 0) return arms;
        }
        return 0;
    }
}

using System;
using System.Xml;

public static class TreasureMigration
{
    public const int CashPerCopy = 200;
    private static bool paymentsPending;

    // Documented associations take precedence only when that officer already
    // holds a copy. The remaining ties follow familiar starting equipment.
    private static int PreferredHolder(int id)
    {
        switch (id)
        {
            case 1: return 98;  // Cao Cao's military writings
            case 13: return 40; // Dian Wei's paired halberds
            case 28: return 28; // Lü Bu's Red Hare
            case 2: return 145;
            case 7: return 210;
            case 8: return 164;
            case 9: return 28;
            case 10: return 89;
            case 11: return 98;
            case 12: return 231;
            case 14: return 63;
            case 15: return 59;
            case 16: return 13;
            case 17: return 134;
            case 18: return 37;
            case 19: return 52;
            case 20: return 112;
            case 24: return 14;
            default: return -1;
        }
    }

    private static int HolderRank(int item, int officer, GeneralInfo general)
    {
        if (PreferredHolder(item) == officer) return 0;
        return general.king >= 0 || general.prisonerIdx >= 0 ? 1 : 2;
    }

    // Types 0/1 benefit skill use, 2/4 benefit survival. Match the effect
    // before comparing bonus magnitude, then prefer an unassigned generic item.
    private static int EffectDistance(int from, int to)
    {
        if (from == to) return 0;
        if ((from <= 1 && to <= 1) || (from == 2 && to == 4) || (from == 4 && to == 2)) return 1;
        if ((from == 3 && to == 2) || (from == 2 && to == 3)) return 2;
        return 3;
    }

    private static int Replacement(Informations world, int type, int power, ref int found, ref int extra)
    {
        const int first = SearchRewardRules.SearchableEquipmentCount;
        int best = -1, bestScore = int.MaxValue;
        for (int id = 0; id < world.equipmentNum; id++)
        {
            int bit = 1 << (id < first ? id : id - first);
            if (((id < first ? found : extra) & bit) != 0 || id == 1 || id == 13 || id == 28) continue;
            EquipmentInfo data = world.GetEquipmentInfo(id);
            int score = 1000 * EffectDistance(type, data.type) + 2 * Math.Abs(power - data.data);
            // Among pieces with the same effect, reserve familiar fictional
            // signatures until the ordinary and compensation gear is exhausted.
            if (PreferredHolder(id) >= 0) score += 100;
            if (id < first) score++; // Prefer a compensation piece on an exact tie.
            if (score >= bestScore) continue;
            bestScore = score;
            best = id;
        }
        if (best >= first) extra |= 1 << (best - first);
        else if (best >= 0) found |= 1 << best;
        return best;
    }

    private static int NewBook(Informations world, int known, ref int books)
    {
        for (int i = 0; i < world.formationNum; i++)
        {
            int bit = 1 << i;
            if (((books | known) & bit) != 0) continue;
            books |= bit;
            return bit;
        }
        return 0;
    }

    private static int Stat(int value, int delta, int maximum)
    {
        return Math.Max(0, Math.Min(maximum, value + delta));
    }

    private static void SwapEquipment(Informations world, GeneralInfo g, int item)
    {
        EquipmentInfo before = world.GetEquipmentInfo(g.equipment);
        EquipmentInfo after = item >= 0 ? world.GetEquipmentInfo(item) : null;
        for (int type = 0; type < 4; type++)
        {
            int delta = (after != null && after.type == type ? after.data : 0) - (before.type == type ? before.data : 0);
            if (delta == 0) continue;
            switch (type)
            {
                case 0: g.intellect = Stat(g.intellect, delta, 999); break;
                case 1:
                    g.manaMax = Stat(g.manaMax, delta, 999);
                    g.manaCur = Stat(g.manaCur, delta, g.manaMax);
                    break;
                case 2:
                    bool alive = g.healthCur > 0;
                    g.healthMax = Math.Max(1, Stat(g.healthMax, delta, 999));
                    g.healthCur = alive ? Math.Max(1, Stat(g.healthCur, delta, g.healthMax)) : 0;
                    break;
                case 3: g.strength = Stat(g.strength, delta, 999); break;
            }
        }
        g.equipment = item;
    }

    public static void Reconcile(Informations world, ref int found, ref int books, ref int extra)
    {
        int[] keepers = new int[world.equipmentNum];
        for (int i = 0; i < keepers.Length; i++) keepers[i] = -1;
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo g = world.GetGeneralInfo(i);
            if (g == null || g.equipment < 0 || g.equipment >= keepers.Length) continue;
            int id = g.equipment, keeper = keepers[id];
            if (keeper < 0 || HolderRank(id, i, g) < HolderRank(id, keeper, world.GetGeneralInfo(keeper)))
                keepers[id] = i;
        }
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo g = world.GetGeneralInfo(i);
            if (g == null || g.equipment < 0 || g.equipment >= keepers.Length || keepers[g.equipment] == i) continue;
            EquipmentInfo old = world.GetEquipmentInfo(g.equipment);
            int replacement = Replacement(world, old.type, old.data, ref found, ref extra);
            SwapEquipment(world, g, replacement);
            if (replacement >= 0) continue;
            int book = NewBook(world, g.formation | g.formationCur, ref books);
            if (book != 0) g.formation |= book;
            else g.treasureCredit += CashPerCopy;
        }
        int keptBooks = 0;
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city == null || city.objects == null) continue;
            for (int slot = 0; slot < city.objects.Count; slot++)
            {
                int item = city.objects[slot], type = item >> 16, id = item & 65535;
                int effect = 0, power = 7, newBook = 0;
                if (type == 1 && id < keepers.Length)
                {
                    if (keepers[id] == -1) { keepers[id] = -2; continue; }
                    EquipmentInfo old = world.GetEquipmentInfo(id);
                    effect = old.type;
                    power = old.data;
                }
                else if (type == 3 && id > 0 && id < (1 << world.formationNum) && (id & (id - 1)) == 0)
                {
                    if ((keptBooks & id) == 0) { keptBooks |= id; continue; }
                    newBook = NewBook(world, 0, ref books);
                }
                else continue;
                int replacement = newBook == 0 ? Replacement(world, effect, power, ref found, ref extra) : -1;
                if (replacement >= 0) { city.objects[slot] = 65536 + replacement; continue; }
                if (newBook == 0) newBook = NewBook(world, 0, ref books);
                if (newBook != 0) { city.objects[slot] = 196608 + newBook; continue; }
                city.objects.RemoveAt(slot--);
                city.treasureCredit += CashPerCopy;
            }
        }
        paymentsPending = true;
        SettleCredits();
    }

    private static void Deposit(ref int credit, ref int balance)
    {
        int paid = (int)Math.Min(credit, Math.Max(0L, (long)CampaignEconomy.CityMoneyCap - balance));
        credit -= paid;
        balance += paid;
    }

    public static void SettleCredits()
    {
        if (!paymentsPending) return;
        paymentsPending = false;
        Informations world = Informations.Instance;
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city == null || city.treasureCredit <= 0) continue;
            Deposit(ref city.treasureCredit, ref city.money);
            if (city.treasureCredit > 0) paymentsPending = true;
        }
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo g = world.GetGeneralInfo(i);
            if (g == null || g.treasureCredit <= 0) continue;
            if (g.king >= 0 && g.prisonerIdx < 0)
            {
                CityInfo home = g.city >= 0 ? world.GetCityInfo(g.city) : null;
                if (home != null && home.king == g.king) Deposit(ref g.treasureCredit, ref home.money);
                if (g.treasureCredit > 0 && world.armys != null)
                    foreach (ArmyInfo army in world.armys)
                        if (army.king == g.king && army.generals.Contains(i))
                            Deposit(ref g.treasureCredit, ref army.money);
                for (int c = 0; c < world.cityNum && g.treasureCredit > 0; c++)
                {
                    CityInfo city = world.GetCityInfo(c);
                    if (city != null && city.king == g.king) Deposit(ref g.treasureCredit, ref city.money);
                }
            }
            if (g.treasureCredit > 0) paymentsPending = true;
        }
    }

    public static int ReadCredit(XmlElement node)
    {
        int value;
        return int.TryParse(node.GetAttribute("treasureCredit"), out value) && value > 0 ? value : 0;
    }
}

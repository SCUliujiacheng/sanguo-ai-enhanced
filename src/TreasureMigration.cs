using System.Collections.Generic;

public static class TreasureMigration
{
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


    private static int Replacement(Informations world, int original, string holder, ref int issuedFixed)
    {
        EquipmentInfo old = world.GetEquipmentInfo(original);
        for (int i = 0; i < CompensationEquipment.Count; i++)
        {
            int bit = 1 << i;
            if ((issuedFixed & bit) != 0) continue;
            int id = CompensationEquipment.FirstId + i;
            EquipmentInfo data = world.GetEquipmentInfo(id);
            if (data == null || data.type != old.type || data.data != old.data) continue;
            issuedFixed |= bit;
            return id;
        }
        return CompensationEquipment.CreateReplica(world, original, holder);
    }

    public static void Reconcile(Informations world, ref int issuedFixed)
    {
        int[] keepers = new int[world.equipmentNum];
        for (int i = 0; i < keepers.Length; i++) keepers[i] = -1;
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo g = world.GetGeneralInfo(i);
            if (g == null || g.equipment < 0 || g.equipment >= keepers.Length) continue;
            int keeper = keepers[g.equipment];
            if (keeper < 0 || HolderRank(g.equipment, i, g) < HolderRank(g.equipment, keeper, world.GetGeneralInfo(keeper)))
                keepers[g.equipment] = i;
        }
        // All original holdings were registered before reconciliation. Only
        // the item ID changes; the old bonus is already included in the save.
        for (int i = 0; i < world.generalNum; i++)
        {
            GeneralInfo g = world.GetGeneralInfo(i);
            if (g == null || g.equipment < 0 || g.equipment >= keepers.Length || keepers[g.equipment] == i) continue;
            g.equipment = Replacement(world, g.equipment, ZhongWen.Instance.GetGeneralName(i), ref issuedFixed);
        }
        var keptBooks = new HashSet<int>();
        for (int i = 0; i < world.cityNum; i++)
        {
            CityInfo city = world.GetCityInfo(i);
            if (city == null || city.objects == null) continue;
            for (int slot = 0; slot < city.objects.Count; slot++)
            {
                int item = city.objects[slot], type = item >> 16, id = item & 65535;
                if (type == 1 && id < keepers.Length)
                {
                    if (keepers[id] == -1) keepers[id] = -2;
                    else city.objects[slot] = 65536 + Replacement(world, id, ZhongWen.Instance.GetCityName(i), ref issuedFixed);
                }
                else if (type == 3 || type == 4)
                {
                    int bit = LegacyFormationBooks.GetFormation(item);
                    if (bit != 0 && !keptBooks.Add(item)) city.objects[slot] = LegacyFormationBooks.Create(bit);
                }
            }
        }
    }
}

public static class GateCapacityRules
{
    public static string PageLabel(int page, int count, int pageSize)
    {
        return "下一页  " + (page + 1) + "/" + ((count + pageSize - 1) / pageSize);
    }

    public static int Limit(int cityIndex)
    {
        return GateMapRules.IsGate(cityIndex) ? 20 : 10;
    }

    public static bool IsFullGate(int cityIndex)
    {
        return GateMapRules.IsGate(cityIndex) && Informations.Instance.GetCityInfo(cityIndex).generals.Count >= Limit(cityIndex);
    }

    // A pass on an active front keeps two additional ready officers in reserve.
    public static int FrontlineGuard(int cityIndex, bool playerFront)
    {
        return StrategicAiMath.GetMinimumDefenseCount(playerFront) + (GateMapRules.IsGate(cityIndex) ? 2 : 0);
    }
}

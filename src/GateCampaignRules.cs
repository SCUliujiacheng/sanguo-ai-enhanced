using System.Collections.Generic;
using UnityEngine;

public static class GateCampaignRules
{
    public static ArmyInfo FindRulerArmy(Informations world, int king, int ruler)
    {
        if (ruler < 0) return null;
        foreach (ArmyInfo army in world.armys)
            if (army.king == king && army.generals.Contains(ruler)) return army;
        return null;
    }

    // Called after every city on the map has been claimed by the player.
    public static bool HasSurvivingEnemy(Informations world, int player)
    {
        foreach (ArmyInfo army in world.armys)
            if (army.king != player && army.king >= 0 && army.king < world.kingNum
                && army.generals.Count != 0
                && world.GetKingInfo(army.king).active != 0) return true;
        return false;
    }

    public static int ChooseFieldDestination(Informations world, ArmyInfo army, Vector3 position)
    {
        int gate = army.cityFrom;
        int first = GateMapRules.GetRoadEnd(gate, 0), second = GateMapRules.GetRoadEnd(gate, 1);
        if (first < 0 || second < 0) return -1;
        // The survivors appear on one side of the captured pass. Start from that
        // side so their first order does not send them back through the victor.
        Vector3 a = GateMapRules.GetRetreatPoint(gate, first) - position;
        Vector3 b = GateMapRules.GetRetreatPoint(gate, second) - position;
        int exit = a.sqrMagnitude <= b.sqrMagnitude ? first : second;
        var pending = new List<int>();
        var seen = new bool[world.cityNum];
        pending.Add(exit);
        seen[exit] = seen[gate] = true;
        int branch = GateMapRules.GetAdditionalRoadEnd(gate);
        if (exit == second && branch >= 0)
        {
            pending.Add(branch);
            seen[branch] = true;
        }
        int enemy = -1, best = int.MaxValue;
        for (int cursor = 0; cursor < pending.Count; cursor++)
        {
            int next = pending[cursor];
            CityInfo city = world.GetCityInfo(next);
            if (city.king != army.king)
            {
                if (city.generals.Count < best) { enemy = next; best = city.generals.Count; }
                continue;
            }
            if (city.generals.Count < GateCapacityRules.Limit(next)) return next;
            foreach (int neighbor in MyPathfinding.GetCityNearbyIdx(next))
            {
                if (seen[neighbor]) continue;
                seen[neighbor] = true;
                pending.Add(neighbor);
            }
        }
        return enemy;
    }
}

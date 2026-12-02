using System.Collections.Generic;
using UnityEngine;

public static class GateRetreatRules
{
    // Settle the defenders before the attacking army takes possession of the gate.
    // Existing prisoners belong to the custody settlement, not the defending roster.
    public static List<ArmyInfo> Evacuate(int gate, int attackingFrom)
    {
        var camps = new List<ArmyInfo>();
        if (!GateMapRules.IsGate(gate)) return camps;
        Informations world = Informations.Instance;
        CityInfo source = world.GetCityInfo(gate);
        if (source == null || source.generals == null || source.generals.Count == 0) return camps;
        int defender = source.king;
        KingInfo faction = world.GetKingInfo(defender);
        if (faction != null && defender < world.kingNum && source.generals.Remove(faction.generalIdx))
            source.generals.Add(faction.generalIdx); // The ruler gets the first available posting.

        // Search outwards by connected friendly roads, filling nearer garrisons first.
        var queue = new List<int>();
        var visited = new bool[world.cityNum];
        queue.Add(gate);
        visited[gate] = true;
        for (int cursor = 0; cursor < queue.Count && source.generals.Count > 0; cursor++)
        {
            int from = queue[cursor];
            foreach (int next in MyPathfinding.GetCityNearbyIdx(from))
            {
                if (visited[next]) continue;
                visited[next] = true;
                CityInfo destination = world.GetCityInfo(next);
                if (destination == null || destination.king != defender) continue;
                queue.Add(next);
                int count = Mathf.Min(source.generals.Count, GateCapacityRules.Limit(next) - destination.generals.Count);
                if (count <= 0) continue;
                for (int i = 0; i < count; i++)
                    MoveDefender(world, source.generals, destination.generals, next);
                destination.prefect = OfficerRoleRules.ChoosePrefect(destination);
                if (source.generals.Count == 0) return camps;
            }
        }

        // With the roads cut or every garrison full, leave the survivors on the map.
        // Both cities beyond a fork attack through exit 1, so the opposite
        // exit for either is exit 0.
        int retreatSide = attackingFrom == GateMapRules.GetRoadEnd(gate, 0) ? 1 : 0;
        int end = GateMapRules.GetRoadEnd(gate, retreatSide);
        while (source.generals.Count > 0)
        {
            var army = new ArmyInfo { king = defender, cityFrom = gate, cityTo = -1,
                state = (int)ArmyController.ArmyState.Garrison, pos = GetCampPosition(gate, end, camps.Count) };
            int count = Mathf.Min(5, source.generals.Count);
            for (int i = 0; i < count; i++)
                MoveDefender(world, source.generals, army.generals, -1);
            army.commander = OfficerRoleRules.ChooseCommander(army);
            camps.Add(army);
            world.armys.Add(army);
        }
        return camps;
    }

    // Three columns keep all twenty officers close to the road they withdrew along.
    public static Vector3 GetCampPosition(int gate, int endCity, int group)
    {
        Vector3 point = GateMapRules.GetRetreatPoint(gate, endCity);
        Vector3 outward = (point - GateMapRules.GetGatePosition(gate)).normalized;
        Vector3 across = new Vector3(-outward.y, outward.x, 0f);
        int column = group % 3;
        if (column == 1) point += across * 12f;
        if (column == 2) point -= across * 12f;
        point += outward * (12f * (group / 3));
        point.z = (point.y - 400f) / 800f;
        return point;
    }

    // The original losing-army code swaps its two cities to order a retreat.
    // A column fighting after losing its last pass has no friendly origin.
    public static bool NeedsFieldCamp(ArmyInfo army)
    {
        if (!GateMapRules.IsGate(army.cityFrom) || army.king < 0 || army.king >= Informations.Instance.kingNum) return false;
        KingInfo faction = Informations.Instance.GetKingInfo(army.king);
        return faction != null && faction.cities != null && faction.cities.Count == 0 && army.generals.Count > 0;
    }

    public static void Regroup(ArmyInfo army, Vector3 position)
    {
        int gate = army.cityFrom;
        Vector3 home = GateMapRules.GetGatePosition(gate);
        position.z = 0f;
        Vector3 towardGate = home - position;
        if (towardGate.sqrMagnitude < 32f * 32f)
        {
            Vector3 a = GateMapRules.GetRetreatPoint(gate, GateMapRules.GetRoadEnd(gate, 0));
            Vector3 b = GateMapRules.GetRetreatPoint(gate, GateMapRules.GetRoadEnd(gate, 1));
            // Clear the opposing column's encounter radius even after a field
            // battle at the camp itself. Keep to the same side of the gate.
            Vector3 exit = (position - a).sqrMagnitude <= (position - b).sqrMagnitude ? a : b;
            position += (exit - home).normalized * 16f;
        }
        else position += towardGate.normalized * 16f;
        position.z = (position.y - 400f) / 800f;
        army.pos = position;
        army.cityTo = -1;
        army.state = (int)ArmyController.ArmyState.Garrison;
        army.direction = 0;
        army.timeTick = 0f;
    }

    private static void MoveDefender(Informations world, List<int> from, List<int> to, int city)
    {
        int last = from.Count - 1;
        int id = from[last];
        from.RemoveAt(last);
        GeneralInfo officer = world.GetGeneralInfo(id);
        officer.prisonerIdx = -1;
        officer.city = city;
        to.Add(id);
    }
}

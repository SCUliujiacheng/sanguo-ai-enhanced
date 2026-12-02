using System;
using System.Collections.Generic;
using UnityEngine;

public static class GateMapRules
{
    public const int OriginalCount = 48;
    public const int CityCount = 54;
    public const int FortDefense = 900;

    public static bool IsGate(int index)
    {
        return index >= OriginalCount && index < CityCount;
    }

    public static bool IsGate(CityInfo city)
    {
        return city != null && city.isGate;
    }

    public static string GetName(int gate)
    {
        switch (gate)
        {
            case 48: return "潼关";
            case 49: return "剑门关";
            case 50: return "虎牢关";
            case 51: return "壶关";
            case 52: return "采石矶";
            case 53: return "巴丘";
            default: return string.Empty;
        }
    }

    public static void AddMissingGates(Informations world, int count)
    {
        for (int gate = Math.Max(OriginalCount, count); gate < CityCount; gate++)
            world.SetCityInfo(gate, new CityInfo { isGate = true, king = -1, prefect = -1, defense = FortDefense,
                generals = new List<int>(), prisons = new List<int>(), objects = new List<int>() });
    }

    public static void AssignOpeningOwners(Informations world)
    {
        for (int gate = OriginalCount; gate < CityCount; gate++)
        {
            int first = world.GetCityInfo(GetRoadEnd(gate, 0)).king;
            int second = world.GetCityInfo(GetRoadEnd(gate, 1)).king;
            int branch = GetAdditionalRoadEnd(gate);
            if (first >= 0 && first < world.kingNum && first == second &&
                (branch < 0 || first == world.GetCityInfo(branch).king))
                world.GetCityInfo(gate).king = first;
        }
    }

    public static int GetRoadEnd(int gate, int end)
    {
        switch (gate)
        {
            case 48: return end == 0 ? 11 : 12;
            case 49: return end == 0 ? 38 : 39;
            case 50: return end == 0 ? 10 : 18;
            case 51: return end == 0 ? 3 : 6;
            case 52: return end == 0 ? 32 : 35;
            case 53: return end == 0 ? 25 : 28;
            default: return -1;
        }
    }

    // For these two passes the road beyond exit 1 forks before reaching a city.
    public static int GetAdditionalRoadEnd(int gate)
    {
        if (gate == 51) return 10;
        if (gate == 52) return 31;
        return -1;
    }

    // Indices are children of the shipped strategy scene's Pathfinding transform.
    // Each point has exactly two physical road connections and no parallel bypass.
    public static int GetRoadPoint(int gate)
    {
        switch (gate)
        {
            case 48: return 225;
            case 49: return 278;
            case 50: return 34;
            case 51: return 401;
            case 52: return 131;
            case 53: return 350;
            default: return -1;
        }
    }

    public static Vector3 GetGatePosition(int gate)
    {
        switch (gate)
        {
            case 48: return new Vector3(-197.36125f, 52.246685f, 0f);
            case 49: return new Vector3(-463.70212f, -9.106171f, 0f);
            case 50: return new Vector3(31.877695f, 68.607964f, 0f);
            case 51: return new Vector3(-30.37546f, 203.36642f, 0f);
            case 52: return new Vector3(343.74069f, -28.60565f, 0f);
            case 53: return new Vector3(93.94706f, -165.05853f, 0f);
            default: return Vector3.zero;
        }
    }

    // The three shipped minimaps share the same 48 hand-placed city markers.
    // Project the actual pass position, including bends along its road.
    public static Vector3 GetMinimapPosition(int gate)
    {
        Vector3 p = GetGatePosition(gate);
        return new Vector3(0.352f * p.x - 1.35f, 0.357f * p.y - 0.38f, 0f);
    }

    // In a battle scene the strategy map does not exist yet. These are the real
    // neighboring waypoints where a landless retreat can wait for new orders.
    public static Vector3 GetRetreatPoint(int gate, int adjacentCity)
    {
        switch (gate)
        {
            case 48: return adjacentCity == 11 ? new Vector3(-179.79124f,53.60986f,0f) : new Vector3(-217.96031f,48.30862f,0f);
            case 49: return adjacentCity == 38 ? new Vector3(-480.37036f,-1.730892f,0f) : new Vector3(-448.65643f,-18.54656f,0f);
            case 50: return adjacentCity == 10 ? new Vector3(9.716398f,83.25056f,0f) : new Vector3(51.26891f,54.36118f,0f);
            case 51: return adjacentCity == 3 ? new Vector3(-16.53766f,217.74698f,0f) : new Vector3(-40.97958f,186.05023f,0f);
            case 52: return adjacentCity == 32 ? new Vector3(362.16376f,-33.48231f,0f) : new Vector3(323.92050f,-21.43798f,0f);
            case 53: return adjacentCity == 25 ? new Vector3(93.19691f,-145.80495f,0f) : new Vector3(103.69907f,-180.31137f,0f);
            default: return Vector3.zero;
        }
    }

    public static List<List<int>> SplitRoads(List<List<int>> original)
    {
        var graph = new List<List<int>>(CityCount);
        foreach (List<int> row in original) graph.Add(new List<int>(row));
        for (int gate = OriginalCount; gate < CityCount; gate++)
        {
            int a = GetRoadEnd(gate, 0), b = GetRoadEnd(gate, 1);
            graph[a][graph[a].IndexOf(b)] = gate;
            graph[b][graph[b].IndexOf(a)] = gate;
            var neighbors = new List<int> { a, b };
            int branch = GetAdditionalRoadEnd(gate);
            if (branch >= 0)
            {
                graph[a].Remove(branch);
                graph[branch][graph[branch].IndexOf(a)] = gate;
                neighbors.Add(branch);
            }
            graph.Add(neighbors);
        }
        return graph;
    }
}

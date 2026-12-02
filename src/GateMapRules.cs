using System;
using System.Collections.Generic;
using UnityEngine;

public static class GateMapRules
{
    public const int OriginalCount = 48;
    public const int CityCount = 51;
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
            if (first >= 0 && first < world.kingNum && first == second) world.GetCityInfo(gate).king = first;
        }
    }

    public static int GetRoadEnd(int gate, int end)
    {
        switch (gate)
        {
            case 48: return end == 0 ? 11 : 12;
            case 49: return end == 0 ? 38 : 39;
            case 50: return end == 0 ? 10 : 18;
            default: return -1;
        }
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
            default: return Vector3.zero;
        }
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
            graph.Add(new List<int> { a, b });
        }
        return graph;
    }
}

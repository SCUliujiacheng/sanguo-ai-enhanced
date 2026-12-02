using System;
using System.Collections.Generic;
using System.Xml;

public static class CampaignEconomy
{
	public const int CityMoneyCap = 999999;
	public const int InteriorGoldReserve = 5000;

	// Carry each resource's fractional gain independently. Taxes combine two
	// percentages, so they use a finer unit than health and mana.
	private static int ApplyScaledGain(int current, int maximum, long gain, int unitsPerPoint, ref int remainder)
	{
		if (current >= maximum)
		{
			remainder = 0;
			return current;
		}
		long units = gain + remainder;
		long next = current + units / unitsPerPoint;
		if (next >= maximum)
		{
			remainder = 0;
			return maximum;
		}
		remainder = (int)(units % unitsPerPoint);
		return (int)Math.Max(0L, next);
	}

	private static int ApplyGain(int current, int maximum, int baseGain, int percent, ref int remainder)
	{
		return ApplyScaledGain(current, maximum, (long)Math.Max(0, baseGain) * percent, 100, ref remainder);
	}

	public static void RecoverGeneral(GeneralInfo general)
	{
		int percent = CampaignDifficulty.PercentFor(general.king);
		general.healthCur = ApplyGain(general.healthCur, general.healthMax, general.strength / 20,
			percent, ref general.healthRecoveryRemainder);
		general.manaCur = ApplyGain(general.manaCur, general.manaMax, general.intellect / 20,
			percent, ref general.manaRecoveryRemainder);
	}

	public static void CollectAnnualIncome(CityInfo city)
	{
		int baseIncome = (int)(2250f + (float)city.population / 133.34f);
		long income = (long)Math.Max(0, baseIncome) * CampaignDifficulty.PercentFor(city.king) * (100 + OfficerRoleRules.TaxBonus(city));
		city.money = ApplyScaledGain(city.money, CityMoneyCap, income, 10000, ref city.incomeRemainder);
	}

	public static int ReadRemainder(XmlElement node, string name)
	{
		int value;
		return int.TryParse(node.GetAttribute(name), out value) && value > 0 && value < 100 ? value : 0;
	}

	public static void WriteRemainder(XmlElement node, string name, int value)
	{
		if (value > 0 && value < 100) node.SetAttribute(name, value.ToString());
	}

	private static bool CanRemit(Informations world, int index, int player)
	{
		CityInfo city = world.GetCityInfo(index);
		if (city.king != player || city.money <= InteriorGoldReserve || city.reservistMax <= 0 || city.reservist < city.reservistMax)
			return false;
		List<int> neighbors = MyPathfinding.GetCityNearbyIdx(index);
		if (neighbors == null) return false;
		for (int n = 0; n < neighbors.Count; n++)
		{
			CityInfo neighbor = world.GetCityInfo(neighbors[n]);
			if (neighbor != null && neighbor.king >= 0 && neighbor.king < world.kingNum && neighbor.king != player)
				return false;
		}
		return true;
	}

	public static void RemitInteriorGold()
	{
		Informations world = Informations.Instance;
		int player = Controller.kingIndex;
		int rulerId;
		int seat = OfficerRoleRules.GetRulerSeatIndex(world, player, out rulerId);
		if (seat < 0) return;
		CityInfo capital = world.GetCityInfo(seat);
		if (capital.money >= CityMoneyCap) return;

		// Skip the road search if no full interior city has a surplus.
		int candidate = 0;
		while (candidate < world.cityNum && (candidate == seat || !CanRemit(world, candidate, player))) candidate++;
		if (candidate == world.cityNum) return;

		bool[] closed = new bool[world.cityNum];
		for (int i = 0; i < world.armys.Count; i++)
		{
			ArmyInfo army = world.armys[i];
			if (army == null) continue;
			if ((army.generals != null && army.generals.Contains(rulerId)) ||
				(army.prisons != null && army.prisons.Contains(rulerId))) return;
			if (army.king < 0 || army.king >= world.kingNum || army.king == player ||
				army.generals == null || army.generals.Count == 0 || army.cityTo < 0 || army.cityTo >= closed.Length) continue;
			// A live army's component has the current state. The ArmyInfo copy is
			// synchronized on scene unload and is authoritative between scenes.
			int state = (object)army.armyCtrl == null ? army.state : (int)army.armyCtrl.GetState();
			if (state != (int)ArmyController.ArmyState.Garrison) closed[army.cityTo] = true;
		}
		if (closed[seat]) return;

		// Walk outward only through ours, skipping threatened cities. A blocked
		// shortest road still allows delivery along a different friendly road.
		closed[seat] = true;
		List<int> reachable = new List<int>();
		reachable.Add(seat);
		for (int i = 0; i < reachable.Count && capital.money < CityMoneyCap; i++)
		{
			int index = reachable[i];
			if (index != seat && CanRemit(world, index, player))
			{
				CityInfo donor = world.GetCityInfo(index);
				int amount = (int)Math.Min((long)donor.money - InteriorGoldReserve, (long)CityMoneyCap - capital.money);
				donor.money -= amount;
				capital.money += amount;
			}
			List<int> neighbors = MyPathfinding.GetCityNearbyIdx(index);
			if (neighbors == null) continue;
			for (int n = 0; n < neighbors.Count; n++)
			{
				int next = neighbors[n];
				if (next < 0 || next >= closed.Length || closed[next]) continue;
				CityInfo nextCity = world.GetCityInfo(next);
				if (nextCity == null || nextCity.king != player) continue;
				closed[next] = true;
				reachable.Add(next);
			}
		}
	}
}

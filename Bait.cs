using Il2Cpp;
using System;
using System.Linq;
using UnityEngine;

namespace SnareTweaks
{
    /// <summary>Edible plants that lie next to a snare bring the animals to it.</summary>
    internal static class Bait
    {
        private const float Reach = 1.5f; // metres

        // Raw plants that the game does not count as food until they are prepared.
        private static readonly string[] Raw = { "GEAR_RoseHip", "GEAR_Acorn", "GEAR_Burdock" };

        internal static GearItem Find(Vector3 position)
        {
            if (Config.Current.baitBonus <= 0)
                return null;
            foreach (GearItem gear in GearManager.m_Gear)
                if (gear != null && !gear.m_InPlayerInventory && gear.gameObject.activeInHierarchy
                    && Vector3.Distance(gear.transform.position, position) <= Reach && IsBait(gear) && !gear.IsWornOut())
                    return gear;
            return null;
        }

        private static bool IsBait(GearItem gear)
        {
            FoodItem food = gear.m_FoodItem;
            return food != null
                ? food.m_IsNatural && !food.m_IsMeat && !food.m_IsFish && !food.m_IsDrink
                : Raw.Any(name => gear.name.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The animal eats one piece, whether it was caught or not.</summary>
        internal static void Eat(GearItem bait)
        {
            StackableItem stack = bait.m_StackableItem;
            if (stack != null && stack.m_Units > 1)
                stack.m_Units--;
            else
                GearManager.DestroyGearObject(bait);
        }
    }
}

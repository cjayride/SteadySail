using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    static class TameDeck
    {
        internal static bool ShouldHold(BaseAI ai)
        {
            if (!Plugin.KeepTamesOnShip.Value || ai == null)
            {
                return false;
            }

            Character ch = ai.m_character;
            if (TameShipXfer.BlocksHold(ch))
            {
                return false;
            }
            if (ch == null || !ch.IsTamed() || ch.IsPlayer())
            {
                return false;
            }

            Tameable tame = ai.m_tamable;
            if (tame != null && tame.HaveRider())
            {
                return false;
            }

            if (!OnShip(ch))
            {
                return false;
            }

            MonsterAI monster = ai as MonsterAI;
            if (monster == null)
            {
                return true;
            }

            GameObject follow = monster.GetFollowTarget();
            if (follow == null)
            {
                return true;
            }

            Character leader = follow.GetComponent<Character>();
            return leader != null && OnShip(leader);
        }

        internal static bool OnShip(Character ch)
        {
            return GetShip(ch) != null;
        }

        internal static Ship GetShip(Character ch)
        {
            if (ch == null)
            {
                return null;
            }

            Ship ship = ch.GetStandingOnShip();
            if (ship != null)
            {
                return ship;
            }

            if (ch.InNumShipVolumes > 0)
            {
                ship = Hull.Find(ch.m_lastGroundBody);
                if (ship != null)
                {
                    return ship;
                }
            }

            return Hull.Find(ch.m_lastGroundBody);
        }

        internal static void Freeze(BaseAI ai)
        {
            ai.StopMoving();
            ai.SetAlerted(false);
        }
    }

    [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
    static class MonsterStayOnShip
    {
        static bool Prefix(MonsterAI __instance, ref bool __result)
        {
            if (!TameDeck.ShouldHold(__instance))
            {
                return true;
            }

            TameDeck.Freeze(__instance);
            __result = true;
            return false;
        }

        static void Postfix(MonsterAI __instance)
        {
            TameShipXfer.Tick(__instance);
        }
    }

    [HarmonyPatch(typeof(AnimalAI), nameof(AnimalAI.UpdateAI))]
    static class AnimalStayOnShip
    {
        static bool Prefix(AnimalAI __instance, ref bool __result)
        {
            if (!TameDeck.ShouldHold(__instance))
            {
                return true;
            }

            TameDeck.Freeze(__instance);
            __result = true;
            return false;
        }

        static void Postfix(AnimalAI __instance)
        {
            TameShipXfer.Tick(__instance);
        }
    }

    [HarmonyPatch(typeof(BaseAI), "MoveTo")]
    static class NoWalkOffShip
    {
        static bool Prefix(BaseAI __instance, ref bool __result)
        {
            if (!TameDeck.ShouldHold(__instance))
            {
                return true;
            }

            __instance.StopMoving();
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Character), nameof(Character.Jump), typeof(bool))]
    static class NoJumpOffShip
    {
        static bool Prefix(Character __instance)
        {
            if (__instance.IsPlayer())
            {
                return true;
            }

            BaseAI ai = __instance.GetBaseAI();
            if (!TameDeck.ShouldHold(ai))
            {
                return true;
            }

            return false;
        }
    }
}

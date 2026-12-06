using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    static class TameDeck
    {
        internal static bool ShouldKeepOnDeck(BaseAI ai)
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

            if (TameShipXfer.IsDocked(ch))
            {
                return true;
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

        internal static bool ShouldFreezeOnDeck(BaseAI ai)
        {
            if (!ShouldKeepOnDeck(ai))
            {
                return false;
            }

            MonsterAI monster = ai as MonsterAI;
            if (monster != null)
            {
                GameObject follow = monster.GetFollowTarget();
                if (follow != null)
                {
                    Character leader = follow.GetComponent<Character>();
                    if (leader != null && OnShip(leader) && OnShip(ai.m_character))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        internal static bool OnShip(Character ch)
        {
            return GetShip(ch) != null;
        }

        internal static Ship FindNearby(Character ch, float range)
        {
            if (ch == null)
            {
                return null;
            }

            Ship standing = GetShip(ch);
            if (standing != null)
            {
                return standing;
            }

            Ship local = Ship.GetLocalShip();
            if (local != null && HorizDist(ch.transform.position, local) <= range)
            {
                return local;
            }

            Ship[] ships = Object.FindObjectsOfType<Ship>();
            Ship best = null;
            float bestDist = range;
            for (int i = 0; i < ships.Length; i++)
            {
                Ship ship = ships[i];
                if (ship == null)
                {
                    continue;
                }

                float d = HorizDist(ch.transform.position, ship);
                if (d <= bestDist)
                {
                    best = ship;
                    bestDist = d;
                }
            }

            return best;
        }

        static float HorizDist(Vector3 pos, Ship ship)
        {
            if (ship.m_floatCollider != null)
            {
                Vector3 closest = ship.m_floatCollider.ClosestPoint(pos);
                closest.y = pos.y;
                Vector3 p = pos;
                p.y = closest.y;
                return Vector3.Distance(p, closest);
            }

            Vector3 a = pos;
            Vector3 b = ship.transform.position;
            a.y = b.y;
            return Vector3.Distance(a, b);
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

            ship = Hull.Find(ch.m_lastGroundCollider);
            if (ship != null)
            {
                return ship;
            }

            ship = Hull.Find(ch.m_lastGroundBody);
            if (ship != null)
            {
                return ship;
            }

            Player player = ch as Player;
            if (player != null)
            {
                ship = Ship.GetLocalShip();
                if (ship != null && ship.IsPlayerInBoat(player))
                {
                    return ship;
                }
            }

            return ShipUnderFeet(ch);
        }

        internal static Ship ShipUnderFeet(Character ch)
        {
            Vector3 origin = ch.transform.position + Vector3.up * 0.2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                Ship ship = Hull.Find(hit.collider);
                if (ship != null)
                {
                    return ship;
                }
            }

            return null;
        }

        internal static void Freeze(BaseAI ai)
        {
            ai.StopMoving();
            ai.SetAlerted(false);
            Character ch = ai.m_character;
            if (ch != null)
            {
                ch.SetRun(false);
            }

            MonsterAI monster = ai as MonsterAI;
            if (monster != null)
            {
                monster.SetPatrolPoint();
            }
        }
    }

    [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
    static class MonsterStayOnShip
    {
        static bool Prefix(MonsterAI __instance, ref bool __result)
        {
            if (!TameDeck.ShouldFreezeOnDeck(__instance))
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
            if (!TameDeck.ShouldFreezeOnDeck(__instance))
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
        static bool Prefix(BaseAI __instance, Vector3 point, ref bool __result)
        {
            Character ch = __instance.m_character;
            if (!TameDeck.ShouldKeepOnDeck(__instance) || ch == null)
            {
                return true;
            }

            Ship ship = TameDeck.GetShip(ch);
            if (ship == null)
            {
                return true;
            }

            if (OnDeck(ship, point) || OnDeck(ship, Vector3.Lerp(ch.transform.position, point, 0.4f)))
            {
                return true;
            }

            __instance.StopMoving();
            __result = true;
            return false;
        }

        static bool OnDeck(Ship ship, Vector3 pos)
        {
            if (ship.m_floatCollider != null)
            {
                Vector3 closest = ship.m_floatCollider.ClosestPoint(pos);
                closest.y = pos.y;
                Vector3 p = pos;
                p.y = closest.y;
                if (Vector3.Distance(p, closest) > 0.35f)
                {
                    return false;
                }
            }

            Vector3 start = pos + ship.transform.up * 4f;
            if (!Physics.Raycast(start, -ship.transform.up, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            return Hull.Find(hit.collider) == ship;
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
            if (!TameDeck.ShouldKeepOnDeck(ai))
            {
                return true;
            }

            return false;
        }
    }
}

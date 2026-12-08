using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    static class TameStay
    {
        internal static bool IsStay(BaseAI ai)
        {
            if (Plugin.StayNearby == null || !Plugin.StayNearby.Value || ai == null)
            {
                return false;
            }

            Character ch = ai.m_character;
            if (ch == null || !ch.IsTamed() || ch.IsPlayer())
            {
                return false;
            }

            if (TameShipXfer.BlocksHold(ch))
            {
                return false;
            }

            Tameable tame = ai.m_tamable;
            if (tame != null && tame.HaveRider())
            {
                return false;
            }

            return TameFollow.GetTarget(ai) == null;
        }

        internal static float Range()
        {
            return Plugin.StayWanderRange != null ? Mathf.Max(1.5f, Plugin.StayWanderRange.Value) : 3.5f;
        }

        internal static Vector3 Anchor(BaseAI ai)
        {
            if (ai.GetPatrolPoint(out Vector3 point))
            {
                return point;
            }

            return ai.transform.position;
        }

        internal static float DistXZ(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        internal static void SnapToStay(BaseAI ai)
        {
            if (ai == null || !IsStay(ai))
            {
                return;
            }

            ai.StopMoving();
            ai.ResetRandomMovement();
            ai.SetAlerted(false);
        }

        internal static void DropFarTargets(MonsterAI ai)
        {
            if (!IsStay(ai))
            {
                return;
            }

            Vector3 home = Anchor(ai);
            float max = Range() * 1.4f;
            if (ai.m_targetCreature != null && DistXZ(ai.m_targetCreature.transform.position, home) > max)
            {
                ai.m_targetCreature = null;
            }

            if (ai.m_targetStatic != null && DistXZ(ai.m_targetStatic.transform.position, home) > max)
            {
                ai.m_targetStatic = null;
            }
        }

        static float PathLength(BaseAI ai)
        {
            if (ai.m_path == null || ai.m_path.Count == 0)
            {
                return 0f;
            }

            float len = DistXZ(ai.transform.position, ai.m_path[0]);
            for (int i = 1; i < ai.m_path.Count; i++)
            {
                len += DistXZ(ai.m_path[i - 1], ai.m_path[i]);
            }

            return len;
        }

        internal static bool BlocksLongWayOut(BaseAI ai, Vector3 dest)
        {
            if (!IsStay(ai))
            {
                return false;
            }

            Vector3 home = Anchor(ai);
            if (DistXZ(dest, home) > Range())
            {
                return true;
            }

            float direct = DistXZ(ai.transform.position, dest);
            float path = PathLength(ai);
            return path > 0.5f && path > direct * 2.2f + 2.5f;
        }
    }

    [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.SetPatrolPoint), new System.Type[] { })]
    static class StayResetOnPatrol
    {
        static void Postfix(BaseAI __instance)
        {
            TameStay.SnapToStay(__instance);
        }
    }

    [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.SetPatrolPoint), typeof(Vector3))]
    static class StayResetOnPatrolPoint
    {
        static void Postfix(BaseAI __instance)
        {
            TameStay.SnapToStay(__instance);
        }
    }

    [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.SetFollowTarget))]
    static class StayResetOnUnfollow
    {
        static void Postfix(MonsterAI __instance, GameObject go)
        {
            if (go == null)
            {
                TameStay.SnapToStay(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
    static class StayDropHunt
    {
        static void Prefix(MonsterAI __instance)
        {
            TameStay.DropFarTargets(__instance);
        }
    }

    [HarmonyPatch(typeof(BaseAI), "RandomMovement")]
    static class StayTightWander
    {
        static bool Prefix(BaseAI __instance, float dt, Vector3 centerPoint, bool snapToGround)
        {
            if (!TameStay.IsStay(__instance))
            {
                return true;
            }

            Vector3 home = TameStay.Anchor(__instance);
            float range = TameStay.Range();
            if (__instance.m_randomMoveUpdateTimer <= 0f)
            {
                Vector3 dir = Quaternion.Euler(0f, Random.Range(0, 360), 0f) * Vector3.forward;
                __instance.m_randomMoveTarget = home + dir * Random.Range(0.4f, range);
                if (snapToGround && ZoneSystem.instance != null
                    && ZoneSystem.instance.GetSolidHeight(__instance.m_randomMoveTarget, out float height))
                {
                    __instance.m_randomMoveTarget.y = height;
                }

                __instance.m_reachedRandomMoveTarget = false;
                __instance.m_randomMoveUpdateTimer = Random.Range(2.5f, 5.5f);
            }

            if (!__instance.m_reachedRandomMoveTarget)
            {
                if (__instance.MoveTo(dt, __instance.m_randomMoveTarget, 0.2f, false))
                {
                    __instance.m_reachedRandomMoveTarget = true;
                }
            }
            else
            {
                __instance.StopMoving();
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(BaseAI), "MoveTo")]
    static class StayNoDashOut
    {
        static bool Prefix(BaseAI __instance, Vector3 point, ref bool run, ref bool __result)
        {
            if (!TameStay.IsStay(__instance))
            {
                return true;
            }

            run = false;
            Vector3 home = TameStay.Anchor(__instance);
            if (TameStay.DistXZ(point, home) > TameStay.Range())
            {
                __instance.StopMoving();
                __instance.ResetRandomMovement();
                __result = true;
                return false;
            }

            return true;
        }

        static void Postfix(BaseAI __instance, Vector3 point, ref bool __result)
        {
            if (!TameStay.BlocksLongWayOut(__instance, point))
            {
                return;
            }

            __instance.StopMoving();
            __instance.ResetRandomMovement();
            if (__instance.m_path != null)
            {
                __instance.m_path.Clear();
            }

            __result = true;
        }
    }
}

using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    static class ShipOps
    {
        internal static bool IsInverted(Ship ship)
        {
            return ship != null && ship.transform.up.y < 0.15f;
        }

        internal static bool InRange(Ship ship, Transform from)
        {
            if (ship == null || from == null)
            {
                return false;
            }

            float range = Mathf.Max(4f, Plugin.FlipRange.Value);
            return Vector3.Distance(from.position, ship.transform.position) <= range;
        }

        internal static void RequestRight(Ship ship)
        {
            ZNetView nview = ship.m_nview;
            if (nview == null || !nview.IsValid())
            {
                return;
            }

            if (nview.IsOwner())
            {
                RightNow(ship);
                return;
            }

            nview.InvokeRPC(Plugin.RightShipRpc);
        }

        internal static void RightNow(Ship ship)
        {
            Rigidbody body = ship.m_body;
            if (body == null)
            {
                return;
            }

            float yaw = ship.transform.eulerAngles.y;
            body.angularVelocity = Vector3.zero;
            Vector3 vel = body.linearVelocity;
            vel.x = 0f;
            vel.z = 0f;
            if (vel.y < 0f)
            {
                vel.y = 0f;
            }

            body.linearVelocity = vel;
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            body.position += Vector3.up * 0.75f;
            ship.m_speed = Ship.Speed.Stop;
        }
    }

    [HarmonyPatch(typeof(Ship), "Start")]
    static class ShipStartPatch
    {
        static void Postfix(Ship __instance)
        {
            ZNetView nview = __instance.m_nview;
            if (nview == null || nview.GetZDO() == null)
            {
                return;
            }

            nview.Register(Plugin.RightShipRpc, (Action<long>)(_ =>
            {
                if (__instance.m_nview != null && __instance.m_nview.IsOwner())
                {
                    ShipOps.RightNow(__instance);
                }
            }));
        }
    }

    [HarmonyPatch(typeof(Ship), nameof(Ship.CustomFixedUpdate))]
    static class AfterShipPhysics
    {
        const float RollKeep = 0.1f;
        static readonly Dictionary<int, float> UntilByShip = new Dictionary<int, float>(8);

        static void Postfix(Ship __instance)
        {
            Rigidbody body = __instance.m_body;
            if (body == null)
            {
                return;
            }

            ZNetView nview = __instance.m_nview;
            if (nview != null && !nview.IsOwner())
            {
                return;
            }

            float upY = __instance.transform.up.y;
            if (Plugin.AutoRight.Value && upY < 0.15f)
            {
                ShipOps.RightNow(__instance);
                return;
            }

            if (upY < 0.55f)
            {
                Vector3 angular = body.angularVelocity;
                Vector3 up = __instance.transform.up;
                Vector3 yaw = up * Vector3.Dot(angular, up);
                body.angularVelocity = yaw + (angular - yaw) * 0.05f;
                Vector3 axis = Vector3.Cross(up, Vector3.up);
                if (axis.sqrMagnitude > 0.0001f)
                {
                    body.AddTorque(axis.normalized * (8f * (1f - upY)), ForceMode.Acceleration);
                }
            }

            if (!__instance.m_hasSail)
            {
                return;
            }

            int id = __instance.GetInstanceID();
            float now = Time.time;
            bool sailMoving = !__instance.m_sailWasInPosition;

            if (sailMoving)
            {
                UntilByShip[id] = now + Plugin.Settle;
            }
            else
            {
                if (!UntilByShip.TryGetValue(id, out float until) || now > until)
                {
                    UntilByShip.Remove(id);
                    return;
                }
            }

            Vector3 upSail = __instance.transform.up;
            Vector3 ang = body.angularVelocity;
            Vector3 yawOnly = upSail * Vector3.Dot(ang, upSail);
            body.angularVelocity = yawOnly + (ang - yawOnly) * RollKeep;

            Vector3 velocity = body.linearVelocity;
            float rise = velocity.y;
            float cap = Plugin.UpCap;
            if (rise > cap)
            {
                velocity.y = cap;
                body.linearVelocity = velocity;
            }
        }
    }

    [HarmonyPatch(typeof(Ship), "UpdateUpsideDmg")]
    static class NoUpsideDownDamage
    {
        static bool Prefix()
        {
            return !Plugin.BlockUpsideDownDamage.Value;
        }
    }

    [HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.GetHoverText))]
    static class HelmHoverPatch
    {
        static void Postfix(ShipControlls __instance, ref string __result)
        {
            if (!Plugin.RightWithUse.Value || !ShipOps.IsInverted(__instance.m_ship))
            {
                return;
            }

            __result = "[<color=yellow><b>E</b></color>] Right the ship";
        }
    }

    [HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.Interact))]
    static class HelmUsePatch
    {
        static bool Prefix(ShipControlls __instance, Humanoid character, bool repeat, ref bool __result)
        {
            if (repeat || !Plugin.RightWithUse.Value || !ShipOps.IsInverted(__instance.m_ship))
            {
                return true;
            }

            if (!ShipOps.InRange(__instance.m_ship, character.transform))
            {
                return true;
            }

            ShipOps.RequestRight(__instance.m_ship);
            character.Message(MessageHud.MessageType.Center, "Righting the ship");
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Player), "Interact", typeof(GameObject), typeof(bool), typeof(bool))]
    static class PlayerUseShipPatch
    {
        static bool Prefix(Player __instance, GameObject go, bool hold)
        {
            if (hold || go == null || !Plugin.RightWithUse.Value)
            {
                return true;
            }

            Ship ship = Hull.Find(go);
            if (!ShipOps.IsInverted(ship) || !ShipOps.InRange(ship, __instance.transform))
            {
                return true;
            }

            ShipOps.RequestRight(ship);
            __instance.Message(MessageHud.MessageType.Center, "Righting the ship");
            return false;
        }
    }

    [HarmonyPatch(typeof(Character), nameof(Character.GetStandingOnShip))]
    static class StandingOnBalrondShip
    {
        static void Postfix(Character __instance, ref Ship __result)
        {
            if (__result != null)
            {
                return;
            }

            __result = Hull.Find(__instance.m_lastGroundBody);
            if (__result != null)
            {
                return;
            }

            __result = Hull.Find(__instance.m_lastGroundCollider);
            if (__result != null)
            {
                return;
            }

            Player player = __instance as Player;
            if (player != null)
            {
                Ship local = Ship.GetLocalShip();
                if (local != null && local.IsPlayerInBoat(player))
                {
                    __result = local;
                    return;
                }
            }

            __result = TameDeck.ShipUnderFeet(__instance);
        }
    }

}

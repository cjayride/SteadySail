using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    enum ShipXferMode
    {
        None,
        Disembark,
        Board
    }

    static class TameShipXfer
    {
        struct Entry
        {
            public ShipXferMode Mode;
            public float Until;
            public ZDOID User;
        }

        static readonly Dictionary<int, Entry> ByCharacter = new Dictionary<int, Entry>(16);
        const float TimeoutSeconds = 120f;

        internal static bool BlocksHold(Character ch)
        {
            if (ch == null)
            {
                return false;
            }

            if (!ByCharacter.TryGetValue(ch.GetInstanceID(), out Entry entry) || entry.Mode == ShipXferMode.None)
            {
                return false;
            }

            if (Time.time > entry.Until)
            {
                ByCharacter.Remove(ch.GetInstanceID());
                return false;
            }

            return entry.Mode == ShipXferMode.Disembark || entry.Mode == ShipXferMode.Board;
        }

        internal static bool TryGetAltAction(Tameable tame, Humanoid user, out ShipXferMode mode)
        {
            mode = ShipXferMode.None;
            if (!Plugin.AltUseShipXfer.Value || !Plugin.KeepTamesOnShip.Value || tame == null || user == null
                || !tame.IsTamed() || !tame.m_commandable)
            {
                return false;
            }

            Character pet = tame.m_character;
            if (pet == null || pet.IsPlayer())
            {
                return false;
            }

            Character userCh = user as Character;
            if (userCh == null)
            {
                return false;
            }

            float range = Plugin.ShipXferRange.Value;
            if (Vector3.Distance(userCh.transform.position, pet.transform.position) > range)
            {
                return false;
            }

            bool petOn = TameDeck.OnShip(pet);
            bool userOn = TameDeck.OnShip(userCh);

            if (petOn)
            {
                mode = ShipXferMode.Disembark;
                return true;
            }

            if (userOn && !petOn)
            {
                mode = ShipXferMode.Board;
                return true;
            }

            return false;
        }

        internal static void Request(Tameable tame, Humanoid user, ShipXferMode mode)
        {
            if (tame == null || user == null || tame.m_nview == null || !tame.m_nview.IsValid())
            {
                return;
            }

            tame.m_nview.InvokeRPC(Plugin.ShipXferRpc, user.GetZDOID(), (int)mode);
        }

        internal static void HandleRpc(Tameable tame, ZDOID userId, int modeInt)
        {
            if (tame == null || !tame.m_monsterAI || tame.m_character == null)
            {
                return;
            }

            if (!tame.m_nview.IsOwner())
            {
                return;
            }

            ShipXferMode mode = (ShipXferMode)modeInt;
            Character pet = tame.m_character;
            Player player = FindPlayer(userId);
            if (player == null)
            {
                return;
            }

            int id = pet.GetInstanceID();
            float until = Time.time + TimeoutSeconds;

            if (mode == ShipXferMode.Disembark)
            {
                Ship ship = TameDeck.GetShip(pet) ?? TameDeck.GetShip(player);
                if (Plugin.DeckSnap.Value && ship != null && SnapOffDeck(pet, player, ship))
                {
                    ByCharacter.Remove(id);
                    return;
                }

                ByCharacter[id] = new Entry { Mode = ShipXferMode.Disembark, Until = until, User = userId };
                return;
            }

            if (mode == ShipXferMode.Board && TameDeck.OnShip(player) && !TameDeck.OnShip(pet))
            {
                Ship ship = TameDeck.GetShip(player);
                if (Plugin.DeckSnap.Value && ship != null && NearHull(pet, ship) && SnapOnDeck(pet, player, ship))
                {
                    return;
                }

                ByCharacter[id] = new Entry { Mode = ShipXferMode.Board, Until = until, User = userId };
                tame.m_monsterAI.ResetPatrolPoint();
                tame.m_monsterAI.SetFollowTarget(player.gameObject);
                if (tame.m_nview.GetZDO() != null)
                {
                    tame.m_nview.GetZDO().Set(ZDOVars.s_follow, player.GetPlayerName());
                }
            }
        }

        static bool NearHull(Character pet, Ship ship)
        {
            return HorizDistToHull(pet.transform.position, ship) <= Plugin.DeckSnapRange.Value;
        }

        static float HorizDistToHull(Vector3 pos, Ship ship)
        {
            Collider col = ship.m_floatCollider;
            if (col != null)
            {
                Vector3 closest = col.ClosestPoint(pos);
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

        static bool SnapOnDeck(Character pet, Player player, Ship ship)
        {
            Vector3 origin = player.transform.position + Vector3.up * 2.5f + player.transform.right * 1.4f;
            Vector3 dest = player.transform.position + player.transform.right * 1.4f + Vector3.up * 0.25f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 10f))
            {
                if (Hull.Find(hit.collider) == ship)
                {
                    dest = hit.point + ship.transform.up * 0.2f;
                }
            }

            Warp(pet, dest);
            return true;
        }

        static bool SnapOffDeck(Character pet, Player player, Ship ship)
        {
            Vector3 from = ship.transform.position;
            Vector3 dir = pet.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.05f)
            {
                dir = -player.transform.forward;
                dir.y = 0f;
            }

            if (dir.sqrMagnitude < 0.01f)
            {
                dir = ship.transform.right;
            }

            dir.Normalize();
            float half = 5f;
            if (ship.m_floatCollider != null)
            {
                Vector3 ext = ship.m_floatCollider.bounds.extents;
                half = Mathf.Max(ext.x, ext.z) + 2.5f;
            }

            Vector3 dest = from + dir * half;
            float y = dest.y;
            if (ZoneSystem.instance != null)
            {
                y = ZoneSystem.instance.GetSolidHeight(dest);
            }

            dest.y = y + 0.3f;
            Warp(pet, dest);
            return true;
        }

        static void Warp(Character ch, Vector3 pos)
        {
            ch.transform.position = pos;
            Rigidbody body = ch.m_body;
            if (body != null)
            {
                body.position = pos;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            if (ch.m_nview != null && ch.m_nview.IsValid())
            {
                ch.m_nview.GetZDO().SetPosition(pos);
            }
        }

        internal static void Tick(BaseAI ai)
        {
            Character ch = ai?.m_character;
            if (ch == null || !ByCharacter.TryGetValue(ch.GetInstanceID(), out Entry entry))
            {
                return;
            }

            if (Time.time > entry.Until)
            {
                ByCharacter.Remove(ch.GetInstanceID());
                return;
            }

            if (entry.Mode == ShipXferMode.Disembark && !TameDeck.OnShip(ch))
            {
                ByCharacter.Remove(ch.GetInstanceID());
                return;
            }

            if (entry.Mode == ShipXferMode.Board)
            {
                if (TameDeck.OnShip(ch))
                {
                    ByCharacter.Remove(ch.GetInstanceID());
                    return;
                }

                Player player = FindPlayer(entry.User);
                MonsterAI monster = ai as MonsterAI;
                if (player != null && monster != null && TameDeck.OnShip(player))
                {
                    GameObject follow = monster.GetFollowTarget();
                    if (follow == null || follow != player.gameObject)
                    {
                        monster.ResetPatrolPoint();
                        monster.SetFollowTarget(player.gameObject);
                    }
                }
            }
        }

        internal static string HoverHint(Tameable tame, Humanoid user)
        {
            if (!TryGetAltAction(tame, user, out ShipXferMode mode))
            {
                return null;
            }

            if (mode == ShipXferMode.Disembark)
            {
                return "\n[<color=yellow><b>Alt + E</b></color>] Let ashore";
            }

            return "\n[<color=yellow><b>Alt + E</b></color>] Come aboard";
        }

        internal static void MessageLocal(Humanoid user, Tameable tame, ShipXferMode mode)
        {
            string name = tame.GetHoverName();
            if (mode == ShipXferMode.Disembark)
            {
                user.Message(MessageHud.MessageType.Center, name + " — letting ashore");
            }
            else
            {
                user.Message(MessageHud.MessageType.Center, name + " — coming aboard");
            }
        }

        static Player FindPlayer(ZDOID id)
        {
            GameObject go = ZNetScene.instance.FindInstance(id);
            return go != null ? go.GetComponent<Player>() : null;
        }
    }

    [HarmonyPatch(typeof(Tameable), "Awake")]
    static class TameableShipXferRegister
    {
        static void Postfix(Tameable __instance)
        {
            ZNetView nview = __instance.m_nview;
            if (nview == null || !nview.IsValid())
            {
                return;
            }

            nview.Register(Plugin.ShipXferRpc, new Action<long, ZDOID, int>((sender, userId, mode) =>
            {
                TameShipXfer.HandleRpc(__instance, userId, mode);
            }));
        }
    }

    [HarmonyPatch(typeof(Tameable), nameof(Tameable.Interact))]
    static class TameableAltShipXfer
    {
        static bool Prefix(Tameable __instance, Humanoid user, bool hold, bool alt, ref bool __result)
        {
            if (hold || !alt)
            {
                return true;
            }

            if (!TameShipXfer.TryGetAltAction(__instance, user, out ShipXferMode mode))
            {
                return true;
            }

            TameShipXfer.Request(__instance, user, mode);
            TameShipXfer.MessageLocal(user, __instance, mode);
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Tameable), nameof(Tameable.GetHoverText))]
    static class TameableShipXferHover
    {
        static void Postfix(Tameable __instance, ref string __result)
        {
            if (string.IsNullOrEmpty(__result) || !__instance.IsTamed())
            {
                return;
            }

            Player local = Player.m_localPlayer;
            if (local == null)
            {
                return;
            }

            string hint = TameShipXfer.HoverHint(__instance, local);
            if (string.IsNullOrEmpty(hint))
            {
                return;
            }

            __result += hint;
        }
    }
}
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    static class TameFollow
    {
        static readonly Dictionary<int, GameObject> ById = new Dictionary<int, GameObject>(16);

        internal static string HotkeyLabel()
        {
            if (Plugin.FollowStayHotkey == null)
            {
                return "Y";
            }

            KeyboardShortcut hotkey = Plugin.FollowStayHotkey.Value;
            if (hotkey.MainKey == KeyCode.None)
            {
                return "unbound";
            }

            return hotkey.ToString().Replace("LeftControl", "Ctrl").Replace("RightControl", "RCtrl")
                .Replace("LeftShift", "Shift").Replace("RightShift", "RShift")
                .Replace("LeftAlt", "Alt").Replace("RightAlt", "RAlt");
        }

        internal static bool Allows(Tameable tame)
        {
            if (tame == null || !tame.IsTamed())
            {
                return false;
            }

            if (tame.m_monsterAI != null)
            {
                return true;
            }

            return Plugin.ExtraTameCommands != null && Plugin.ExtraTameCommands.Value;
        }

        internal static void TryHotkey(Player player)
        {
            if (player == null || Plugin.FollowStayHotkey == null)
            {
                return;
            }

            KeyboardShortcut hotkey = Plugin.FollowStayHotkey.Value;
            if (hotkey.MainKey == KeyCode.None || !TameShipXfer.HotkeyFired(hotkey) || TameShipXfer.UiBlocked())
            {
                return;
            }

            Tameable tame = TameShipXfer.FindHoverTame(player);
            if (!Allows(tame) || tame.m_character == null)
            {
                return;
            }

            tame.Command(player);
        }

        internal static GameObject GetTarget(Character ch)
        {
            if (ch == null)
            {
                return null;
            }

            MonsterAI monster = ch.GetComponent<MonsterAI>();
            if (monster != null)
            {
                return monster.GetFollowTarget();
            }

            int id = ch.GetInstanceID();
            if (ById.TryGetValue(id, out GameObject go) && go != null)
            {
                return go;
            }

            Tameable tame = ch.GetComponent<Tameable>();
            return RestoreFromZdo(tame);
        }

        internal static GameObject GetTarget(BaseAI ai)
        {
            return ai == null ? null : GetTarget(ai.m_character);
        }

        internal static void SetFollow(Tameable tame, Player player)
        {
            if (tame == null || tame.m_character == null)
            {
                return;
            }

            if (tame.m_monsterAI != null && player != null)
            {
                tame.m_monsterAI.ResetPatrolPoint();
                tame.m_monsterAI.SetFollowTarget(player.gameObject);
            }

            GameObject go = player != null ? player.gameObject : null;
            ById[tame.m_character.GetInstanceID()] = go;
            if (tame.m_nview != null && tame.m_nview.IsValid() && tame.m_nview.GetZDO() != null)
            {
                tame.m_nview.GetZDO().Set(ZDOVars.s_follow, player != null ? player.GetPlayerName() : "");
            }
        }

        internal static void SetStay(Tameable tame)
        {
            if (tame == null)
            {
                return;
            }

            if (tame.m_monsterAI != null)
            {
                tame.m_monsterAI.SetFollowTarget(null);
                tame.m_monsterAI.SetPatrolPoint();
            }

            if (tame.m_character != null)
            {
                ById.Remove(tame.m_character.GetInstanceID());
            }

            if (tame.m_nview != null && tame.m_nview.IsValid() && tame.m_nview.GetZDO() != null)
            {
                tame.m_nview.GetZDO().Set(ZDOVars.s_follow, "");
            }
        }

        internal static bool Toggle(Tameable tame, Humanoid user, bool message)
        {
            Player player = user as Player;
            if (tame == null || player == null)
            {
                return false;
            }

            GameObject current = GetTarget(tame.m_character);
            if (current == player.gameObject)
            {
                SetStay(tame);
                if (message)
                {
                    player.Message(MessageHud.MessageType.Center, tame.GetHoverName() + " $hud_tamestay");
                }

                return true;
            }

            SetFollow(tame, player);
            if (message)
            {
                player.Message(MessageHud.MessageType.Center, tame.GetHoverName() + " $hud_tamefollow");
            }

            return true;
        }

        internal static bool TickAnimal(AnimalAI ai, float dt)
        {
            Character ch = ai?.m_character;
            if (ch == null || !ch.IsTamed()
                || Plugin.ExtraTameCommands == null || !Plugin.ExtraTameCommands.Value)
            {
                return false;
            }

            GameObject follow = GetTarget(ch);
            if (follow == null)
            {
                RestoreFromZdo(ch.GetComponent<Tameable>());
                follow = GetTarget(ch);
            }

            if (follow == null)
            {
                return false;
            }

            ai.Follow(follow, dt);
            return true;
        }

        static GameObject RestoreFromZdo(Tameable tame)
        {
            if (tame == null || tame.m_character == null || tame.m_nview == null || !tame.m_nview.IsValid())
            {
                return null;
            }

            string name = tame.m_nview.GetZDO().GetString(ZDOVars.s_follow);
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            List<Player> players = Player.GetAllPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                Player p = players[i];
                if (p != null && p.GetPlayerName() == name)
                {
                    ById[tame.m_character.GetInstanceID()] = p.gameObject;
                    return p.gameObject;
                }
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(Tameable), "Awake")]
    static class TameableKeepVanillaPet
    {
        static void Postfix(Tameable __instance)
        {
            if (__instance != null && __instance.m_monsterAI == null)
            {
                __instance.m_commandable = false;
            }
        }
    }

    [HarmonyPatch(typeof(Tameable), nameof(Tameable.Interact))]
    static class TameableEIsPet
    {
        static bool Prefix(Tameable __instance, Humanoid user, bool hold, bool alt, ref bool __result)
        {
            if (hold || alt || !__instance.IsTamed() || __instance.m_nview == null || !__instance.m_nview.IsValid())
            {
                return true;
            }

            if (Time.time - __instance.m_lastPetTime <= 1f)
            {
                __result = false;
                return false;
            }

            __instance.m_lastPetTime = Time.time;
            if (__instance.m_petEffect != null)
            {
                __instance.m_petEffect.Create(__instance.transform.position, __instance.transform.rotation);
            }

            if (Game.instance != null)
            {
                Game.instance.IncrementPlayerStat(PlayerStatType.TamedPetting);
            }

            string name = __instance.GetHoverName();
            user.Message(MessageHud.MessageType.Center, name + " " + __instance.m_tameText);
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Tameable), "RPC_Command")]
    static class TameableCommandAnimals
    {
        static bool Prefix(Tameable __instance, long sender, ZDOID characterID, bool message)
        {
            if (__instance.m_monsterAI != null)
            {
                return true;
            }

            if (!TameFollow.Allows(__instance))
            {
                return false;
            }

            GameObject go = ZNetScene.instance != null ? ZNetScene.instance.FindInstance(characterID) : null;
            Player player = go != null ? go.GetComponent<Player>() : null;
            if (player == null)
            {
                return false;
            }

            TameFollow.Toggle(__instance, player, message);
            return false;
        }
    }
}

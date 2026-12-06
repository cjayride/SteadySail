using System;
using System.Collections.Generic;
using BepInEx.Configuration;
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
        static readonly HashSet<int> DockedOnDeck = new HashSet<int>();
        static readonly HashSet<int> PendingAshore = new HashSet<int>();
        static readonly HashSet<int> PendingBoardPets = new HashSet<int>();
        static readonly List<Tameable> Followers = new List<Tameable>(8);
        const float TimeoutSeconds = 120f;
        static Ship LastShip;
        static Ship PendingBoard;
        static float BoardAt;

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
            if (!Plugin.AltUseShipXfer.Value || tame == null || user == null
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
            bool userOn = TameDeck.OnShip(userCh) || Ship.GetLocalShip() != null;

            if (petOn && userOn)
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

            EnsureRpc(tame);
            tame.m_nview.InvokeRPC(Plugin.ShipXferRpc, user.GetZDOID(), (int)mode);
        }

        internal static void EnsureRpc(Tameable tame)
        {
            ZNetView nview = tame != null ? tame.m_nview : null;
            if (nview == null || !nview.IsValid())
            {
                return;
            }

            nview.Unregister(Plugin.ShipXferRpc);
            nview.Register(Plugin.ShipXferRpc, new Action<long, ZDOID, int>((sender, userId, mode) =>
            {
                HandleRpc(tame, userId, mode);
            }));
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
                SetDocked(pet, false);
                Ship ship = TameDeck.GetShip(pet) ?? TameDeck.GetShip(player);
                if (Plugin.DeckSnap.Value && ship != null)
                {
                    SnapOffDeck(pet, player, ship);
                }

                ByCharacter[id] = new Entry { Mode = ShipXferMode.Disembark, Until = until, User = userId };
                tame.m_monsterAI.ResetPatrolPoint();
                tame.m_monsterAI.SetFollowTarget(player.gameObject);
                if (tame.m_nview.GetZDO() != null)
                {
                    tame.m_nview.GetZDO().Set(ZDOVars.s_follow, player.GetPlayerName());
                }

                return;
            }

            if (mode == ShipXferMode.Board && !TameDeck.OnShip(pet))
            {
                bool playerOn = TameDeck.OnShip(player) || Ship.GetLocalShip() != null;
                Ship ship = TameDeck.GetShip(player) ?? Ship.GetLocalShip()
                    ?? TameDeck.FindNearby(player, Plugin.ShipXferRange.Value);

                if (playerOn && ship != null && SnapOnDeck(pet, player, ship))
                {
                    DockAfterBoard(tame);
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

        internal static bool IsDocked(Character ch)
        {
            return ch != null && DockedOnDeck.Contains(ch.GetInstanceID());
        }

        static void SetDocked(Character ch, bool on)
        {
            if (ch == null)
            {
                return;
            }

            int id = ch.GetInstanceID();
            if (on)
            {
                DockedOnDeck.Add(id);
            }
            else
            {
                DockedOnDeck.Remove(id);
            }
        }

        static void DockAfterBoard(Tameable tame)
        {
            if (tame?.m_character == null)
            {
                return;
            }

            SetDocked(tame.m_character, true);
            Sparkle(tame.m_character.transform.position, tame);
        }

        static bool SnapOnDeck(Character pet, Player player, Ship ship)
        {
            Vector3 up = ship.transform.up;
            Vector3 origin = ship.transform.position;
            if (player != null && TameDeck.OnShip(player))
            {
                origin = player.transform.position;
            }

            float ring = 1.4f + (Mathf.Abs(pet.GetInstanceID()) % 4) * 0.7f;
            float angle = (pet.GetInstanceID() & 7) * 45f * Mathf.Deg2Rad;
            Vector3 right = ship.transform.right;
            Vector3 fwd = ship.transform.forward;
            Vector3 spread = (right * Mathf.Cos(angle) + fwd * Mathf.Sin(angle)) * ring;
            Vector3 aim = origin + spread;

            bool found = false;
            float bestScore = float.MinValue;
            Vector3 dest = origin + up * 2f;

            for (int ox = -2; ox <= 2; ox++)
            {
                for (int oz = -2; oz <= 2; oz++)
                {
                    Vector3 sample = aim + right * ox * 0.8f + fwd * oz * 0.8f;
                    Vector3 start = sample + up * 18f;
                    RaycastHit[] hits = Physics.RaycastAll(start, -up, 36f, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < hits.Length; h++)
                    {
                        RaycastHit hit = hits[h];
                        if (!ValidDeckHit(hit, pet, player, ship, up))
                        {
                            continue;
                        }

                        float flat = Vector3.Dot(hit.normal, up);
                        float distAim = HorizontalDist(hit.point, aim, up);
                        float score = hit.point.y + flat * 2f - distAim * 0.2f;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            dest = hit.point + up * 0.6f;
                            found = true;
                        }
                    }
                }
            }

            if (!found)
            {
                return false;
            }

            Warp(pet, dest);
            pet.m_lastAttachBody = null;
            pet.m_lastGroundBody = null;
            pet.m_lastGroundCollider = null;
            pet.TimeoutGroundForce(1.5f);
            return true;
        }

        static bool ValidDeckHit(RaycastHit hit, Character pet, Player player, Ship ship, Vector3 up)
        {
            if (hit.collider == null || Hull.Find(hit.collider) != ship)
            {
                return false;
            }

            if (Vector3.Dot(hit.normal, up) < 0.35f)
            {
                return false;
            }

            string n = hit.collider.name;
            if (n.IndexOf("mast", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("sail", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("rig", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("ladder", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            Transform tr = hit.collider.transform;
            if (pet.transform != null && (tr == pet.transform || tr.IsChildOf(pet.transform)))
            {
                return false;
            }

            if (player.transform != null && (tr == player.transform || tr.IsChildOf(player.transform)))
            {
                return false;
            }

            return true;
        }

        static float HorizontalDist(Vector3 a, Vector3 b, Vector3 up)
        {
            Vector3 delta = a - b;
            delta -= Vector3.Dot(delta, up) * up;
            return delta.magnitude;
        }

        static bool SnapOffDeck(Character pet, Player player, Ship ship)
        {
            Vector3 dest;
            if (player != null && !TameDeck.OnShip(player))
            {
                dest = player.transform.position + player.transform.right * 1.2f;
            }
            else
            {
                Vector3 from = ship.transform.position;
                Vector3 dir = player != null
                    ? player.transform.position - from
                    : pet.transform.position - from;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.05f && player != null)
                {
                    dir = -player.transform.forward;
                    dir.y = 0f;
                }

                if (dir.sqrMagnitude < 0.01f)
                {
                    dir = ship.transform.right;
                }

                dir.Normalize();
                float half = 8f;
                if (ship.m_floatCollider != null)
                {
                    Vector3 ext = ship.m_floatCollider.bounds.extents;
                    half = Mathf.Max(ext.x, ext.z) + 6f;
                }

                dest = from + dir * half;
            }

            float y = dest.y;
            if (ZoneSystem.instance != null)
            {
                y = ZoneSystem.instance.GetSolidHeight(dest);
            }

            dest.y = y + 0.3f;
            Warp(pet, dest);
            pet.m_lastGroundBody = null;
            pet.m_lastGroundCollider = null;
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

        internal static void TickLocalPlayer(Player player)
        {
            if (!Plugin.AltUseShipXfer.Value || player == null)
            {
                return;
            }

            TryHotkey(player);

            Ship now = Ship.GetLocalShip() ?? TameDeck.GetShip(player);
            if (LastShip == null && now != null)
            {
                PendingBoard = now;
                BoardAt = Time.time + 0.7f;
            }
            else if (LastShip != null && now == null)
            {
                PendingBoard = null;
                ReleaseAshore(player, LastShip);
            }

            if (PendingBoard != null && Time.time >= BoardAt)
            {
                Ship ship = PendingBoard;
                PendingBoard = null;
                TransferFollowers(player, ship, ShipXferMode.Board);
                PendingBoardPets.Clear();
            }

            LastShip = now;
        }

        static void TryHotkey(Player local)
        {
            if (Plugin.ShipXferHotkey == null)
            {
                return;
            }

            KeyboardShortcut hotkey = Plugin.ShipXferHotkey.Value;
            if (hotkey.MainKey == KeyCode.None || !HotkeyFired(hotkey))
            {
                return;
            }

            if (Console.IsVisible() || (Chat.instance != null && Chat.instance.HasFocus())
                || Menu.IsVisible())
            {
                return;
            }

            bool aboard = TameDeck.OnShip(local) || Ship.GetLocalShip() != null;
            Ship ship = Ship.GetLocalShip() ?? TameDeck.GetShip(local)
                ?? TameDeck.FindNearby(local, Mathf.Max(Plugin.FollowTransferRange.Value, 12f));

            if (!aboard)
            {
                ArmNearbyToBoard(local, ship);
                return;
            }

            if (ship == null)
            {
                return;
            }

            CollectFollowers(local, ship, ShipXferMode.Board, Followers);
            if (Followers.Count > 0)
            {
                TransferFollowers(local, ship, ShipXferMode.Board);
                PendingBoardPets.Clear();
                return;
            }

            ArmAshore(local, ship);
        }

        static void ArmNearbyToBoard(Player player, Ship ship)
        {
            CollectNearbyTames(player, ship, Followers);
            if (Followers.Count == 0)
            {
                player.Message(MessageHud.MessageType.Center, "No tames nearby to bring aboard");
                return;
            }

            for (int i = 0; i < Followers.Count; i++)
            {
                Tameable tame = Followers[i];
                if (tame == null || tame.m_character == null)
                {
                    continue;
                }

                EnsureRpc(tame);
                PendingBoardPets.Add(tame.m_character.GetInstanceID());
                player.Message(MessageHud.MessageType.Center, tame.GetHoverName() + " — will board when you climb aboard");
                Sparkle(tame.m_character.transform.position, tame);
            }
        }

        static void CollectNearbyTames(Player player, Ship ship, List<Tameable> into)
        {
            into.Clear();
            float range = Plugin.FollowTransferRange != null ? Plugin.FollowTransferRange.Value : 10f;
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || ch.IsPlayer() || !ch.IsTamed())
                {
                    continue;
                }

                Tameable tame = ch.GetComponent<Tameable>();
                if (tame == null || !tame.m_commandable || TameDeck.OnShip(ch))
                {
                    continue;
                }

                Vector3 a = player.transform.position;
                Vector3 b = ch.transform.position;
                a.y = b.y;
                float toPlayer = Vector3.Distance(a, b);
                float toShip = ship != null ? HorizDistToHull(ch.transform.position, ship) : float.MaxValue;
                if (toPlayer <= range || toShip <= range)
                {
                    into.Add(tame);
                }
            }
        }

        static void ArmAshore(Player player, Ship ship)
        {
            CollectOnShip(player, ship, Followers);
            if (Followers.Count == 0)
            {
                player.Message(MessageHud.MessageType.Center, "No tames on this ship");
                return;
            }

            for (int i = 0; i < Followers.Count; i++)
            {
                Tameable tame = Followers[i];
                if (tame == null || tame.m_character == null)
                {
                    continue;
                }

                PendingAshore.Add(tame.m_character.GetInstanceID());
                player.Message(MessageHud.MessageType.Center, tame.GetHoverName() + " — will come ashore when you leave");
                Sparkle(tame.m_character.transform.position, tame);
            }
        }

        static void ReleaseAshore(Player player, Ship ship)
        {
            if (PendingAshore.Count == 0)
            {
                return;
            }

            Followers.Clear();
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || !PendingAshore.Contains(ch.GetInstanceID()))
                {
                    continue;
                }

                Tameable tame = ch.GetComponent<Tameable>();
                if (tame != null)
                {
                    Followers.Add(tame);
                }
            }

            for (int i = 0; i < Followers.Count; i++)
            {
                Tameable tame = Followers[i];
                Request(tame, player, ShipXferMode.Disembark);
                MessageLocal(player, tame, ShipXferMode.Disembark);
            }

            PendingAshore.Clear();
        }

        static void CollectOnShip(Player player, Ship ship, List<Tameable> into)
        {
            into.Clear();
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || ch.IsPlayer() || !ch.IsTamed())
                {
                    continue;
                }

                Tameable tame = ch.GetComponent<Tameable>();
                if (tame == null || !tame.m_commandable)
                {
                    continue;
                }

                if (!TameDeck.OnShip(ch))
                {
                    continue;
                }

                if (IsDocked(ch) || IsFollowing(tame, player) || PendingAshore.Contains(ch.GetInstanceID()))
                {
                    into.Add(tame);
                }
            }
        }

        static void TransferFollowers(Player player, Ship ship, ShipXferMode mode)
        {
            CollectFollowers(player, ship, mode, Followers);
            if (Followers.Count == 0)
            {
                return;
            }

            for (int i = 0; i < Followers.Count; i++)
            {
                Tameable tame = Followers[i];
                if (tame == null)
                {
                    continue;
                }

                Request(tame, player, mode);
                MessageLocal(player, tame, mode);
            }
        }

        static void CollectFollowers(Player player, Ship ship, ShipXferMode mode, List<Tameable> into)
        {
            into.Clear();
            float range = Plugin.FollowTransferRange != null ? Plugin.FollowTransferRange.Value : 10f;
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || ch.IsPlayer() || !ch.IsTamed())
                {
                    continue;
                }

                Tameable tame = ch.GetComponent<Tameable>();
                if (tame == null || !tame.m_commandable)
                {
                    continue;
                }

                bool onShip = TameDeck.OnShip(ch);
                bool marked = PendingBoardPets.Contains(ch.GetInstanceID());
                bool follow = IsFollowing(tame, player);
                if (mode == ShipXferMode.Disembark)
                {
                    if (onShip && (IsDocked(ch) || follow || PendingAshore.Contains(ch.GetInstanceID())))
                    {
                        into.Add(tame);
                    }

                    continue;
                }

                if (onShip)
                {
                    continue;
                }

                if (!follow && !marked)
                {
                    continue;
                }

                Vector3 a = player.transform.position;
                Vector3 b = ch.transform.position;
                a.y = b.y;
                float toPlayer = Vector3.Distance(a, b);
                float toShip = ship != null ? HorizDistToHull(ch.transform.position, ship) : float.MaxValue;
                if (toPlayer <= range || toShip <= range || marked)
                {
                    into.Add(tame);
                }
            }
        }

        static bool IsFollowing(Tameable tame, Player player)
        {
            if (tame.m_monsterAI != null)
            {
                GameObject follow = tame.m_monsterAI.GetFollowTarget();
                if (follow == player.gameObject)
                {
                    return true;
                }
            }

            if (tame.m_nview != null && tame.m_nview.IsValid() && tame.m_nview.GetZDO() != null)
            {
                string name = tame.m_nview.GetZDO().GetString(ZDOVars.s_follow);
                if (!string.IsNullOrEmpty(name) && name == player.GetPlayerName())
                {
                    return true;
                }
            }

            return false;
        }

        static Tameable FindHoverTame(Player player)
        {
            Character creature = player.GetHoverCreature();
            if (creature != null)
            {
                Tameable onCreature = creature.GetComponent<Tameable>();
                if (onCreature != null)
                {
                    return onCreature;
                }
            }

            GameObject hover = player.GetHoverObject();
            if (hover == null)
            {
                return null;
            }

            Tameable tame = hover.GetComponent<Tameable>();
            if (tame != null)
            {
                return tame;
            }

            return hover.GetComponentInParent<Tameable>();
        }

        static bool HotkeyFired(KeyboardShortcut hotkey)
        {
            if (hotkey.IsDown())
            {
                return true;
            }

            if (!Input.GetKeyDown(hotkey.MainKey))
            {
                return false;
            }

            foreach (KeyCode mod in hotkey.Modifiers)
            {
                if (!ModHeld(mod))
                {
                    return false;
                }
            }

            return true;
        }

        static bool ModHeld(KeyCode mod)
        {
            if (mod == KeyCode.LeftAlt || mod == KeyCode.RightAlt || mod == KeyCode.AltGr)
            {
                return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr);
            }

            if (mod == KeyCode.LeftControl || mod == KeyCode.RightControl)
            {
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            }

            if (mod == KeyCode.LeftShift || mod == KeyCode.RightShift)
            {
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }

            return Input.GetKey(mod);
        }

        internal static string HotkeyLabel()
        {
            if (Plugin.ShipXferHotkey == null)
            {
                return "U";
            }

            KeyboardShortcut hotkey = Plugin.ShipXferHotkey.Value;
            if (hotkey.MainKey == KeyCode.None)
            {
                return "unbound";
            }

            return hotkey.ToString().Replace("LeftControl", "Ctrl").Replace("RightControl", "RCtrl")
                .Replace("LeftShift", "Shift").Replace("RightShift", "RShift")
                .Replace("LeftAlt", "Alt").Replace("RightAlt", "RAlt");
        }

        internal static string HoverHint(Tameable tame, Humanoid user)
        {
            if (!Plugin.AltUseShipXfer.Value || tame == null || !tame.IsTamed() || !tame.m_commandable)
            {
                return null;
            }

            string keys = HotkeyLabel();
            Character pet = tame.m_character;
            if (pet != null && TameDeck.OnShip(pet))
            {
                if (PendingAshore.Contains(pet.GetInstanceID()))
                {
                    return "\n[<color=yellow><b>" + keys + "</b></color>] Let ashore when you leave";
                }

                return "\n[<color=yellow><b>" + keys + "</b></color>] Let ashore (teleports when you leave)";
            }

            return "\n[<color=yellow><b>" + keys + "</b></color>] Boards with you — climb aboard";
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

            if (tame.m_character != null)
            {
                Sparkle(tame.m_character.transform.position, tame);
            }
        }

        static readonly string[] SparkPrefabs =
        {
            "vfx_Potion_health_medium",
            "fx_guardstone_permitted_add",
            "vfx_WishbonePing",
            "fx_DvergerMage_Support_start"
        };

        static void Sparkle(Vector3 pos, Tameable tame)
        {
            if (tame != null && tame.m_petEffect != null)
            {
                tame.m_petEffect.Create(pos, Quaternion.identity);
            }

            if (ZNetScene.instance == null)
            {
                return;
            }

            for (int i = 0; i < SparkPrefabs.Length; i++)
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(SparkPrefabs[i]);
                if (prefab == null)
                {
                    continue;
                }

                UnityEngine.Object.Instantiate(prefab, pos + Vector3.up * 0.8f, Quaternion.identity);
                return;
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

            TameShipXfer.EnsureRpc(__instance);
        }
    }

    [HarmonyPatch(typeof(Player), "Update")]
    static class PlayerShipXferHotkey
    {
        static void Postfix(Player __instance)
        {
            if (__instance != Player.m_localPlayer)
            {
                return;
            }

            TameShipXfer.TickLocalPlayer(__instance);
        }
    }

    [HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.GetHoverText))]
    static class HelmBringTamesHint
    {
        static void Postfix(ref string __result)
        {
            if (string.IsNullOrEmpty(__result) || !Plugin.AltUseShipXfer.Value)
            {
                return;
            }

            if (__result.IndexOf("Bring following tames", System.StringComparison.Ordinal) >= 0)
            {
                return;
            }

            __result += "\n[<color=yellow><b>" + TameShipXfer.HotkeyLabel()
                + "</b></color>] Followers board with you / let ashore when you leave";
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

            if (__result.IndexOf("Boards with you", System.StringComparison.Ordinal) >= 0
                || __result.IndexOf("Let ashore", System.StringComparison.Ordinal) >= 0)
            {
                return;
            }

            __result += hint;
        }
    }
}
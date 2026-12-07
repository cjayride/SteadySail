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
            if (!Plugin.AltUseShipXfer.Value || tame == null || user == null || !tame.IsTamed())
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

            if (!InTransferRange(userCh as Player, tame))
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
            if (tame == null || tame.m_character == null)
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
            int id = pet.GetInstanceID();

            if (mode == ShipXferMode.None)
            {
                ByCharacter.Remove(id);
                StopXferFollow(tame);
                return;
            }

            if (player == null)
            {
                return;
            }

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
                StartXferFollow(tame, player);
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
                StartXferFollow(tame, player);
            }
        }

        static void StartXferFollow(Tameable tame, Player player)
        {
            TameFollow.SetFollow(tame, player);
        }

        static void StopXferFollow(Tameable tame)
        {
            TameFollow.SetStay(tame);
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
            Vector3 right = ship.transform.right;
            Vector3 fwd = ship.transform.forward;
            Vector3 origin = ship.transform.position;
            Vector3 center = DeckCenter(ship);
            float half = DeckHalf(ship);
            float petRadius = pet.GetRadius() + 0.35f;
            float lift = Mathf.Max(0.2f, pet.GetHeight() * 0.12f);
            bool playerOn = player != null && TameDeck.OnShip(player);
            float playerH = playerOn ? Vector3.Dot(player.transform.position - origin, up) : 0f;

            int count = 0;
            Vector3[] points = new Vector3[81];
            float[] heights = new float[81];
            for (int ox = -4; ox <= 4; ox++)
            {
                for (int oz = -4; oz <= 4; oz++)
                {
                    if (ox == 0 && oz == 0)
                    {
                        continue;
                    }

                    Vector3 sample = center + right * ox * (half / 4f) + fwd * oz * (half / 4f);
                    Vector3 start = sample + up * 20f;
                    RaycastHit[] hits = Physics.RaycastAll(start, -up, 32f, ~0, QueryTriggerInteraction.Ignore);
                    if (hits == null || hits.Length == 0)
                    {
                        continue;
                    }

                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                    for (int h = 0; h < hits.Length; h++)
                    {
                        RaycastHit hit = hits[h];
                        if (!ValidDeckHit(hit, pet, player, ship, up))
                        {
                            continue;
                        }

                        float ht = Vector3.Dot(hit.point - origin, up);
                        if (playerOn && (ht < playerH - 0.45f || ht > playerH + 1.0f))
                        {
                            continue;
                        }

                        if (count < points.Length)
                        {
                            points[count] = hit.point;
                            heights[count] = ht;
                            count++;
                        }

                        break;
                    }
                }
            }

            if (count == 0)
            {
                return false;
            }

            float deckH = MedianHeight(heights, count);
            if (playerOn)
            {
                deckH = playerH;
            }

            Vector3 aim = playerOn ? player.transform.position : center + fwd * (half * 0.25f);
            bool found = false;
            float bestScore = float.MinValue;
            Vector3 dest = aim;
            for (int i = 0; i < count; i++)
            {
                if (heights[i] < deckH - 0.4f || heights[i] > deckH + 0.85f)
                {
                    continue;
                }

                Vector3 stand = points[i] + up * lift;
                if (Occupied(stand, pet, petRadius, up) || BlockedByRig(stand, pet, player, ship, up))
                {
                    continue;
                }

                float score = -HorizontalDist(stand, aim, up);
                if (score > bestScore)
                {
                    bestScore = score;
                    dest = stand;
                    found = true;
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
            TameFollow.SetStay(pet.GetComponent<Tameable>());
            return true;
        }

        static float MedianHeight(float[] heights, int count)
        {
            float[] copy = new float[count];
            for (int i = 0; i < count; i++)
            {
                copy[i] = heights[i];
            }

            System.Array.Sort(copy);
            return copy[count / 2];
        }

        static Vector3 DeckCenter(Ship ship)
        {
            if (ship.m_floatCollider != null)
            {
                return ship.m_floatCollider.bounds.center;
            }

            return ship.transform.position;
        }

        static float DeckHalf(Ship ship)
        {
            if (ship.m_floatCollider != null)
            {
                Vector3 ext = ship.m_floatCollider.bounds.extents;
                return Mathf.Max(1.5f, Mathf.Min(ext.x, ext.z) * 0.7f);
            }

            return 2.5f;
        }

        static bool Occupied(Vector3 pos, Character ignore, float radius, Vector3 up)
        {
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || ch == ignore)
                {
                    continue;
                }

                if (HorizontalDist(pos, ch.transform.position, up) < radius + ch.GetRadius())
                {
                    return true;
                }
            }

            return false;
        }

        static bool BlockedByRig(Vector3 pos, Character pet, Player player, Ship ship, Vector3 up)
        {
            Collider[] cols = Physics.OverlapSphere(pos + up * 0.7f, 0.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (col == null)
                {
                    continue;
                }

                Transform tr = col.transform;
                if (pet.transform != null && (tr == pet.transform || tr.IsChildOf(pet.transform)))
                {
                    continue;
                }

                if (player != null && player.transform != null
                    && (tr == player.transform || tr.IsChildOf(player.transform)))
                {
                    continue;
                }

                if (Hull.Find(col) == ship && IsMastOrPost(col.name))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsMastOrPost(string n)
        {
            if (string.IsNullOrEmpty(n))
            {
                return false;
            }

            return n.IndexOf("mast", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("sail", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("rig", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("ladder", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("post", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("pole", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("stay", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("spar", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool ValidDeckHit(RaycastHit hit, Character pet, Player player, Ship ship, Vector3 up)
        {
            if (hit.collider == null || Hull.Find(hit.collider) != ship)
            {
                return false;
            }

            if (Vector3.Dot(hit.normal, up) < 0.55f)
            {
                return false;
            }

            if (IsMastOrPost(hit.collider.name))
            {
                return false;
            }

            Transform tr = hit.collider.transform;
            if (pet.transform != null && (tr == pet.transform || tr.IsChildOf(pet.transform)))
            {
                return false;
            }

            if (player != null && player.transform != null
                && (tr == player.transform || tr.IsChildOf(player.transform)))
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
            TameFollow.TryHotkey(player);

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

            if (UiBlocked())
            {
                return;
            }

            Tameable hover = FindHoverTame(local);
            if (hover == null || !hover.IsTamed() || hover.m_character == null)
            {
                return;
            }

            if (!IsMarked(hover.m_character) && !InTransferRange(local, hover))
            {
                local.Message(MessageHud.MessageType.Center, hover.GetHoverName() + " — not within range");
                return;
            }

            ToggleHoverTame(local, hover);
        }

        internal static bool InTransferRange(Player player, Tameable tame)
        {
            if (player == null || tame == null || tame.m_character == null)
            {
                return false;
            }

            float range = Plugin.ShipXferRange != null ? Plugin.ShipXferRange.Value : 24f;
            Vector3 a = player.transform.position;
            Vector3 b = tame.m_character.transform.position;
            a.y = b.y;
            return Vector3.Distance(a, b) <= range;
        }

        static bool IsMarked(Character pet)
        {
            if (pet == null)
            {
                return false;
            }

            int id = pet.GetInstanceID();
            return PendingBoardPets.Contains(id) || PendingAshore.Contains(id)
                || (ByCharacter.TryGetValue(id, out Entry entry) && entry.Mode != ShipXferMode.None);
        }

        static void ToggleHoverTame(Player player, Tameable tame)
        {
            Character pet = tame.m_character;
            int id = pet.GetInstanceID();
            if (IsMarked(pet))
            {
                CancelTame(player, tame);
                return;
            }

            EnsureRpc(tame);
            if (TameDeck.OnShip(pet))
            {
                PendingAshore.Add(id);
                player.Message(MessageHud.MessageType.Center,
                    tame.GetHoverName() + " — will come ashore when you leave");
            }
            else
            {
                PendingBoardPets.Add(id);
                player.Message(MessageHud.MessageType.Center,
                    tame.GetHoverName() + " — will board when you climb aboard");
            }

            Sparkle(pet.transform.position, tame);
        }

        static void CancelTame(Player player, Tameable tame)
        {
            Character pet = tame.m_character;
            int id = pet.GetInstanceID();
            PendingBoardPets.Remove(id);
            PendingAshore.Remove(id);
            ByCharacter.Remove(id);
            Request(tame, player, ShipXferMode.None);
            player.Message(MessageHud.MessageType.Center, tame.GetHoverName() + " — cancelled");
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
            List<Character> all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                Character ch = all[i];
                if (ch == null || ch.IsPlayer() || !ch.IsTamed())
                {
                    continue;
                }

                Tameable tame = ch.GetComponent<Tameable>();
                if (tame == null)
                {
                    continue;
                }

                int id = ch.GetInstanceID();
                bool onShip = TameDeck.OnShip(ch);
                if (mode == ShipXferMode.Disembark)
                {
                    if (onShip && PendingAshore.Contains(id))
                    {
                        into.Add(tame);
                    }

                    continue;
                }

                if (onShip)
                {
                    continue;
                }

                if (PendingBoardPets.Contains(id) && InTransferRange(player, tame))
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

        internal static bool UiBlocked()
        {
            return Console.IsVisible() || (Chat.instance != null && Chat.instance.HasFocus())
                || Menu.IsVisible();
        }

        internal static Tameable FindHoverTame(Player player)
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

        internal static bool HotkeyFired(KeyboardShortcut hotkey)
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
            if (!Plugin.AltUseShipXfer.Value || tame == null || !tame.IsTamed())
            {
                return null;
            }

            Character pet = tame.m_character;
            if (pet != null && !IsMarked(pet))
            {
                Player player = user as Player;
                if (player != null && !InTransferRange(player, tame))
                {
                    return null;
                }
            }

            string keys = HotkeyLabel();
            if (pet != null && IsMarked(pet))
            {
                return "\n[<color=yellow><b>" + keys + "</b></color>] Cancel ship move";
            }

            if (pet != null && TameDeck.OnShip(pet))
            {
                return "\n[<color=yellow><b>" + keys + "</b></color>] Let this one ashore when you leave";
            }

            return "\n[<color=yellow><b>" + keys + "</b></color>] This one boards with you — climb aboard";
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
                + "</b></color>] Look at one tame to board or let ashore (press again to cancel)";
        }
    }

    [HarmonyPatch(typeof(Tameable), nameof(Tameable.GetHoverText))]
    static class TameableShipXferHover
    {
        static void Postfix(Tameable __instance, ref string __result)
        {
            if (!__instance.IsTamed())
            {
                return;
            }

            Player local = Player.m_localPlayer;
            if (local == null)
            {
                return;
            }

            if (TameFollow.Allows(__instance)
                && __result.IndexOf("Follow / Stay", System.StringComparison.Ordinal) < 0)
            {
                __result += "\n[<color=yellow><b>" + TameFollow.HotkeyLabel()
                    + "</b></color>] Follow / Stay";
            }

            string hint = TameShipXfer.HoverHint(__instance, local);
            if (string.IsNullOrEmpty(hint))
            {
                return;
            }

            if (__result.IndexOf("boards with you", System.StringComparison.OrdinalIgnoreCase) >= 0
                || __result.IndexOf("Let this one ashore", System.StringComparison.Ordinal) >= 0
                || __result.IndexOf("Cancel ship move", System.StringComparison.Ordinal) >= 0)
            {
                return;
            }

            __result += hint;
        }
    }
}
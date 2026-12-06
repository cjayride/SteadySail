using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "cjayride.SteadySail";
        public const string PluginName = "Steady Sail";
        public const string PluginVersion = "2.0.0";

        public const string RightShipRpc = "cjay.RightShip";
        public const string ShipXferRpc = "cjay.ShipXfer";

        public static ConfigEntry<float> SettleSeconds;
        public static ConfigEntry<float> MaxUpSpeed;
        public static ConfigEntry<bool> AutoRight;
        public static ConfigEntry<bool> RightWithUse;
        public static ConfigEntry<bool> BlockUpsideDownDamage;
        public static ConfigEntry<bool> KeepTamesOnShip;
        public static ConfigEntry<bool> AltUseShipXfer;
        public static ConfigEntry<KeyboardShortcut> ShipXferHotkey;
        public static ConfigEntry<float> ShipXferRange;
        public static ConfigEntry<float> FollowTransferRange;
        public static ConfigEntry<bool> DeckSnap;
        public static ConfigEntry<float> DeckSnapRange;
        public static ConfigEntry<bool> ConfirmBreakShip;
        public static ConfigEntry<float> FlipRange;

        internal static float Settle;
        internal static float UpCap;

        void Awake()
        {
            SettleSeconds = Config.Bind("General", "Settle seconds", 0.4f,
                "After the sail reaches its new height, keep damping the roll for this many seconds.");
            MaxUpSpeed = Config.Bind("General", "Max upward speed", 1.5f,
                "Upward speed cap, in meters per second, while the sail is moving. Stops the mast shove from launching the hull.");
            AutoRight = Config.Bind("Stability", "Auto-right inverted ships", true,
                "If a hull is upside down, force it upright so it does not sit inverted and take water damage until it dies.");
            RightWithUse = Config.Bind("Stability", "Right ship with E", true,
                "Look at an inverted ship and press Use (E) to flip it upright.");
            BlockUpsideDownDamage = Config.Bind("Stability", "Block upside-down hull damage", true,
                "Skip vanilla upside-down tick damage while the hull is inverted.");
            FlipRange = Config.Bind("Stability", "Right-ship range", 12f,
                "How close you must be to right a ship with E.");
            KeepTamesOnShip = Config.Bind("Tames", "Keep stay tames on ships", true,
                "Tamed animals that are not following will not walk, jump, or chase off a ship. Follow lets them leave after you leave the ship.");
            AltUseShipXfer = Config.Bind("Tames", "Enable ship transfer", true,
                "Following tames within Follow transfer range teleport onto the deck when you board. They stay on deck until you use the hotkey to let them ashore (stepping off the ship alone does not bring them).");
            ShipXferHotkey = Config.Bind("Tames", "Ship transfer hotkey",
                new KeyboardShortcut(KeyCode.U),
                "On the ship: bring following tames onto the deck, or let docked tames ashore. Do not press this on shore — board first and they warp to you.");
            ShipXferRange = Config.Bind("Tames", "Ship transfer range", 24f,
                "Max distance to a hovered tame for the old look-at transfer.");
            FollowTransferRange = Config.Bind("Tames", "Follow transfer range", 10f,
                "Following tames this close to you or the hull teleport with you when you board or leave.");
            DeckSnap = Config.Bind("Tames", "Deck snap", true,
                "Alt+Use warps the tame onto the deck beside you, or off the hull to shore/water. Needed for tall boats.");
            DeckSnapRange = Config.Bind("Tames", "Deck snap hull range", 48f,
                "Unused for boarding when you are already next to the ship; kept for config compatibility.");
            ConfirmBreakShip = Config.Bind("Build", "Confirm hammer break", true,
                "Hammering a ship asks Are you sure you want to break? before it is destroyed.");
            CacheConfig();
            SettleSeconds.SettingChanged += (_, __) => CacheConfig();
            MaxUpSpeed.SettingChanged += (_, __) => CacheConfig();
            new Harmony(PluginGuid).PatchAll();
            Logger.LogInfo("Sail settle, ship righting, and tames-on-deck are active.");
        }

        static void CacheConfig()
        {
            Settle = Mathf.Max(0f, SettleSeconds.Value);
            UpCap = MaxUpSpeed.Value;
        }
    }
}

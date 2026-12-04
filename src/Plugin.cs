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
        public const string PluginVersion = "1.1.0";

        public const string RightShipRpc = "cjay.RightShip";

        public static ConfigEntry<float> SettleSeconds;
        public static ConfigEntry<float> MaxUpSpeed;
        public static ConfigEntry<bool> AutoRight;
        public static ConfigEntry<bool> RightWithUse;
        public static ConfigEntry<bool> BlockUpsideDownDamage;
        public static ConfigEntry<bool> KeepTamesOnShip;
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

using System.Collections.Generic;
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
        public const string PluginVersion = "1.0.2";

        public static ConfigEntry<float> SettleSeconds;
        public static ConfigEntry<float> MaxUpSpeed;

        internal static float Settle;
        internal static float UpCap;

        void Awake()
        {
            SettleSeconds = Config.Bind("General", "Settle seconds", 0.4f,
                "After the sail reaches its new height, keep damping the roll for this many seconds.");
            MaxUpSpeed = Config.Bind("General", "Max upward speed", 1.5f,
                "Upward speed cap, in meters per second, while the sail is moving. Stops the mast shove from launching the hull.");
            CacheConfig();
            SettleSeconds.SettingChanged += (_, __) => CacheConfig();
            MaxUpSpeed.SettingChanged += (_, __) => CacheConfig();
            new Harmony(PluginGuid).PatchAll(typeof(AfterShipPhysics));
            Logger.LogInfo("Sail changes no longer roll or launch the boat.");
        }

        static void CacheConfig()
        {
            Settle = Mathf.Max(0f, SettleSeconds.Value);
            UpCap = MaxUpSpeed.Value;
        }
    }

    [HarmonyPatch(typeof(Ship), nameof(Ship.CustomFixedUpdate))]
    static class AfterShipPhysics
    {
        const float RollKeep = 0.1f;
        static readonly Dictionary<int, float> UntilByShip = new Dictionary<int, float>(8);

        static void Postfix(Ship __instance)
        {
            if (!__instance.m_hasSail)
            {
                return;
            }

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

            Vector3 up = __instance.transform.up;
            Vector3 angular = body.angularVelocity;
            Vector3 yaw = up * Vector3.Dot(angular, up);
            body.angularVelocity = yaw + (angular - yaw) * RollKeep;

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
}

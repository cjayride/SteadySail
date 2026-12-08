using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    internal static class SeneaLNotify
    {
        const string NoticeType = "SeneaLUI.Hud.Notices";

        static MethodInfo _tryAnnounce;
        static MethodInfo _tryMessage;
        static readonly object[] _announce = new object[3];
        static readonly object[] _message = new object[6];

        internal static void TameTransfer(Humanoid user, string text)
        {
            if (user == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            if (user is Player player && player != Player.m_localPlayer)
            {
                return;
            }

            if (TryAnnounce("Tame", text) || TryMessage(text))
            {
                return;
            }

            user.Message(MessageHud.MessageType.Center, text);
        }

        static bool TryAnnounce(string topic, string text)
        {
            MethodInfo method = AnnounceMethod();
            if (method == null)
            {
                return false;
            }

            try
            {
                _announce[0] = null;
                _announce[1] = topic;
                _announce[2] = text;
                return method.Invoke(null, _announce) is bool ok && ok;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static bool TryMessage(string text)
        {
            if (MessageHud.instance == null)
            {
                return false;
            }

            MethodInfo method = MessageMethod();
            if (method == null)
            {
                return false;
            }

            try
            {
                _message[0] = MessageHud.instance;
                _message[1] = MessageHud.MessageType.Center;
                _message[2] = text;
                _message[3] = 0;
                _message[4] = null;
                _message[5] = false;
                return method.Invoke(null, _message) is bool ok && ok;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static MethodInfo AnnounceMethod()
        {
            if (_tryAnnounce != null)
            {
                return _tryAnnounce;
            }

            Type notices = AccessTools.TypeByName(NoticeType);
            _tryAnnounce = notices == null ? null : AccessTools.Method(notices, "TryAnnounce");
            return _tryAnnounce;
        }

        static MethodInfo MessageMethod()
        {
            if (_tryMessage != null)
            {
                return _tryMessage;
            }

            Type notices = AccessTools.TypeByName(NoticeType);
            _tryMessage = notices == null
                ? null
                : AccessTools.Method(notices, "TryMessage",
                    new[]
                    {
                        typeof(MessageHud),
                        typeof(MessageHud.MessageType),
                        typeof(string),
                        typeof(int),
                        typeof(Sprite),
                        typeof(bool)
                    });
            return _tryMessage;
        }
    }
}
using HarmonyLib;
using UnityEngine;

namespace Cjayride.SteadySail
{
    [HarmonyPatch(typeof(Player), "RemovePiece")]
    static class ShipBreakConfirm
    {
        static bool AllowOnce;

        static bool Prefix(Player __instance, ref bool __result)
        {
            if (!Plugin.ConfirmBreakShip.Value || AllowOnce)
            {
                AllowOnce = false;
                return true;
            }

            if (!TryGetTargetPiece(__instance, out Piece piece) || !Hull.IsHullPiece(piece))
            {
                return true;
            }

            if (UnifiedPopup.IsVisible())
            {
                __result = false;
                return false;
            }

            if (!UnifiedPopup.IsAvailable())
            {
                return true;
            }

            UnifiedPopup.Push(new YesNoPopup(
                "Break ship",
                "Are you sure you want to break this ship?",
                () =>
                {
                    AllowOnce = true;
                    __instance.RemovePiece();
                },
                () => { },
                localizeText: false));
            __result = false;
            return false;
        }

        static bool TryGetTargetPiece(Player player, out Piece piece)
        {
            piece = null;
            if (GameCamera.instance == null || player.m_eye == null)
            {
                return false;
            }

            if (!Physics.Raycast(GameCamera.instance.transform.position, GameCamera.instance.transform.forward, out RaycastHit hit, 50f, player.m_removeRayMask))
            {
                return false;
            }

            if (Vector3.Distance(hit.point, player.m_eye.position) >= player.m_maxPlaceDistance)
            {
                return false;
            }

            piece = hit.collider.GetComponentInParent<Piece>();
            return piece != null;
        }
    }
}

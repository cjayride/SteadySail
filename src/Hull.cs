using UnityEngine;

namespace Cjayride.SteadySail
{
    static class Hull
    {
        static readonly string[] HullNames =
        {
            "Raft", "Karve", "VikingShip", "Longship", "CargoShip",
            "Knarr", "Snekke", "Holk", "Drakkar", "AshlandsDrakkar",
            "SnekkeShip_bal"
        };

        internal static Ship Find(Component c)
        {
            if (c == null)
            {
                return null;
            }

            Collider col = c as Collider;
            if (col != null && col.attachedRigidbody != null)
            {
                Ship fromBody = Find(col.attachedRigidbody);
                if (fromBody != null)
                {
                    return fromBody;
                }
            }

            return Find(c.gameObject);
        }

        internal static Ship Find(GameObject go)
        {
            if (go == null)
            {
                return null;
            }

            Ship ship = go.GetComponent<Ship>()
                ?? go.GetComponentInParent<Ship>()
                ?? go.GetComponentInChildren<Ship>();
            if (ship != null)
            {
                return ship;
            }

            Rigidbody body = go.GetComponentInParent<Rigidbody>() ?? go.GetComponent<Rigidbody>();
            if (body != null)
            {
                ship = body.GetComponent<Ship>() ?? body.GetComponentInParent<Ship>() ?? body.GetComponentInChildren<Ship>();
            }

            return ship;
        }

        internal static bool IsHullPiece(Piece piece)
        {
            if (piece == null)
            {
                return false;
            }

            if (piece.GetComponent<Ship>() != null || piece.GetComponentInChildren<Ship>() != null)
            {
                return true;
            }

            Rigidbody body = piece.GetComponent<Rigidbody>();
            if (body != null && body.GetComponent<Ship>() != null)
            {
                return true;
            }

            return NameLooksLikeHull(piece.gameObject.name);
        }

        internal static bool NameLooksLikeHull(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            if (name.IndexOf("shipyard", System.StringComparison.OrdinalIgnoreCase) >= 0
                && name.IndexOf("Ship_bal", System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            for (int i = 0; i < HullNames.Length; i++)
            {
                if (name.IndexOf(HullNames[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

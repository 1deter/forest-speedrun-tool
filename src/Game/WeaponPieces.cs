using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The feathers, teeth and glass stuck on weapons, after a load (T-2511).
    //
    // WHY (IL, tasks/notes/replay-leave-il.md on claude/project-thread-mwyu9h):
    // the last part of a load's late step (LoadStep) makes every piece of each
    // UpgradeViewReceiver's list anew: one on the receiver, one on the held
    // model, one on the bag's. It never clears first. In a Quick load the
    // weapons stay, so each one laid another set over the last, and a piece
    // the loaded state does not have stayed on the weapon.
    //
    // WHAT: once that step is through, a holder keeps its newest pieces, as
    // many as the lists behind it have; older ones go. A holder has no other
    // children (IL: taking a weapon apart removes every one of them).
    // ------------------------------------------------------------------
    public static class WeaponPieces
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// Takes the pieces of before the load off. How many went; -1: the game's lists were not found.
        public static int OlderOff(object inventory)
        {
            IList receivers = Get(inventory, "_upgradeViewReceivers") as IList;
            if (receivers == null) return -1;

            List<Transform> holders = new List<Transform>();
            List<int> wanted = new List<int>();
            for (int i = 0; i < receivers.Count; i++)
            {
                Component r = receivers[i] as Component;
                if (r == null) continue;   // a stand-in that ended itself
                IList list = Get(r, "_currentUpgrades") as IList;
                object count = Get(r, "_upgradeCount");
                // The game makes none for a list shorter than its count: what is there stays.
                int n = HandPlan.PiecesMade(list == null ? 0 : list.Count, count is int ? (int)count : -1);
                Want(holders, wanted, r.transform, n);
                Want(holders, wanted, Get(r, "_mirrorHeld") as Transform, n);
                Want(holders, wanted, Get(r, "_mirrorInventory") as Transform, n);
            }

            int off = 0;
            for (int h = 0; h < holders.Count; h++)
            {
                int extra = HandPlan.OlderPieces(holders[h].childCount, wanted[h]);
                for (int k = 0; k < extra; k++)
                {
                    Transform piece = holders[h].GetChild(0);
                    piece.gameObject.SetActive(false);
                    piece.SetParent(null, false);
                    UnityEngine.Object.Destroy(piece.gameObject);
                }
                off += extra;
            }
            return off;
        }

        // Two receivers can share a holder: it has the pieces of both.
        private static void Want(List<Transform> holders, List<int> wanted, Transform holder, int n)
        {
            if (holder == null) return;
            int at = holders.IndexOf(holder);
            if (at < 0) { holders.Add(holder); wanted.Add(n); }
            else wanted[at] = n < 0 || wanted[at] < 0 ? -1 : wanted[at] + n;
        }

        private static object Get(object of, string field)
        {
            for (Type t = of == null ? null : of.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(field, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(of);
            }
            return null;
        }
    }
}

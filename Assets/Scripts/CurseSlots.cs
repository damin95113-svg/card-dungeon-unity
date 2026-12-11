using System.Collections.Generic;
using UnityEngine;

// Curse cards live in their own 3-slot row to the right of the hand (user 2026-12-10).
// A 4th curse pushes out the oldest one (FIFO). Curses never take a hand slot.
namespace CardDungeon
{
public partial class CardDungeon
{
    public const int CURSE_MAX = 3;
    public const int CHIP_PILE_MAX = 3; /* user: no drop ever spills more than 3 chips at once */
    public List<Holding> curses = new();

    void AddCurse(Holding c)
    {
        if (curses.Count >= CURSE_MAX) { var old = curses[0]; curses.RemoveAt(0); var ic = System.Array.Find(ITEMS, i => i.id == old.edition); Toast("저주가 밀려났다: " + (ic != null ? ic.name : old.edition)); }
        curses.Add(c);
        Debug.Assert(curses.Count <= CURSE_MAX);
    }
}
}

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

public static class SquadSelect
{
    public static void Select(string name)
    {
        if (Find.CurrentMap == null) return;

        List<int> ids = SquadStore.Get(name);
        List<Pawn> pawns = Find.CurrentMap.mapPawns.FreeColonistsSpawned
            .Where(p => ids.Contains(p.thingIDNumber)).ToList();

        if (pawns.Count == 0)
        {
            Messages.Message("Squad " + name + " is empty. Tick pawns in the squad tab and tap Save.",
                MessageTypeDefOf.RejectInput, false);
            return;
        }

        Find.Selector.ClearSelection();
        foreach (Pawn p in pawns) Find.Selector.Select(p, false);
    }
}

public class MainButtonWorker_SquadA : MainButtonWorker
{
    public override void Activate() { SquadSelect.Select("A"); }
}

public class MainButtonWorker_SquadB : MainButtonWorker
{
    public override void Activate() { SquadSelect.Select("B"); }
}
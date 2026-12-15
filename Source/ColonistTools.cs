using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

public class CTSettings : ModSettings
{
    public bool unused;
    public override void ExposeData()
    {
        Scribe_Values.Look(ref unused, "unused", false);
    }
}

public class CTMod : Mod
{
    public static CTSettings S;
    Vector2 scroll;
    Dictionary<int, string> bufs = new Dictionary<int, string>();

    public CTMod(ModContentPack content) : base(content)
    {
        S = GetSettings<CTSettings>();
    }

    public override string SettingsCategory() { return "Colonist Tools"; }

    static void Apply(List<Pawn> pawns)
    {
        for (int k = 0; k < pawns.Count; k++) pawns[k].playerSettings.displayOrder = k;
        Find.ColonistBar.MarkColonistsDirty();
    }

    public override void DoSettingsWindowContents(Rect rect)
    {
        if (Current.ProgramState != ProgramState.Playing || Find.ColonistBar == null)
        {
            Widgets.Label(rect, "Open this screen from inside a loaded game to reorder your colonists.");
            return;
        }

        var pawns = new List<Pawn>();
        foreach (var e in Find.ColonistBar.Entries)
            if (e.pawn != null && e.pawn.playerSettings != null) pawns.Add(e.pawn);

        Widgets.Label(new Rect(rect.x, rect.y, rect.width, 28f),
            "Number = place on the top bar. Use Top, Up, Down, Bottom, or type a place and tap Go.");

        if (Widgets.ButtonText(new Rect(rect.x, rect.y + 30f, 120f, 32f), "Sort A-Z"))
        {
            pawns.Sort((a, b) => string.Compare(a.LabelShort, b.LabelShort, StringComparison.OrdinalIgnoreCase));
            Apply(pawns);
        }
        if (Widgets.ButtonText(new Rect(rect.x + 128f, rect.y + 30f, 120f, 32f), "Reverse"))
        {
            pawns.Reverse();
            Apply(pawns);
        }

        Rect outRect = new Rect(rect.x, rect.y + 68f, rect.width, rect.height - 68f);
        Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, pawns.Count * 84f);

        int from = -1, to = -1;
        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        for (int i = 0; i < pawns.Count; i++)
        {
            float y = i * 84f;
            Pawn p = pawns[i];
            int id = p.thingIDNumber;

            Widgets.Label(new Rect(0f, y + 4f, viewRect.width - 200f, 30f), (i + 1) + ". " + p.LabelShort);

            string buf;
            if (!bufs.TryGetValue(id, out buf) || buf == null) buf = "";
            Widgets.Label(new Rect(viewRect.width - 196f, y + 4f, 56f, 30f), "To #");
            buf = Widgets.TextField(new Rect(viewRect.width - 140f, y + 2f, 56f, 30f), buf);
            bufs[id] = buf;

            if (Widgets.ButtonText(new Rect(viewRect.width - 80f, y + 2f, 76f, 30f), "Go"))
            {
                int n;
                if (int.TryParse(buf, out n))
                {
                    from = i;
                    to = Mathf.Clamp(n, 1, pawns.Count) - 1;
                    bufs[id] = "";
                }
            }

            float bw = (viewRect.width - 12f) / 4f;
            if (i > 0 && Widgets.ButtonText(new Rect(0f, y + 40f, bw, 34f), "Top")) { from = i; to = 0; }
            if (i > 0 && Widgets.ButtonText(new Rect(bw + 4f, y + 40f, bw, 34f), "Up")) { from = i; to = i - 1; }
            if (i < pawns.Count - 1 && Widgets.ButtonText(new Rect(2 * (bw + 4f), y + 40f, bw, 34f), "Down")) { from = i; to = i + 1; }
            if (i < pawns.Count - 1 && Widgets.ButtonText(new Rect(3 * (bw + 4f), y + 40f, bw, 34f), "Bottom")) { from = i; to = pawns.Count - 1; }
        }
        Widgets.EndScrollView();

        if (from >= 0 && to >= 0 && to != from)
        {
            Pawn moved = pawns[from];
            pawns.RemoveAt(from);
            pawns.Insert(to, moved);
            Apply(pawns);
        }
    }
}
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

    public CTMod(ModContentPack content) : base(content)
    {
        S = GetSettings<CTSettings>();
    }

    public override string SettingsCategory() { return "Colonist Tools"; }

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

        Widgets.Label(new Rect(rect.x, rect.y, rect.width, 30f),
            "Tap Up or Down to move a colonist on the top bar:");

        Rect outRect = new Rect(rect.x, rect.y + 36f, rect.width, rect.height - 36f);
        Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, pawns.Count * 40f);

        int moveFrom = -1, moveTo = -1;
        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        for (int i = 0; i < pawns.Count; i++)
        {
            float y = i * 40f;
            Widgets.Label(new Rect(0f, y + 6f, viewRect.width - 180f, 30f), (i + 1) + ". " + pawns[i].LabelShort);
            if (i > 0 && Widgets.ButtonText(new Rect(viewRect.width - 170f, y, 80f, 34f), "Up"))
            {
                moveFrom = i; moveTo = i - 1;
            }
            if (i < pawns.Count - 1 && Widgets.ButtonText(new Rect(viewRect.width - 84f, y, 80f, 34f), "Down"))
            {
                moveFrom = i; moveTo = i + 1;
            }
        }
        Widgets.EndScrollView();

        if (moveFrom >= 0)
        {
            Pawn a = pawns[moveFrom];
            pawns[moveFrom] = pawns[moveTo];
            pawns[moveTo] = a;
            for (int k = 0; k < pawns.Count; k++) pawns[k].playerSettings.displayOrder = k;
            Find.ColonistBar.MarkColonistsDirty();
        }
    }
}
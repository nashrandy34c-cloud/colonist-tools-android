using RimWorld;
using UnityEngine;
using Verse;

public class BtnSettings : ModSettings
{
    public bool showFind = true;
    public bool showOrder = true;
    public bool showSquad = true;
    public bool showSquadA = true;
    public bool showSquadB = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref showFind, "showFind", true);
        Scribe_Values.Look(ref showOrder, "showOrder", true);
        Scribe_Values.Look(ref showSquad, "showSquad", true);
        Scribe_Values.Look(ref showSquadA, "showSquadA", true);
        Scribe_Values.Look(ref showSquadB, "showSquadB", true);
    }
}

public class BtnMod : Mod
{
    public static BtnSettings S;

    public BtnMod(ModContentPack content) : base(content)
    {
        S = GetSettings<BtnSettings>();
    }

    public override string SettingsCategory() { return "Colonist Tools Buttons"; }

    public override void DoSettingsWindowContents(Rect rect)
    {
        var l = new Listing_Standard();
        l.Begin(rect);
        l.Label("Choose which Colonist Tools buttons show on the bottom bar:");
        l.GapLine();
        l.CheckboxLabeled("find", ref S.showFind);
        l.CheckboxLabeled("order", ref S.showOrder);
        l.CheckboxLabeled("squad", ref S.showSquad);
        l.CheckboxLabeled("squad A", ref S.showSquadA);
        l.CheckboxLabeled("squad B", ref S.showSquadB);
        l.End();
    }
}

public class MainButtonWorker_CTFind : MainButtonWorker_ToggleTab
{
    public override bool Visible { get { return BtnMod.S == null || BtnMod.S.showFind; } }
}

public class MainButtonWorker_CTOrder : MainButtonWorker_ToggleTab
{
    public override bool Visible { get { return BtnMod.S == null || BtnMod.S.showOrder; } }
}

public class MainButtonWorker_CTSquad : MainButtonWorker_ToggleTab
{
    public override bool Visible { get { return BtnMod.S == null || BtnMod.S.showSquad; } }
}

public class MainButtonWorker_CTSquadA : MainButtonWorker_SquadA
{
    public override bool Visible { get { return BtnMod.S == null || BtnMod.S.showSquadA; } }
}

public class MainButtonWorker_CTSquadB : MainButtonWorker_SquadB
{
    public override bool Visible { get { return BtnMod.S == null || BtnMod.S.showSquadB; } }
}
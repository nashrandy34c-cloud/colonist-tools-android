using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

public static class Diag
{
    public static int swapCalls, taps, swaps, findDraws;
    public static bool swapPatched;
    public static string error = "";
}

public class CTSettings : ModSettings
{
    public bool swapMode;
    public override void ExposeData()
    {
        Scribe_Values.Look(ref swapMode, "swapMode", false);
    }
}

public class CTMod : Mod
{
    public static CTSettings S;

    public CTMod(ModContentPack content) : base(content)
    {
        S = GetSettings<CTSettings>();
        var h = new Harmony("me.colonisttools");
        try
        {
            h.CreateClassProcessor(typeof(Swap_Patch)).Patch();
            Diag.swapPatched = true;
        }
        catch (Exception e)
        {
            Diag.error = "Swap patch failed: " + e.Message;
            Log.Error("[ColonistTools] " + e);
        }
    }

    public override string SettingsCategory() { return "Colonist Tools"; }

    public override void DoSettingsWindowContents(Rect rect)
    {
        var l = new Listing_Standard();
        l.Begin(rect);
        l.CheckboxLabeled("Tap-to-swap colonists on the colonist bar", ref S.swapMode,
            "When on, tap one colonist then another to swap them. Turn off to avoid accidental swaps.");
        l.GapLine();
        l.Label("Status");
        l.Label("Swap patch applied: " + Diag.swapPatched);
        l.Label("Colonist bar hook called: " + Diag.swapCalls + " times");
        l.Label("Taps seen on colonists: " + Diag.taps + "   Swaps done: " + Diag.swaps);
        l.Label("Find button draws: " + Diag.findDraws);
        if (!Diag.error.NullOrEmpty()) l.Label("Error: " + Diag.error);
        l.End();
    }
}

// ---------- Tap to swap on the colonist bar ----------
[HarmonyPatch(typeof(ColonistBarColonistDrawer), "HandleClicks")]
public static class Swap_Patch
{
    static Pawn first;

    static bool Prefix(object[] __args)
    {
        Diag.swapCalls++;
        if (!CTMod.S.swapMode)
        {
            first = null;
            return true;
        }

        Rect rect = (Rect)__args[0];
        Pawn p = (Pawn)__args[1];

        if (p == first) Widgets.DrawBox(rect.ExpandedBy(2f), 3);

        if (Event.current.type == EventType.MouseDown && Event.current.button == 0
            && rect.Contains(Event.current.mousePosition))
        {
            Diag.taps++;
            Event.current.Use();
            if (first == null) first = p;
            else if (first == p) first = null;
            else
            {
                Swap(first, p);
                first = null;
            }
        }

        if (__args.Length > 3) __args[3] = false;
        return false;
    }

    static void Swap(Pawn a, Pawn b)
    {
        var list = new List<Pawn>();
        foreach (var e in Find.ColonistBar.Entries)
            if (e.pawn != null && e.pawn.playerSettings != null) list.Add(e.pawn);

        int i = list.IndexOf(a), j = list.IndexOf(b);
        if (i < 0 || j < 0) return;
        list[i] = b;
        list[j] = a;
        for (int k = 0; k < list.Count; k++) list[k].playerSettings.displayOrder = k;
        Find.ColonistBar.MarkColonistsDirty();
        Diag.swaps++;
    }
}

// ---------- Find button (no Harmony needed) ----------
public class FindComponent : GameComponent
{
    public FindComponent(Game game) { }

    public override void GameComponentOnGUI()
    {
        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null) return;
        if (Event.current.type == EventType.Repaint) Diag.findDraws++;

        Rect r = new Rect(UI.screenWidth - 100f, 8f, 90f, 30f);
        if (Widgets.ButtonText(r, "Find") && !Find.WindowStack.IsOpen<Dialog_Find>())
            Find.WindowStack.Add(new Dialog_Find());
    }
}

public class Dialog_Find : Window
{
    class Group
    {
        public string label;
        public int count;
        public List<Thing> things = new List<Thing>();
    }

    static readonly string[] CatNames = { "All", "Items", "Buildings", "Creatures" };
    string filter = "";
    Vector2 scroll;
    int cat;
    List<Group> groups = new List<Group>();
    Dictionary<string, int> cycle = new Dictionary<string, int>();

    public override Vector2 InitialSize { get { return new Vector2(430f, 580f); } }

    public Dialog_Find()
    {
        doCloseX = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
        draggable = true;
    }

    public override void PostOpen()
    {
        base.PostOpen();
        Refresh();
    }

    void Refresh()
    {
        groups.Clear();
        Map map = Find.CurrentMap;
        if (map == null) return;
        var dict = new Dictionary<string, Group>();

        foreach (Thing t in map.listerThings.AllThings)
        {
            if (!t.Spawned || t.Position.Fogged(map)) continue;
            ThingCategory c = t.def.category;
            bool ok = cat == 0 ? (c == ThingCategory.Item || c == ThingCategory.Building || c == ThingCategory.Pawn)
                    : cat == 1 ? c == ThingCategory.Item
                    : cat == 2 ? c == ThingCategory.Building
                    : c == ThingCategory.Pawn;
            if (!ok || t.def.mineable) continue;

            string key = t.LabelNoCount;
            Group g;
            if (!dict.TryGetValue(key, out g))
            {
                g = new Group { label = key };
                dict[key] = g;
                groups.Add(g);
            }
            g.things.Add(t);
            g.count += t.stackCount > 0 ? t.stackCount : 1;
        }
        groups.Sort((x, y) => string.Compare(x.label, y.label, StringComparison.OrdinalIgnoreCase));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (Find.CurrentMap == null) { Close(); return; }

        float y = 0f;
        float bw = (inRect.width - 12f) / 4f;
        for (int i = 0; i < CatNames.Length; i++)
        {
            if (Widgets.ButtonText(new Rect(i * (bw + 4f), y, bw, 32f), CatNames[i]) && cat != i)
            {
                cat = i;
                Refresh();
            }
        }
        y += 38f;

        filter = Widgets.TextField(new Rect(0f, y, inRect.width - 90f, 30f), filter);
        if (Widgets.ButtonText(new Rect(inRect.width - 84f, y, 84f, 30f), "Refresh")) Refresh();
        y += 36f;

        var shown = new List<Group>();
        foreach (Group g in groups)
            if (filter.NullOrEmpty() || g.label.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                shown.Add(g);

        Rect outRect = new Rect(0f, y, inRect.width, inRect.height - y);
        Rect viewRect = new Rect(0f, 0f, inRect.width - 18f, shown.Count * 36f);
        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        for (int i = 0; i < shown.Count; i++)
        {
            Group g = shown[i];
            Rect row = new Rect(0f, i * 36f, viewRect.width, 32f);
            if (Widgets.ButtonText(row, g.label + "   x" + g.count))
            {
                int idx;
                cycle.TryGetValue(g.label, out idx);
                Thing target = g.things[idx % g.things.Count];
                cycle[g.label] = idx + 1;
                Close();
                CameraJumper.TryJumpAndSelect(target);
            }
        }
        Widgets.EndScrollView();
    }
}
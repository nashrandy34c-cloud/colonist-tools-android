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

    public override void DoSettingsWindowContents(Rect rect)
    {
        OrderUI.Draw(rect, ref scroll, bufs);
    }
}

public static class OrderUI
{
    static void Apply(List<Pawn> pawns)
    {
        for (int k = 0; k < pawns.Count; k++) pawns[k].playerSettings.displayOrder = k;
        Find.ColonistBar.MarkColonistsDirty();
    }

    public static void Draw(Rect rect, ref Vector2 scroll, Dictionary<int, string> bufs)
    {
        if (Current.ProgramState != ProgramState.Playing || Find.ColonistBar == null)
        {
            Widgets.Label(rect, "Open this from inside a loaded game to reorder your colonists.");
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

// Bottom-bar tab: colonist order
public class MainTabWindow_CTOrder : MainTabWindow
{
    Vector2 scroll;
    Dictionary<int, string> bufs = new Dictionary<int, string>();

    public override Vector2 RequestedTabSize { get { return new Vector2(520f, 640f); } }

    public override void DoWindowContents(Rect inRect)
    {
        OrderUI.Draw(inRect, ref scroll, bufs);
    }
}

// Bottom-bar tab: find things on the map
public class MainTabWindow_CTFind : MainTabWindow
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

    public override Vector2 RequestedTabSize { get { return new Vector2(520f, 640f); } }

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
        if (Find.CurrentMap == null) return;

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

        filter = Widgets.TextField(new Rect(0f, y, inRect.width - 196f, 30f), filter);
        if (Widgets.ButtonText(new Rect(inRect.width - 190f, y, 90f, 30f), "Refresh")) Refresh();
        if (Widgets.ButtonText(new Rect(inRect.width - 96f, y, 96f, 30f), "Z search"))
        {
            Find.MainTabsRoot.EscapePressed();
            Find.WindowStack.Add(new Dialog_MapSearch(Find.CurrentMap));
        }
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
                Find.MainTabsRoot.EscapePressed();
                CameraJumper.TryJumpAndSelect(target);
            }
        }
        Widgets.EndScrollView();
    }
}
using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

public static class SquadStore
{
    static Dictionary<string, List<int>> squads = new Dictionary<string, List<int>>();
    static bool loaded;

    static string FilePath
    {
        get { return System.IO.Path.Combine(GenFilePaths.ConfigFolderPath, "CT_Squads.txt"); }
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        try
        {
            if (!System.IO.File.Exists(FilePath)) return;
            foreach (string line in System.IO.File.ReadAllLines(FilePath))
            {
                int c = line.IndexOf(':');
                if (c <= 0) continue;
                var ids = new List<int>();
                foreach (string s in line.Substring(c + 1).Split(','))
                {
                    int n;
                    if (int.TryParse(s, out n)) ids.Add(n);
                }
                squads[line.Substring(0, c)] = ids;
            }
        }
        catch (Exception e) { Log.Warning("[ColonistTools] could not load squads: " + e.Message); }
    }

    public static List<int> Get(string name)
    {
        Load();
        List<int> l;
        return squads.TryGetValue(name, out l) ? l : new List<int>();
    }

    public static void Set(string name, List<int> ids)
    {
        Load();
        squads[name] = ids;
        try
        {
            var lines = new List<string>();
            foreach (var kv in squads)
                lines.Add(kv.Key + ":" + string.Join(",", kv.Value.ConvertAll(x => x.ToString()).ToArray()));
            System.IO.File.WriteAllLines(FilePath, lines.ToArray());
        }
        catch (Exception e) { Log.Warning("[ColonistTools] could not save squads: " + e.Message); }
    }
}

public class MainTabWindow_CTSquad : MainTabWindow
{
    static readonly string[] SquadNames = { "A", "B", "C", "D" };
    HashSet<int> ticked = new HashSet<int>();
    Vector2 scroll;

    public override Vector2 RequestedTabSize { get { return new Vector2(540f, 700f); } }

    static int Order(Pawn p) { return p.playerSettings != null ? p.playerSettings.displayOrder : 0; }

    static List<Pawn> Colonists()
    {
        var list = new List<Pawn>();
        if (Find.CurrentMap != null) list.AddRange(Find.CurrentMap.mapPawns.FreeColonistsSpawned);
        list.Sort((a, b) => Order(a).CompareTo(Order(b)));
        return list;
    }

    static void SelectPawns(List<Pawn> ps)
    {
        Find.Selector.ClearSelection();
        foreach (Pawn p in ps)
            if (p.Spawned) Find.Selector.Select(p, false);
    }

    static void SetDraft(List<Pawn> ps, bool draft)
    {
        foreach (Pawn p in ps)
            if (p.drafter != null && !p.Downed) p.drafter.Drafted = draft;
    }

    List<Pawn> Ticked(List<Pawn> all)
    {
        return all.FindAll(p => ticked.Contains(p.thingIDNumber));
    }

    List<Pawn> Squad(List<Pawn> all, string name)
    {
        List<int> ids = SquadStore.Get(name);
        return all.FindAll(p => ids.Contains(p.thingIDNumber));
    }

    public override void DoWindowContents(Rect inRect)
    {
        List<Pawn> all = Colonists();
        float w = inRect.width;
        float y = 0f;
        float bw = (w - 8f) / 3f;
        float hw = (w - 4f) / 2f;

        if (Widgets.ButtonText(new Rect(0f, y, bw, 36f), "Select all")) { SelectPawns(all); Close(); }
        if (Widgets.ButtonText(new Rect(bw + 4f, y, bw, 36f), "Draft all")) { SelectPawns(all); SetDraft(all, true); Close(); }
        if (Widgets.ButtonText(new Rect(2f * (bw + 4f), y, bw, 36f), "Undraft all")) { SetDraft(all, false); Close(); }
        y += 42f;

        Widgets.Label(new Rect(0f, y, w, 26f), "Tick colonists below, then:");
        y += 28f;

        if (Widgets.ButtonText(new Rect(0f, y, bw, 32f), "Tick all"))
            foreach (Pawn p in all) ticked.Add(p.thingIDNumber);
        if (Widgets.ButtonText(new Rect(bw + 4f, y, bw, 32f), "Clear ticks")) ticked.Clear();
        if (Widgets.ButtonText(new Rect(2f * (bw + 4f), y, bw, 32f), "Select ticked")) { SelectPawns(Ticked(all)); Close(); }
        y += 36f;

        if (Widgets.ButtonText(new Rect(0f, y, hw, 32f), "Draft ticked"))
        {
            List<Pawn> t = Ticked(all);
            SelectPawns(t);
            SetDraft(t, true);
            Close();
        }
        if (Widgets.ButtonText(new Rect(hw + 4f, y, hw, 32f), "Undraft ticked")) { SetDraft(Ticked(all), false); Close(); }
        y += 40f;

        Widgets.Label(new Rect(0f, y, w, 26f), "Squads: tick pawns, tap Save, then use the squad any time.");
        y += 28f;

        float sw = (w - 96f - 12f) / 4f;
        foreach (string n in SquadNames)
        {
            List<Pawn> members = Squad(all, n);
            Widgets.Label(new Rect(0f, y + 4f, 94f, 28f), "Squad " + n + " (" + members.Count + ")");
            if (Widgets.ButtonText(new Rect(96f, y, sw, 32f), "Save"))
                SquadStore.Set(n, Ticked(all).ConvertAll(p => p.thingIDNumber));
            if (Widgets.ButtonText(new Rect(96f + (sw + 4f), y, sw, 32f), "Select")) { SelectPawns(members); Close(); }
            if (Widgets.ButtonText(new Rect(96f + 2f * (sw + 4f), y, sw, 32f), "Draft"))
            {
                SelectPawns(members);
                SetDraft(members, true);
                Close();
            }
            if (Widgets.ButtonText(new Rect(96f + 3f * (sw + 4f), y, sw, 32f), "Undraft")) { SetDraft(members, false); Close(); }
            y += 36f;
        }
        y += 4f;

        Rect outRect = new Rect(0f, y, w, inRect.height - y);
        Rect viewRect = new Rect(0f, 0f, w - 18f, all.Count * 32f);
        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        for (int i = 0; i < all.Count; i++)
        {
            Pawn p = all[i];
            bool on = ticked.Contains(p.thingIDNumber);
            string label = p.LabelShort + (p.Drafted ? "  (drafted)" : "");
            Widgets.CheckboxLabeled(new Rect(0f, i * 32f, viewRect.width, 30f), label, ref on);
            if (on) ticked.Add(p.thingIDNumber); else ticked.Remove(p.thingIDNumber);
        }
        Widgets.EndScrollView();
    }
}
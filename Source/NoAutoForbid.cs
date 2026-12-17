using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

public class NAFSettings : ModSettings
{
    public bool colonists = true;
    public bool others = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref colonists, "colonists", true);
        Scribe_Values.Look(ref others, "others", true);
    }
}

public class NAFMod : Mod
{
    public static NAFSettings S;

    public NAFMod(ModContentPack content) : base(content)
    {
        S = GetSettings<NAFSettings>();
    }

    public override string SettingsCategory() { return "No Auto Forbid"; }

    public override void DoSettingsWindowContents(Rect rect)
    {
        var l = new Listing_Standard();
        l.Begin(rect);
        l.CheckboxLabeled("My colonists: don't forbid gear dropped when downed or killed", ref S.colonists);
        l.CheckboxLabeled("Enemies and others: don't forbid corpses and loot", ref S.others);
        l.End();
    }
}

[StaticConstructorOnStartup]
public static class NAFInit
{
    static NAFInit()
    {
        new Harmony("me.noautoforbid").PatchAll();
    }
}

public class ForbidState
{
    public Map map;
    public IntVec3 pos;
    public bool player;
    public HashSet<Thing> before = new HashSet<Thing>();
}

public static class NAF
{
    const float Radius = 6f;

    static IEnumerable<Thing> Nearby(Map map, IntVec3 pos)
    {
        foreach (IntVec3 c in GenRadial.RadialCellsAround(pos, Radius, true))
        {
            if (!c.InBounds(map)) continue;
            List<Thing> list = map.thingGrid.ThingsListAt(c);
            for (int i = list.Count - 1; i >= 0; i--) yield return list[i];
        }
    }

    public static ForbidState Snapshot(Pawn p)
    {
        Map map = p.MapHeld;
        if (map == null) return null;

        var s = new ForbidState { map = map, pos = p.PositionHeld, player = p.Faction == Faction.OfPlayer };
        foreach (Thing t in Nearby(map, s.pos))
        {
            CompForbiddable c = t.TryGetComp<CompForbiddable>();
            if (c != null && c.Forbidden) s.before.Add(t);
        }
        return s;
    }

    public static void Release(ForbidState s)
    {
        if (s == null) return;
        if (s.player ? !NAFMod.S.colonists : !NAFMod.S.others) return;

        foreach (Thing t in Nearby(s.map, s.pos))
        {
            CompForbiddable c = t.TryGetComp<CompForbiddable>();
            if (c != null && c.Forbidden && !s.before.Contains(t))
                t.SetForbidden(false, false);
        }
    }
}

// A pawn is downed: the game drops and forbids their gear
[HarmonyPatch(typeof(Pawn), nameof(Pawn.DropAndForbidEverything))]
public static class Drop_Patch
{
    static void Prefix(Pawn __instance, out ForbidState __state)
    {
        __state = NAF.Snapshot(__instance);
    }

    static void Postfix(ForbidState __state)
    {
        NAF.Release(__state);
    }
}

// A pawn dies: the game forbids the corpse and their drops
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
public static class Kill_Patch
{
    static void Prefix(Pawn __instance, out ForbidState __state)
    {
        __state = NAF.Snapshot(__instance);
    }

    static void Postfix(ForbidState __state)
    {
        NAF.Release(__state);
    }
}
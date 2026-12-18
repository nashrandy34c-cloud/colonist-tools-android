using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

public class GizmoSettings : ModSettings
{
    public float size = 52f;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref size, "size", 52f);
    }
}

public class GizmoMod : Mod
{
    public static GizmoSettings S;

    public GizmoMod(ModContentPack content) : base(content)
    {
        S = GetSettings<GizmoSettings>();
    }

    public override string SettingsCategory() { return "Gizmo Size"; }

    public override void DoSettingsWindowContents(Rect rect)
    {
        var l = new Listing_Standard();
        l.Begin(rect);
        l.Label("Size of the small ability icons: " + S.size.ToString("F0") + "  (game default is 36, big buttons are 75)");
        S.size = Mathf.Round(l.Slider(S.size, 36f, 75f));
        if (l.ButtonText("Reset to 52")) S.size = 52f;
        l.End();
    }
}

[StaticConstructorOnStartup]
public static class GizmoSizeInit
{
    static GizmoSizeInit()
    {
        try
        {
            MethodInfo getter = AccessTools.PropertyGetter(typeof(Command), "GetShrunkSize");
            if (getter == null)
            {
                Log.Warning("[ColonistTools] Gizmo size: GetShrunkSize not found");
                return;
            }
            new Harmony("me.colonisttools.gizmosize").Patch(getter,
                prefix: new HarmonyMethod(typeof(ShrunkSize_Patch), nameof(ShrunkSize_Patch.Prefix)));
        }
        catch (Exception e)
        {
            Log.Warning("[ColonistTools] Gizmo size patch failed: " + e.Message);
        }
    }
}

public static class ShrunkSize_Patch
{
    public static bool Prefix(ref float __result)
    {
        __result = GizmoMod.S != null ? GizmoMod.S.size : 36f;
        return false;
    }
}
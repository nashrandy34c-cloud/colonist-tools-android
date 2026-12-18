using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

[StaticConstructorOnStartup]
public static class GrayscaleFixInit
{
    static GrayscaleFixInit()
    {
        try
        {
            MethodInfo m = AccessTools.Method(typeof(GenUI), "DrawTextureWithMaterial",
                new Type[] { typeof(Rect), typeof(Texture), typeof(Material), typeof(Rect) });
            if (m == null)
            {
                Log.Warning("[ColonistTools] Grayscale fix: DrawTextureWithMaterial not found");
                return;
            }
            new Harmony("me.colonisttools.grayscalefix").Patch(m,
                prefix: new HarmonyMethod(typeof(Grayscale_Patch), nameof(Grayscale_Patch.Prefix)));
        }
        catch (Exception e)
        {
            Log.Warning("[ColonistTools] Grayscale fix patch failed: " + e.Message);
        }
    }
}

public static class Grayscale_Patch
{
    static bool IsGrayscale(Material mat)
    {
        if (mat == null) return false;
        try
        {
            if (mat == TexUI.GrayscaleGUI) return true;
            Shader sh = mat.shader;
            return sh != null && sh.name != null
                && sh.name.IndexOf("Grayscale", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch { return false; }
    }

    public static bool Prefix(Rect rect, Texture texture, Material material, Rect texCoords)
    {
        if (texture == null || !IsGrayscale(material)) return true;
        if (Event.current.type != EventType.Repaint) return false;

        if (texCoords.width <= 0f || texCoords.height <= 0f) texCoords = new Rect(0f, 0f, 1f, 1f);

        Color prev = GUI.color;
        GUI.color = new Color(prev.r * 0.55f, prev.g * 0.55f, prev.b * 0.55f, prev.a);
        GUI.DrawTextureWithTexCoords(rect, texture, texCoords);
        GUI.color = prev;
        return false;
    }
}
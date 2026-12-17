using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

[StaticConstructorOnStartup]
public static class RitualRolesInit
{
    static RitualRolesInit()
    {
        try
        {
            Type widgetType = AccessTools.TypeByName("PawnPsychicRitualRoleSelectionWidget");
            if (widgetType == null)
            {
                Log.Warning("[ColonistTools] Ritual roles: widget type not found");
                return;
            }
            // The method is declared on a shared base class, so walk up to find it
            MethodBase target = null;
            for (Type t = widgetType; t != null && target == null; t = t.BaseType)
                target = AccessTools.DeclaredMethod(t, "TryAssignAnyRole");
            if (target == null)
            {
                Log.Warning("[ColonistTools] Ritual roles: TryAssignAnyRole not found");
                return;
            }
            new Harmony("me.colonisttools.ritualroles").Patch(target,
                prefix: new HarmonyMethod(typeof(TapRole_Patch), nameof(TapRole_Patch.Prefix)));
            Log.Message("[ColonistTools] Ritual roles patch installed");
        }
        catch (Exception e)
        {
            Log.Warning("[ColonistTools] Ritual roles patch failed: " + e.Message);
        }
    }
}

// A tap on a pawn normally assigns "the first role with room" (always chanter).
// Instead, show a menu of roles.
public static class TapRole_Patch
{
    static object Call(object o, string name, params object[] args)
    {
        MethodInfo m = AccessTools.Method(o.GetType(), name);
        if (m == null) throw new MissingMethodException(o.GetType().Name + "." + name);
        return m.Invoke(o, args);
    }

    static int MaxCountOf(object role)
    {
        PropertyInfo pi = AccessTools.Property(role.GetType(), "MaxCount");
        if (pi == null) return -1;
        object v = pi.GetValue(role, null);
        return v is int ? (int)v : -1;
    }

    public static bool Prefix(object __instance, Pawn p, ref bool __result)
    {
        if (__instance == null || p == null) return true;
        if (__instance.GetType().Name != "PawnPsychicRitualRoleSelectionWidget") return true;
        Log.Message("[ColonistTools] Ritual tap reached");
        try
        {
            FieldInfo f = AccessTools.Field(__instance.GetType(), "psychicRitualAssignments");
            object a = f == null ? null : f.GetValue(__instance);
            if (a == null)
            {
                Log.Warning("[ColonistTools] Ritual roles: assignments not found");
                return true;
            }

            var options = new List<FloatMenuOption>();
            object dict = AccessTools.Property(a.GetType(), "RoleAssignments").GetValue(a, null);

            foreach (object item in (IEnumerable)dict)
            {
                object role = item.GetType().GetProperty("Key").GetValue(item, null);
                Def roleDef = role as Def;
                string why = Call(a, "PawnNotAssignableReason", p, role) as string;
                int count = (int)Call(a, "RoleAssignedCount", role);
                int max = MaxCountOf(role);
                string name = roleDef != null ? roleDef.LabelCap.Resolve() : role.ToString();
                string label = name + " (" + count + (max > 0 ? "/" + max : "") + ")";

                if (!string.IsNullOrEmpty(why))
                {
                    options.Add(new FloatMenuOption(label + ": " + why, null));
                    continue;
                }

                object r = role;
                options.Add(new FloatMenuOption(label, () => Assign(__instance, a, p, r)));
            }

            if (!(bool)Call(a, "Required", p))
            {
                options.Add(new FloatMenuOption("Spectate", () =>
                {
                    Call(a, "TryAssignSpectate", p, null);
                    Refresh(__instance);
                }));
                options.Add(new FloatMenuOption("Remove from ritual", () =>
                {
                    Call(a, "RemoveParticipant", p);
                    Refresh(__instance);
                }));
            }

            Find.WindowStack.Add(new FloatMenu(options));
            __result = true;
            return false;
        }
        catch (Exception e)
        {
            Log.Warning("[ColonistTools] Ritual roles menu failed, using normal behaviour: " + e.Message);
            return true;
        }
    }

    static void Assign(object widget, object a, Pawn pawn, object role)
    {
        try
        {
            int max = MaxCountOf(role);
            int count = (int)Call(a, "RoleAssignedCount", role);
            if (max > 0 && count >= max)
            {
                bool already = false;
                Pawn occupant = null;
                foreach (object o in (IEnumerable)Call(a, "AssignedPawns", role))
                {
                    Pawn q = o as Pawn;
                    if (q == pawn) already = true;
                    else if (occupant == null) occupant = q;
                }
                if (!already && occupant != null)
                {
                    bool ok = (bool)Call(a, "TryAssignSpectate", occupant, null);
                    if (!ok) Call(a, "RemoveParticipant", occupant);
                }
            }

            MethodInfo ta = AccessTools.Method(a.GetType(), "TryAssign");
            ParameterInfo[] ps = ta.GetParameters();
            object[] args = new object[ps.Length];
            args[0] = pawn;
            args[1] = role;
            args[2] = Activator.CreateInstance(ps[2].ParameterType.GetElementType());
            if (ps.Length > 3) args[3] = ContextValue(ps[3].ParameterType);
            ta.Invoke(a, args);
            Refresh(widget);
        }
        catch (Exception e)
        {
            Log.Warning("[ColonistTools] Ritual roles assign failed: " + e.Message);
        }
    }

    static object ContextValue(Type t)
    {
        try { return Enum.Parse(t, "Dialog_BeginPsychicRitual"); }
        catch { return Activator.CreateInstance(t); }
    }

    static void Refresh(object widget)
    {
        MethodInfo m = AccessTools.Method(widget.GetType(), "Notify_AssignmentsChanged");
        if (m != null) m.Invoke(widget, null);
    }
}
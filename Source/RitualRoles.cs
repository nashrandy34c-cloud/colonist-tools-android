using System.Collections.Generic;
using System.Linq;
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
            MethodBase target = AccessTools.Method(typeof(PawnPsychicRitualRoleSelectionWidget), "TryAssignAnyRole");
            if (target == null)
            {
                Log.Warning("[ColonistTools] Ritual roles: TryAssignAnyRole not found");
                return;
            }
            new Harmony("me.colonisttools.ritualroles").Patch(target,
                prefix: new HarmonyMethod(typeof(TapRole_Patch), nameof(TapRole_Patch.Prefix)));
        }
        catch (System.Exception e)
        {
            Log.Warning("[ColonistTools] Ritual roles patch failed: " + e.Message);
        }
    }
}

// A tap on a pawn normally assigns "the first role with room" (always chanter).
// Instead, show a menu of roles.
public static class TapRole_Patch
{
    public static bool Prefix(object __instance, Pawn p, ref bool __result)
    {
        var widget = __instance as PawnPsychicRitualRoleSelectionWidget;
        if (widget == null || p == null) return true;

        PsychicRitualRoleAssignments a = widget.psychicRitualAssignments;
        var options = new List<FloatMenuOption>();

        foreach (var kv in a.RoleAssignments)
        {
            PsychicRitualRoleDef role = kv.Key;
            string why = a.PawnNotAssignableReason(p, role);
            int count = a.RoleAssignedCount(role);
            int max = role.MaxCount;
            string label = role.LabelCap.Resolve() + " (" + count + (max > 0 ? "/" + max : "") + ")";

            if (!string.IsNullOrEmpty(why))
            {
                options.Add(new FloatMenuOption(label + ": " + why, null));
                continue;
            }

            PsychicRitualRoleDef r = role;
            options.Add(new FloatMenuOption(label, () => Assign(widget, a, p, r)));
        }

        if (!a.Required(p))
        {
            options.Add(new FloatMenuOption("Spectate", () =>
            {
                a.TryAssignSpectate(p, null);
                Refresh(widget);
            }));
            options.Add(new FloatMenuOption("Remove from ritual", () =>
            {
                a.RemoveParticipant(p);
                Refresh(widget);
            }));
        }

        Find.WindowStack.Add(new FloatMenu(options));
        __result = true;
        return false;
    }

    static void Assign(PawnPsychicRitualRoleSelectionWidget w, PsychicRitualRoleAssignments a, Pawn pawn, PsychicRitualRoleDef role)
    {
        int max = role.MaxCount;
        if (max > 0 && a.RoleAssignedCount(role) >= max && !a.AssignedPawns(role).Contains(pawn))
        {
            Pawn occupant = a.AssignedPawns(role).FirstOrDefault(x => x != pawn);
            if (occupant != null && !a.TryAssignSpectate(occupant, null))
                a.RemoveParticipant(occupant);
        }

        PsychicRitualRoleDef.Reason reason;
        a.TryAssign(pawn, role, out reason, PsychicRitualRoleDef.Context.Dialog_BeginPsychicRitual);
        Refresh(w);
    }

    static void Refresh(object widget)
    {
        MethodInfo m = AccessTools.Method(widget.GetType(), "Notify_AssignmentsChanged");
        if (m != null) m.Invoke(widget, null);
    }
}
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ColonistToolsBulk
{
    public class MainTabWindow_CTWorkPlus : MainTabWindow_Work
    {
        public override void DoWindowContents(Rect rect)
        {
            base.DoWindowContents(rect);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            if (Widgets.ButtonText(new Rect(rect.width - 110f, 2f, 105f, 32f), "Set all"))
            {
                PickJob();
            }
        }

        private static void PickJob()
        {
            var options = new List<FloatMenuOption>();
            foreach (WorkTypeDef def in DefDatabase<WorkTypeDef>.AllDefsListForReading
                .Where(d => d.visible)
                .OrderByDescending(d => d.naturalPriority))
            {
                WorkTypeDef job = def;
                options.Add(new FloatMenuOption(job.labelShort.CapitalizeFirst(), () => PickNumber(job)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void PickNumber(WorkTypeDef job)
        {
            var options = new List<FloatMenuOption>();
            for (int i = 0; i <= 4; i++)
            {
                int priority = i;
                string text = priority == 0 ? "Off" : priority.ToString();
                options.Add(new FloatMenuOption(text, () => SetAll(job, priority)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void SetAll(WorkTypeDef job, int priority)
        {
            // Numbers only work when manual priorities are on
            bool turnOnManual = !Current.Game.playSettings.useWorkPriorities;
            Current.Game.playSettings.useWorkPriorities = true;

            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonists)
                {
                    if (pawn.workSettings == null || !pawn.workSettings.EverWork) continue;
                    if (turnOnManual) pawn.workSettings.Notify_UseWorkPrioritiesChanged();
                    if (pawn.WorkTypeIsDisabled(job)) continue;
                    pawn.workSettings.SetPriority(job, priority);
                }
            }
        }
    }
}

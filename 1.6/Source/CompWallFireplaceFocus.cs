using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ReBuildDoorsAndCorners
{
    public class WallFireplaceFocus : ThingWithComps
    {
        public ThingWithComps Fireplace;
    }

    public class CompWallFireplaceFocus : ThingComp
    {
        private WallFireplaceFocus focus;

        private CompMeditationFocus Meditation => focus?.GetComp<CompMeditationFocus>();

        public override void PostExposeData()
        {
            Scribe_Deep.Look(ref focus, "wallFireplaceFocus");
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            WallFireplace.GetFrontCells(parent.Position, parent.Rotation, out var first, out var second);
            if (!first.InBounds(parent.Map) || !second.InBounds(parent.Map) || focus?.Spawned == true)
            {
                return;
            }

            if (focus == null || focus.Destroyed)
            {
                focus = (WallFireplaceFocus)ThingMaker.MakeThing(RB_DefOf.RB_OverwallFireplaceFocus);
            }

            focus.Fireplace = parent;
            focus.Position = first;
            focus.Rotation = parent.Rotation;
            focus.SpawnSetup(parent.Map, respawningAfterLoad);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode)
        {
            if (focus?.Spawned == true)
            {
                focus.DeSpawn();
            }
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            if (focus != null && !focus.Destroyed)
            {
                focus.Destroy();
            }
            focus = null;
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            Meditation?.PostDrawExtraSelectionOverlays();
        }

        public override string CompInspectStringExtra()
        {
            return Meditation?.CompInspectStringExtra();
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
        {
            return Meditation?.SpecialDisplayStats();
        }
    }
}

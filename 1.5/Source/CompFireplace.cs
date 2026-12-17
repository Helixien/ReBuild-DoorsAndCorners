using RimWorld;
using Verse;

namespace ReBuildDoorsAndCorners
{
    public class CompFireplace : ThingComp
    {
        private const int HeatPushInterval = 60;

        public bool enabled = true;

        public CompProperties_HeatPusher Props => (CompProperties_HeatPusher)props;

        protected CompRefuelable refuelableComp;

        public bool ShouldPushHeatNow => CanPushHeat(out _);

        private bool CanPushHeat(out Room room)
        {
            room = null;
            if (!enabled || !parent.SpawnedOrAnyParentSpawned || (refuelableComp != null && !refuelableComp.HasFuel))
            {
                return false;
            }

            if (parent.def == RB_DefOf.RB_OverwallFireplace)
            {
                if (!parent.Spawned)
                {
                    return false;
                }

                WallFireplace.GetFrontCells(parent.Position, parent.Rotation, out var first, out var second);
                room = WallFireplace.GetHeatedRoom(parent.Map, first, second);
                if (room == null)
                {
                    return false;
                }
            }

            float temperature = room?.Temperature ?? parent.AmbientTemperature;
            return temperature > Props.heatPushMinTemperature && temperature < Props.heatPushMaxTemperature;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            refuelableComp = parent.GetComp<CompRefuelable>();
        }

        public override void CompTick()
        {
            base.CompTick();
            if (parent.IsHashIntervalTick(HeatPushInterval))
            {
                PushHeat(Props.heatPerSecond);
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            PushHeat(Props.heatPerSecond * (GenTicks.TickRareInterval / (float)HeatPushInterval));
        }

        private void PushHeat(float energy)
        {
            if (!CanPushHeat(out var room))
            {
                return;
            }

            if (room != null)
            {
                // Heat only the room we measured, even when the wall borders another room.
                float remaining = (Props.heatPushMaxTemperature - room.Temperature) * room.CellCount;
                room.PushHeat(System.Math.Min(energy, remaining));
                return;
            }

            // The freestanding fireplace retains its original cell-based heating.
            GenTemperature.PushHeat(parent.PositionHeld + parent.Rotation.FacingCell, parent.MapHeld, energy);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref enabled, "enabled", defaultValue: true);
        }
    }
}

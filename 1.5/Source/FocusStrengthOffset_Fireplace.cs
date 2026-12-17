using RimWorld;
using Verse;

namespace ReBuildDoorsAndCorners
{
    public class FocusStrengthOffset_FireplaceLit : FocusStrengthOffset_Lit
    {
        public override bool CanApply(Thing parent, Pawn user)
        {
            return IsLit(parent);
        }

        internal static bool IsLit(Thing flame)
        {
            if (flame == null || !flame.Spawned)
            {
                return false;
            }

            // VEF puts the light on a separate thing. Use the same fire state as the burning graphic.
            return flame.TryGetComp<CompFireplace>() != null
                ? flame.TryGetComp<CompRefuelable>()?.HasFuel == true
                : flame.TryGetComp<CompGlower>()?.Glows == true;
        }
    }

    public class FocusStrengthOffset_NearbyFlames : FocusStrengthOffset_BuildingDefs
    {
        // The wall itself has no room. Measure range and room membership at the flame on either end.
        private static IntVec3 FlameCell(Thing flame)
        {
            return flame.def == RB_DefOf.RB_OverwallFireplace
                ? flame.Position + flame.Rotation.FacingCell
                : flame.Position;
        }

        public override bool CanApply(Thing parent, Pawn user)
        {
            // GetOffset counts eligible flames. Avoid a second search for every focus calculation.
            return FocusStrengthOffset_FireplaceLit.IsLit(parent);
        }

        public override int BuildingCount(Thing parent)
        {
            NearbyBonus(parent, out int count);
            return count;
        }

        public override float GetOffset(Thing parent, Pawn user)
        {
            return NearbyBonus(parent, out _);
        }

        private float NearbyBonus(Thing parent, out int count, bool drawLinks = false)
        {
            count = 0;
            if (maxBuildings <= 0 || !FocusStrengthOffset_FireplaceLit.IsLit(parent))
            {
                return 0f;
            }

            Map map = parent.Map;
            IntVec3 origin = FlameCell(parent);
            Room room = origin.InBounds(map) ? origin.GetRoom(map) : null;
            if (room == null)
            {
                return 0f;
            }

            float bonus = 0f;
            // Each building appears once in the def list, even when it occupies multiple tiles.
            foreach (var entry in defs)
            {
                if (entry?.building == null)
                {
                    continue;
                }

                foreach (var other in map.listerThings.ThingsOfDef(entry.building))
                {
                    if (other == parent)
                    {
                        continue;
                    }

                    IntVec3 cell = FlameCell(other);
                    if (!cell.InHorDistOf(origin, radius) || !cell.InBounds(map) ||
                        cell.GetRoom(map) != room || !FocusStrengthOffset_FireplaceLit.IsLit(other))
                    {
                        continue;
                    }

                    if (drawLinks)
                    {
                        GenDraw.DrawLineBetween(parent.TrueCenter(), other.TrueCenter(), SimpleColor.Green, 0.2f);
                    }
                    bonus += entry.offset;
                    if (++count >= maxBuildings)
                    {
                        return bonus;
                    }
                }
            }
            return bonus;
        }

        public override void PostDrawExtraSelectionOverlays(Thing parent, Pawn user)
        {
            if (drawRingRadius)
            {
                GenDraw.DrawRadiusRing(FlameCell(parent), radius, PlaceWorker_MeditationOffsetBuildingsNear.RingColor);
            }
            NearbyBonus(parent, out _, drawLinks: true);
        }
    }
}

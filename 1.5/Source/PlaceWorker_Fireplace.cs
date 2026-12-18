using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VanillaFurnitureExpanded;
using Verse;

namespace ReBuildDoorsAndCorners
{
    internal static class WallFireplace
    {
        internal static AcceptanceReport BlockedReport => "RE.MustPlaceHeaterWithFreeSpaces".Translate();

        internal static bool BlocksOpening(BuildableDef def)
        {
            return def is ThingDef building && building.category == ThingCategory.Building &&
                   (building.passability == Traversability.Impassable || building.IsDoor);
        }

        internal static void GetFrontCells(IntVec3 center, Rot4 rot, out IntVec3 first, out IntVec3 second)
        {
            first = center + rot.FacingCell;
            second = first + IntVec3.East.RotatedBy(rot);
        }

        internal static bool IsOpen(IntVec3 cell, Map map)
        {
            return cell.InBounds(map) && !cell.Impassable(map) && cell.GetDoor(map) == null;
        }

        internal static Room GetHeatedRoom(Map map, IntVec3 first, IntVec3 second)
        {
            if (!IsOpen(first, map) || !IsOpen(second, map))
            {
                return null;
            }

            Room room = first.GetRoom(map);
            if (room == null || room.IsDoorway || room.UsesOutdoorTemperature || room != second.GetRoom(map))
            {
                return null;
            }
            return room;
        }
    }

    public class PlaceWorker_FireplaceGlowRadius : PlaceWorker
    {
        private static readonly Color RingColor = new Color(0.8f, 0.8f, 0.4f);
        private const float RadiusOffset = -2.1f;

        public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null)
        {
            if (thing != null)
            {
                return;
            }

            var glower = def.GetCompProperties<CompProperties_GlowerExtended>();
            var option = glower?.colorOptions?.FirstOrDefault();
            if (option == null)
            {
                return;
            }

            IntVec3 origin = glower.spawnGlowerInFacedCell ? center + rot.FacingCell : center;
            float radius = option.glowRadius + RadiusOffset;
            if (radius > 0f && origin.InBounds(Find.CurrentMap))
            {
                GenDraw.DrawRadiusRing(origin, radius, RingColor);
            }
        }
    }

    public class PlaceWorker_Fireplace : PlaceWorker
    {
        public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null)
        {
            WallFireplace.GetFrontCells(center, rot, out var first, out var second);
            GenDraw.DrawFieldEdges(new List<IntVec3> { first, second }, GenTemperature.ColorSpotHot);
            Room room = WallFireplace.GetHeatedRoom(Find.CurrentMap, first, second);
            if (room != null)
            {
                GenDraw.DrawFieldEdges(room.Cells.ToList(), GenTemperature.ColorRoomHot);
            }
        }

        public override AcceptanceReport AllowsPlacing(BuildableDef def, IntVec3 center, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
        {
            foreach (var cell in GenAdj.OccupiedRect(center, rot, def.Size))
            {
                var wall = cell.InBounds(map) ? cell.GetEdifice(map) : null;
                if (wall == null || wall == thingToIgnore || wall is Frame || !wall.def.IsWall())
                {
                    return "RE.FireplaceRequiresTwoWalls".Translate();
                }

                foreach (var existing in cell.GetThingList(map))
                {
                    if (existing != thingToIgnore && existing != thing &&
                        GenConstruct.BuiltDefOf(existing.def) == RB_DefOf.RB_OverwallFireplace)
                    {
                        return "RE.FireplaceAlreadyOnWall".Translate();
                    }
                }
            }

            WallFireplace.GetFrontCells(center, rot, out var first, out var second);
            if (!CanFace(first, map, thingToIgnore) || !CanFace(second, map, thingToIgnore))
            {
                return WallFireplace.BlockedReport;
            }
            return true;
        }

        private static bool CanFace(IntVec3 cell, Map map, Thing thingToIgnore)
        {
            if (!cell.InBounds(map))
            {
                return false;
            }

            foreach (var thing in cell.GetThingList(map))
            {
                if (thing != thingToIgnore && WallFireplace.BlocksOpening(GenConstruct.BuiltDefOf(thing.def)))
                {
                    return false;
                }
            }
            return true;
        }
    }
}

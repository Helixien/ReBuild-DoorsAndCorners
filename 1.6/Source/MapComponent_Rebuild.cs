using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ReBuildDoorsAndCorners
{
    public class MapComponent_Rebuild : MapComponent
    {
        public HashSet<CompGlassWall> glassWalls = new HashSet<CompGlassWall>();
        public HashSet<IntVec3> cellsNearbyGlassWalls = new HashSet<IntVec3>();
        public MapComponent_Rebuild(Map map) : base(map)
        {
        }


        public bool regenerate;
        public HashSet<IntVec3> cellsToRegenerate = new();
        public override void MapComponentUpdate()
        {
            base.MapComponentUpdate();
            if (regenerate)
            {
                regenerate = false;
                foreach (var cell in cellsToRegenerate)
                {
                    map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Roofs);
                    map.glowGrid.DirtyCell(cell);
                }
                cellsToRegenerate.Clear();
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            map.events.BuildingSpawned += NotifyBlockerChanged;
            map.events.BuildingDespawned += NotifyBlockerChanged;
            map.events.DoorOpened += NotifyBlockerChanged;
            map.events.DoorClosed += NotifyBlockerChanged;
            BuildCellsCache();
        }

        private void NotifyBlockerChanged(Building building)
        {
            if (!building.def.blockLight || glassWalls.Count == 0)
                return;

            var area = building.OccupiedRect();
            foreach (var wall in glassWalls)
            {
                if (wall.Props.naturalLightRadius is float radius && area.ClosestDistSquaredTo(wall.parent.Position) <= radius * radius)
                {
                    BuildCellsCache();
                    return;
                }
            }
        }

        private bool BlocksDaylight(IntVec3 cell)
        {
            var building = map.edificeGrid[cell];
            return building != null && building.def.blockLight && !(building is Building_Door door && door.Open);
        }

        private bool HasDaylightPath(IntVec3 cell, IntVec3 target)
        {
            int dx = target.x - cell.x;
            int dz = target.z - cell.z;
            var stepX = new IntVec3(Math.Sign(dx), 0, 0);
            var stepZ = new IntVec3(0, 0, Math.Sign(dz));
            int nextX = dx == 0 ? int.MaxValue : 0;
            int nextZ = dz == 0 ? int.MaxValue : 0;

            while (cell != target)
            {
                bool moveX = nextX <= nextZ;
                bool moveZ = nextZ <= nextX;
                if (moveX && moveZ && BlocksDaylight(cell + stepX) && BlocksDaylight(cell + stepZ))
                    return false;

                if (moveX)
                {
                    cell += stepX;
                    nextX += Math.Abs(dz);
                }
                if (moveZ)
                {
                    cell += stepZ;
                    nextZ += Math.Abs(dx);
                }
                if (BlocksDaylight(cell))
                    return false;
            }
            return true;
        }

        public void BuildCellsCache()
        {
            var oldCells = cellsNearbyGlassWalls;
            cellsNearbyGlassWalls = new HashSet<IntVec3>();
            foreach (var wall in glassWalls)
            {
                var source = wall.parent.Position;
                if (wall.Props.naturalLightRadius is float radius && wall.parent.OccupiedRect().ExpandedBy(1).EdgeCells
                    .Any(x => !x.InBounds(map) || !x.Roofed(map) && HasDaylightPath(source, x)))
                {
                    foreach (var cell in GenRadial.RadialCellsAround(source, radius, true))
                    {
                        if (cell.InBounds(map) && cell.Roofed(map) && HasDaylightPath(source, cell))
                        {
                            cellsNearbyGlassWalls.Add(cell);
                        }
                    }
                }
            }

            oldCells.SymmetricExceptWith(cellsNearbyGlassWalls);
            if (oldCells.Count > 0)
            {
                cellsToRegenerate.UnionWith(oldCells);
                regenerate = true;
            }
        }
    }
}

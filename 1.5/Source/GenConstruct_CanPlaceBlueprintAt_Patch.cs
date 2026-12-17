using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;

namespace ReBuildDoorsAndCorners
{
    [HarmonyPatch]
    internal static class GenConstruct_CanPlaceBlueprintAt_Patch
    {
        // Patch the shared validation method, including on versions that use the older entry point.
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(GenConstruct), "CanPlaceBlueprintAt_NewTemp")
                ?? AccessTools.Method(typeof(GenConstruct), nameof(GenConstruct.CanPlaceBlueprintAt));
        }

        private static void Postfix(BuildableDef entDef, IntVec3 center, Rot4 rot, Map map, Thing thingToIgnore, ref AcceptanceReport __result)
        {
            if (!__result.Accepted || !WallFireplace.BlocksOpening(entDef))
            {
                return;
            }

            foreach (var cell in GenAdj.OccupiedRect(center, rot, entDef.Size))
            {
                if (IsFireplaceOpening(cell, map, thingToIgnore))
                {
                    __result = WallFireplace.BlockedReport;
                    return;
                }
            }
        }

        private static bool IsFireplaceOpening(IntVec3 cell, Map map, Thing thingToIgnore)
        {
            // The grid registers the fireplace, blueprint or frame on both supporting tiles.
            foreach (var direction in GenAdj.CardinalDirections)
            {
                var support = cell - direction;
                if (!support.InBounds(map))
                {
                    continue;
                }

                foreach (var thing in support.GetThingList(map))
                {
                    if (thing != thingToIgnore && GenConstruct.BuiltDefOf(thing.def) == RB_DefOf.RB_OverwallFireplace &&
                        thing.Rotation.FacingCell == direction)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}

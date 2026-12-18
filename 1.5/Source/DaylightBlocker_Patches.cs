using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace ReBuildDoorsAndCorners
{
    [HarmonyPatch]
    internal static class EdificeGrid_Daylight_Patch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(EdificeGrid), nameof(EdificeGrid.Register));
            yield return AccessTools.Method(typeof(EdificeGrid), nameof(EdificeGrid.DeRegister));
        }

        private static void Postfix(Building __0, Map ___map)
        {
            if (__0.def.blockLight)
                ___map.GetComponent<MapComponent_Rebuild>()?.NotifyBlockerChanged(__0);
        }
    }

    [HarmonyPatch(typeof(Building_Door), "CheckClearReachabilityCacheBecauseOpenedOrClosed")]
    internal static class Building_Door_Daylight_Patch
    {
        private static void Postfix(Building_Door __instance)
        {
            __instance.Map?.GetComponent<MapComponent_Rebuild>()?.NotifyBlockerChanged(__instance);
        }
    }
}

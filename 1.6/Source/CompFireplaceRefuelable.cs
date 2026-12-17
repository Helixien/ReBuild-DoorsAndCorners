using HarmonyLib;
using RimWorld;
using VEF.Buildings;
using Verse;

namespace ReBuildDoorsAndCorners
{
    public class CompFireplaceRefuelable : CompRefuelable
    {
        private bool wasInVacuum;

        public override void CompTick()
        {
            bool inVacuum = ModsConfig.OdysseyActive && !Props.functionsInVacuum && InVacuum;
            if (inVacuum != wasInVacuum)
            {
                // VEF doesn't refresh the forward light on RimWorld's vacuum signal.
                wasInVacuum = inVacuum;
                parent.GetComp<CompGlowerExtended>()?.UpdateLit();
            }

            // Vanilla consumes fuel even when the fire cannot burn.
            if (!inVacuum)
            {
                base.CompTick();
            }
        }
    }

    [HarmonyPatch(typeof(ThingComp_VacuumAware), "InVacuum", MethodType.Getter)]
    internal static class WallFireplaceVacuumPatch
    {
        private static bool Prepare() => ModsConfig.OdysseyActive;

        private static bool Prefix(ThingComp_VacuumAware __instance, ref bool __result)
        {
            if (!(__instance is CompFireplaceRefuelable) || __instance.parent.def != RB_DefOf.RB_OverwallFireplace)
            {
                return true;
            }

            // The supporting wall has no atmosphere. Use the same opening as the heater.
            var parent = __instance.parent;
            WallFireplace.GetFrontCells(parent.PositionHeld, parent.Rotation, out var first, out var second);
            Map map = parent.MapHeld;
            __result = VacuumUtility.GetVacuum(first, map) > 0f || VacuumUtility.GetVacuum(second, map) > 0f;
            return false;
        }
    }
}

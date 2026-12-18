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
                wasInVacuum = inVacuum;
                parent.GetComp<CompGlowerExtended>()?.UpdateLit();
            }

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

            var parent = __instance.parent;
            WallFireplace.GetFrontCells(parent.PositionHeld, parent.Rotation, out var first, out var second);
            Map map = parent.MapHeld;
            __result = VacuumUtility.GetVacuum(first, map) > 0f || VacuumUtility.GetVacuum(second, map) > 0f;
            return false;
        }
    }
}

using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using VEF;
using VEF.Buildings;
using Verse;

namespace ReBuildDoorsAndCorners
{
    [HarmonyPatch]
    internal static class VariationsCompatibility
    {
        [HarmonyPrepare]
        private static bool Prepare() => ModsConfig.IsActive("VanillaExpanded.VTEXVariations");

        private static bool IsMaterialDoor(Thing thing)
        {
            return thing.def == ThingDefOf.Door && thing.def.graphicData.graphicClass == typeof(Graphic_AppearancesMulti);
        }

        // Match paths, not list positions. ClutterDoors supplies its own Standard entries.
        private static bool IsStandard(string defName, string path)
        {
            switch (defName)
            {
                case "Door":
                    return path == "Things/Building/Door/DoorSimple_Mover" || path == "Things/Building/Door/SimpleDoor";
                case "Autodoor":
                    return path == "Things/Building/Door/Autodoor_Mover" || path == "Things/Building/RB_Door/Autodoor_Mover"
                        || path == "Things/Building/Door/AutoDoor";
                case "WallLamp":
                    return path == "Things/Building/Furniture/WallLamp/WallLamp" || path == "Things/Building/Furniture/RB_WallLamp/WallLamp";
                default:
                    return false;
            }
        }

        // VEF restores a saved path before consulting the list. Follow the active settings and
        // move the selection between VEF's two save fields when Perspective Doors changes.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CompRandomBuildingGraphic), nameof(CompRandomBuildingGraphic.PostSpawnSetup))]
        private static void RestoreChoice(CompRandomBuildingGraphic __instance, bool respawningAfterLoad)
        {
            var def = __instance.parent.def;
            string name = def.defName;
            if ((name != "Door" && name != "Autodoor" && name != "WallLamp") || __instance.Props.randomGraphics.NullOrEmpty())
            {
                return;
            }

            var graphicClass = def.graphicData.graphicClass;
            bool single = graphicClass == typeof(Graphic_Single);
            if (!single && graphicClass != typeof(Graphic_Multi) && !IsMaterialDoor(__instance.parent))
            {
                return;
            }

            string path = single ? __instance.newGraphicSinglePath : __instance.newGraphicPath;
            if (string.IsNullOrEmpty(path))
            {
                path = (single ? __instance.newGraphicPath : __instance.newGraphicSinglePath) ?? "";
            }

            // Before material-aware doors supported Variations, existing doors had no saved choice.
            if (IsStandard(name, path) || (respawningAfterLoad && path.Length == 0 && IsMaterialDoor(__instance.parent)))
            {
                path = __instance.Props.randomGraphics.Find(p => IsStandard(name, p)) ?? path;
            }

            __instance.newGraphicSinglePath = single ? path : "";
            __instance.newGraphicPath = single ? "" : path;
        }

        // The framework only assigns graphics for Graphic_Single and Graphic_Multi.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CompRandomBuildingGraphic), nameof(CompRandomBuildingGraphic.ChangeGraphic))]
        private static bool ChooseDoor(CompRandomBuildingGraphic __instance, bool random, int index, bool forceRandom)
        {
            var door = __instance.parent;
            if (!IsMaterialDoor(door) || door.Faction?.IsPlayer != true)
            {
                return true;
            }

            var paths = __instance.Props.randomGraphics;
            if (paths.NullOrEmpty() || (!random && (index < 0 || index >= paths.Count)))
            {
                return false;
            }

            string path = __instance.newGraphicPath;
            if (!random)
            {
                path = paths[index];
            }
            else if (forceRandom || string.IsNullOrEmpty(path))
            {
                bool roll = forceRandom || (!VFEGlobal.settings.randomStartsAsRandom && __instance.Props.startAsRandom);
                path = roll ? paths.RandomElement() : paths[0];
            }

            __instance.newGraphicPath = path;
            ApplyDoorGraphic(__instance);
            return false;
        }

        private static void ApplyDoorGraphic(CompRandomBuildingGraphic comp)
        {
            var door = comp.parent;
            var data = door.def.graphicData;
            string path = comp.newGraphicPath;
            // An empty cache lets ReBuild resolve the door material for Standard or a removed design.
            bool useDefault = IsStandard("Door", path) || !comp.Props.randomGraphics.Contains(path);
            comp.newGraphic = useDefault ? null : (Graphic_Multi)GraphicDatabase.Get<Graphic_Multi>(
                path, data.Graphic.Shader, data.drawSize, door.DrawColor, door.DrawColorTwo, data);
            ReflectionCache.buildingGraphic(door) = comp.newGraphic;
            if (door.StyleDef != null)
            {
                ReflectionCache.styleGraphic(door) = comp.newGraphic;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Building), nameof(Building.ChangePaint))]
        private static void RepaintDoor(Building __instance)
        {
            if (IsMaterialDoor(__instance) && __instance.Spawned && __instance.StyleDef == null)
            {
                var comp = __instance.GetComp<CompRandomBuildingGraphic>();
                if (comp?.newGraphic != null)
                {
                    ApplyDoorGraphic(comp);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Dialog_ChooseGraphic), MethodType.Constructor, typeof(Thing), typeof(CompProperties_RandomBuildingGraphic))]
        private static void PreviewDoor(Thing thing, ref List<string> ___buildingGraphics)
        {
            if (!IsMaterialDoor(thing) || ___buildingGraphics.NullOrEmpty())
            {
                return;
            }

            // VEF adds no direction suffix for custom classes. Show the real material, even
            // when ClutterDoors supplies only directional textures. Never change the saved path.
            int standard = ___buildingGraphics.FindIndex(p => IsStandard("Door", p));
            if (standard >= 0 && thing.def.graphicData.Graphic is Graphic_AppearancesMulti graphic)
            {
                var material = graphic.SubGraphicFor(thing);
                if (material == null)
                {
                    return;
                }
                ___buildingGraphics = new List<string>(___buildingGraphics)
                {
                    [standard] = material.path + "_north"
                };
            }
        }
    }
}

using HarmonyLib;
using RepoXR.Player.Camera;
using UnityEngine;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class TutorialPatches
{
    /// <summary>
    /// Replace some of the tutorial text to make more sense in VR
    /// </summary>
    [HarmonyPatch(typeof(TutorialDirector), nameof(TutorialDirector.Awake))]
    [HarmonyPostfix]
    private static void OnTutorialDirectorCreate(TutorialDirector __instance)
    {
        // Replace some tutorial text with VR equivalents
        var inventoryFill = __instance.tutorialPages[10];
        var inventoryEmpty = __instance.tutorialPages[11];
        var map = __instance.tutorialPages[12];

        inventoryFill.localizedText = Utils.L("TUTORIAL.INVENTORY_FILL.TEXT");
        inventoryFill.localizedDummyText = Utils.L("TUTORIAL.INVENTORY_FILL.DUMMY_TEXT");

        inventoryEmpty.localizedText = Utils.L("TUTORIAL.INVENTORY_EMPTY.TEXT");
        inventoryEmpty.localizedDummyText = Utils.L("TUTORIAL.INVENTORY_EMPTY.DUMMY_TEXT");

        map.localizedText = Utils.L("TUTORIAL.MAP.TEXT");
        map.localizedDummyText = Utils.L("TUTORIAL.MAP.DUMMY_TEXT");
    }

    /// <summary>
    /// Use a less impactful force rotate to look at the truck screen
    /// </summary>
    [HarmonyPatch(typeof(TutorialTruckTrigger), nameof(TutorialTruckTrigger.Update))]
    [HarmonyPostfix]
    private static void TruckForceRotate(TutorialTruckTrigger __instance)
    {
        if (__instance.lockLookTimer <= 0)
            return;

        VRCameraAim.instance.SetAimTarget(__instance.lookTarget.position + Vector3.down, 0.1f, 5, __instance.gameObject,
            90, true);
    }
}
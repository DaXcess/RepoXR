using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.Assets;
using RepoXR.Player.Camera;
using TMPro;
using UnityEngine;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class TutorialPatches
{
    private static TMP_SpriteAsset originalEmojis;

    [HarmonyPatch(typeof(TutorialUI), nameof(TutorialUI.Start))]
    [HarmonyPostfix]
    private static void OnTutorialStart(TutorialUI __instance)
    {
        // Copy a reference to the original sprite asset
        originalEmojis = __instance.Text.spriteAsset;

        // Update the dummy text to use our input icons
        __instance.dummyText.spriteAsset = AssetCollection.TMPInputsSpriteAsset;
    }

    /// <summary>
    /// Update the tutorial UI to use our input icons
    /// </summary>
    [HarmonyPatch(typeof(TutorialUI), nameof(TutorialUI.SetPage))]
    [HarmonyPrefix]
    private static void UpdateTextSpriteAtlas(TutorialUI __instance, ref string dummyTextString, bool transition)
    {
        __instance.Text.spriteAsset = transition ? originalEmojis : AssetCollection.TMPInputsSpriteAsset;

        dummyTextString = dummyTextString.Replace("keyboard", "controller");
    }

    /// <summary>
    /// Update the tips UI to use our input icons
    /// </summary>
    [HarmonyPatch(typeof(TutorialUI), nameof(TutorialUI.SetTipPage))]
    [HarmonyPrefix]
    private static void UpdateTipTextSpriteAtlas(TutorialUI __instance, ref string text)
    {
        __instance.Text.spriteAsset = AssetCollection.TMPInputsSpriteAsset;

        text = text.Replace("keyboard", "controller");
    }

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

    /// <summary>
    /// Make the spectate head prompt UI have the correct control sprites
    /// </summary>
    [HarmonyPatch(typeof(SpectateHeadUI), nameof(SpectateHeadUI.Awake))]
    [HarmonyPostfix]
    private static void OnSpectateHeadUICreate(SpectateHeadUI __instance)
    {
        __instance.promptText.spriteAsset = AssetCollection.TMPInputsSpriteAsset;
    }
}
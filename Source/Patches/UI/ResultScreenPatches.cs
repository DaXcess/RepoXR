using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class ResultScreenPatches
{
    /// <summary>
    /// Reset the loading screen position and fix skip font on the first frame of the result screen
    /// </summary>
    [HarmonyPatch(typeof(ResultScreenUI), nameof(ResultScreenUI.StateFadeIn))]
    [HarmonyPrefix]
    private static void InitializeScreenPatch(ResultScreenUI __instance)
    {
        if (!__instance.stateImpulse) return;

        RepoXR.UI.LoadingUI.instance.ResetPosition();
    }

    /// <summary>
    /// Disable player movement and rotation while the result animation plays (fixes some particle system funkyness)
    /// </summary>
    [HarmonyPatch(typeof(ResultScreenUI), nameof(ResultScreenUI.Update))]
    [HarmonyPostfix]
    private static void DisableTurningPatch(ResultScreenUI __instance)
    {
        if (__instance.fadeLerp < 1) return;

        PlayerController.instance.InputDisable(0.1f);
    }

    /// <summary>
    /// Use the menu keybind text instead of the back keybind text
    /// </summary>
    [HarmonyPatch(typeof(ResultScreenUI), nameof(ResultScreenUI.SkipTextRefresh))]
    [HarmonyPrefix]
    private static bool MenuSkipTextRefresh(ResultScreenUI __instance)
    {
        // This method doesn't store the string in a local before processing so we just replace the whole method
        var localizedAsset = __instance.localizedSkipText;
        var localizedString =
            (localizedAsset != null ? localizedAsset.GetLocalizedString() : null) ?? "[back] to skip";

        __instance.skipText.text = SemiFunc.InputDisplayReplaceTags(localizedString.Replace("[back]", "[menu]"));
        return false;
    }

    /// <summary>
    /// Use the menu keybind to skip the screen instead of the back keybind
    /// </summary>
    [HarmonyPatch(typeof(ResultScreenUI), nameof(ResultScreenUI.StateCosmetics))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> SkipMenuKeybind(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Ldc_I4_S, (sbyte)InputKey.Back))
            .SetOperandAndAdvance((sbyte)InputKey.Menu)
            .InstructionEnumeration();
    }
}
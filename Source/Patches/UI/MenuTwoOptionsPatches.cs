using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.UI.Settings;
using UnityEngine;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class MenuTwoOptionsPatches
{
    /// <summary>
    /// Make the "buttons swapped" logic look at the local position instead of world position
    /// </summary>
    [HarmonyPatch(typeof(MenuTwoOptions), nameof(MenuTwoOptions.OptionBoxX))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> OptionBoxLocalPositions(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, PropertyGetter(typeof(Transform), nameof(Transform.position))))
            .Repeat(m => m.SetOperandAndAdvance(PropertyGetter(typeof(Transform), nameof(Transform.localPosition))))
            .InstructionEnumeration();
    }

    /// <summary>
    /// If a <see cref="BoolOptionOffset"/> is present, move the "current selection" highlight box by the specified offset
    /// </summary>
    [HarmonyPatch(typeof(MenuTwoOptions), nameof(MenuTwoOptions.OptionBoxX))]
    [HarmonyPostfix]
    private static void ApplyHighlightOffset(MenuTwoOptions __instance, ref float __result)
    {
        if (__instance.TryGetComponent<BoolOptionOffset>(out var offset))
            __result += offset.offset;
    }
}
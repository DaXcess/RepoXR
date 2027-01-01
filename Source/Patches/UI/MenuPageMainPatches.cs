using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class MenuPageMainPatches
{
    /// <summary>
    /// Prevent the marketing popup animator from setting the Z scale to zero breaking TMPro text rendering
    /// </summary>
    [HarmonyPatch(typeof(MenuPageMain), nameof(MenuPageMain.RunMarketingPopupCurves))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> TextScaleFixPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Call, PropertyGetter(typeof(Vector2), nameof(Vector2.zero))))
            .SetOperandAndAdvance(PropertyGetter(typeof(Vector3), nameof(Vector3.zero)))
            .SetOperandAndAdvance(PropertyGetter(typeof(Vector3), nameof(Vector3.one)))
            .MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    Method(typeof(Vector2), nameof(Vector2.LerpUnclamped),
                        [typeof(Vector2), typeof(Vector2), typeof(float)])))
            .SetOperandAndAdvance(Method(typeof(Vector3), nameof(Vector3.LerpUnclamped),
                [typeof(Vector3), typeof(Vector3), typeof(float)]))
            .RemoveInstruction() // Implicit conversion from Vec2 to Vec3, no longer needed
            .InstructionEnumeration();
    }
}
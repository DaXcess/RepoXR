using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using static HarmonyLib.AccessTools;
using Object = UnityEngine.Object;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class LoadingUIPatches
{
    /// <summary>
    /// Reset position when loading UI is shown
    /// </summary>
    [HarmonyPatch(typeof(LoadingUI), nameof(LoadingUI.StartLoading))]
    [HarmonyPostfix]
    private static void OnStartLoading()
    {
        Object.FindAnyObjectByType<RepoXR.UI.LoadingUI>()?.ResetPosition();
    }

    /// <summary>
    /// Fix the controller binding icon on the stuck text and mask it away when it's not shown
    /// </summary>
    [HarmonyPatch(typeof(LoadingUI), nameof(LoadingUI.Awake))]
    [HarmonyPostfix]
    private static void StuckTextPatches(LoadingUI __instance)
    {
        var mask = new GameObject("Stuck Text Mask")
        {
            transform =
            {
                parent = __instance.transform,
                localPosition = Vector3.zero,
                localRotation = Quaternion.identity
            }
        }.AddComponent<RectMask2D>();
        var maskTransform = mask.GetComponent<RectTransform>();
        var uiTransform = __instance.GetComponent<RectTransform>();

        maskTransform.sizeDelta = uiTransform.sizeDelta;

        __instance.stuckTransform.SetParent(maskTransform, false);
    }

    /// <summary>
    /// Make the stuck text use the menu keybind instead of the back keybind
    /// </summary>
    [HarmonyPatch(typeof(LoadingUI), nameof(LoadingUI.StuckTextRefresh))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> StuckTextUseMenuKeybind(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Stloc_0))
            .Advance(1)
            .Insert(
                new CodeInstruction(OpCodes.Ldloc_0),
                new CodeInstruction(OpCodes.Ldstr, "[back]"),
                new CodeInstruction(OpCodes.Ldstr, "[menu]"),
                new CodeInstruction(OpCodes.Ldc_I4, (int)StringComparison.OrdinalIgnoreCase),
                new CodeInstruction(OpCodes.Callvirt,
                    Method(typeof(string), nameof(string.Replace),
                        [typeof(string), typeof(string), typeof(StringComparison)])),
                new CodeInstruction(OpCodes.Stloc_0)
            )
            .InstructionEnumeration();
    }

    /// <summary>
    /// Change the skip loading keybind to the menu key instead of the back key
    /// </summary>
    [HarmonyPatch(typeof(NetworkManager), nameof(NetworkManager.Update))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> LoadingSkipKeybind(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Ldc_I4_S, (sbyte)InputKey.Back))
            .SetOperandAndAdvance((sbyte)InputKey.Menu)
            .InstructionEnumeration();
    }
}
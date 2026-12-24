using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem.XR;

namespace RepoXR.Patches;

[RepoXRPatch]
internal static class XRPatches
{
    /// <summary>
    /// Fixes some issues with the input system
    /// </summary>
    [HarmonyPatch(typeof(XRSupport), nameof(XRSupport.Initialize))]
    [HarmonyPrefix]
    private static bool OnBeforeInitialize()
    {
        return false;
    }

    /// <summary>
    /// Users may not be tabbed into the game while playing in VR, so force it to always report being focussed
    /// </summary>
    [HarmonyPatch(typeof(Application), nameof(Application.isFocused), MethodType.Getter)]
    [HarmonyPrefix]
    private static bool ForceAppFocus(ref bool __result)
    {
        __result = true;
        return false;
    }
}
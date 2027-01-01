using HarmonyLib;
using RepoXR.Rendering;

namespace RepoXR.Patches.Rendering;

[RepoXRPatch]
internal static class MirrorReflectionPatches
{
    /// <summary>
    /// Disable the game's built-in mirror renderer
    /// </summary>
    [HarmonyPatch(typeof(MirrorReflection), nameof(MirrorReflection.CameraPreCull))]
    [HarmonyPrefix]
    private static bool DisableVanillaRenderer() => false;

    /// <summary>
    /// Attach our custom renderer on the shop mirror
    /// </summary>
    [HarmonyPatch(typeof(MirrorReflection), nameof(MirrorReflection.OnEnable))]
    [HarmonyPostfix]
    private static void AttachVRMirrorRenderer(MirrorReflection __instance)
    {
        if (!__instance.TryGetComponent<VRMirrorRenderer>(out _))
            __instance.gameObject.AddComponent<VRMirrorRenderer>();
    }
}
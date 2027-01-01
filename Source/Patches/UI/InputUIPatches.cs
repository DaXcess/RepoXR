using System.Linq;
using HarmonyLib;
using RepoXR.Assets;
using RepoXR.Input;

namespace RepoXR.Patches.UI;

/// <summary>
/// Patches that deal with the UI part of inputs and controls
/// </summary>
[RepoXRPatch]
internal static class InputUIPatches
{
    /// <summary>
    /// Prefix patch to know if the glyph set cache is currently empty
    /// </summary>
    [HarmonyPatch(typeof(InputGlyphs), nameof(InputGlyphs.EnsureSetsLoaded))]
    [HarmonyPrefix]
    private static void InjectVRInputGlyphsPre(out bool __state)
    {
        __state = InputGlyphs._sets == null;
    }

    /// <summary>
    /// Inject our VR input glyphs into the game's glyph set
    /// </summary>
    [HarmonyPatch(typeof(InputGlyphs), nameof(InputGlyphs.EnsureSetsLoaded))]
    [HarmonyPostfix]
    private static void InjectVRInputGlyphs(bool __state)
    {
        if (!__state) return;

        foreach (var set in AssetCollection.LoadAssets<InputGlyphSet>().Where(set => set != null))
        {
            set.BuildLookup();
            InputGlyphs._sets[set.deviceType] = set;
        }
    }

    /// <summary>
    /// Properly parse input control paths for VR inputs
    /// </summary>
    [HarmonyPatch(typeof(InputGlyphs), nameof(InputGlyphs.GlyphNameForPath),
        [typeof(string), typeof(InputDeviceType), typeof(InputDeviceType)],
        [ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out])]
    [HarmonyPrefix]
    private static bool GlyphNameForXRPath(string path, ref InputDeviceType device, out InputDeviceType glyphDevice,
        ref string? __result)
    {
        glyphDevice = device;

        Utils.ParseInputPath(path, out _, out var hand, out var control, out var subControl);

        if (string.IsNullOrEmpty(control))
        {
            __result = null;
            return false;
        }

        var map = VRInputGlyphs.XRMap(VRInputSystem.Instance.CurrentControlScheme);
        if (!map.TryGetValue($"{hand}/{control}", out var glyph))
        {
            __result = null;
            return false;
        }

        __result = !string.IsNullOrEmpty(subControl) ? $"{glyph}_{subControl}" : glyph;

        return false;
    }

    /// <summary>
    /// Force the movement tag resolver to use our current detected VR device as glyph source
    /// </summary>
    [HarmonyPatch(typeof(InputGlyphs), nameof(InputGlyphs.GetSpriteTag), typeof(InputKey), typeof(InputDeviceType))]
    [HarmonyPrefix]
    private static void IgnoreMovementKeyCheck(ref InputDeviceType device)
    {
        device = InputDeviceType.GenericGamepad;
    }

    /// <summary>
    /// Force the movement tag resolver to use our current detected VR device as glyph source
    /// </summary>
    [HarmonyPatch(typeof(InputGlyphs), nameof(InputGlyphs.GetSpriteTags))]
    [HarmonyPrefix]
    private static void IgnoreMovementKeyCheck2(ref InputDeviceType device)
    {
        device = InputDeviceType.GenericGamepad;
    }
}
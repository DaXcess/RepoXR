using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.Item;

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class ItemGunPatches
{
    /// <summary>
    /// Make gun aiming use our hand rotation instead of our head rotation
    /// </summary>
    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.AimTargetUpdate))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> GunAimWithHandPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt,
                    Method(typeof(PlayerLocalCamera), nameof(PlayerLocalCamera.GetOverrideTransform))))
            .Set(OpCodes.Call, PlayerLocalCameraExtensions.GetHandOverrideTransformMethod)
            .InstructionEnumeration();
    }
}
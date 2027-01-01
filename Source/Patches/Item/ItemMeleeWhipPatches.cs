using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.Input;
using RepoXR.Managers;
using RepoXR.Player.Camera;
using UnityEngine;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.Item;

[RepoXRPatch]
internal static class ItemMeleeWhipPatches
{
    /// <summary>
    /// Use the main hand's angular velocity as gesture input detection
    /// </summary>
    [HarmonyPatch(typeof(ItemMeleeWhip), nameof(ItemMeleeWhip.InputTick))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> CalculateHandInput(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Ldsfld, Field(typeof(InputManager), nameof(InputManager.instance))))
            .SetAndAdvance(OpCodes.Call, ((Delegate)GetHandRotationInput).Method)
            .RemoveInstructions(2)
            .InstructionEnumeration();

        static Vector2 GetHandRotationInput()
        {
            var velocity = VRSession.IsLeftHanded
                ? Actions.Instance.LeftHandAngularVelocity.ReadValue<Vector3>()
                : Actions.Instance.RightHandAngularVelocity.ReadValue<Vector3>();
            var hand = VRSession.Instance.Player.MainHand;

            var angularVelDeg = hand.TransformDirection(velocity) * Mathf.Rad2Deg;
            var horizontal = Vector3.Dot(angularVelDeg, hand.up);
            var vertical = Vector3.Dot(angularVelDeg, hand.right);

            return new Vector2(horizontal, vertical) / 180;
        }
    }

    /// <summary>
    /// Force the gesture checker to use our custom VR camera aim script to check for overrides
    /// </summary>
    [HarmonyPatch(typeof(ItemMeleeWhip), nameof(ItemMeleeWhip.GestureCanUse))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> CameraAimVRPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false, new CodeMatch(OpCodes.Ldsfld, Field(typeof(CameraAim), nameof(CameraAim.Instance))))
            .SetOperandAndAdvance(Field(typeof(VRCameraAim), nameof(VRCameraAim.instance)))
            .MatchForward(false, new CodeMatch(OpCodes.Ldsfld, Field(typeof(CameraAim), nameof(CameraAim.Instance))))
            .SetOperandAndAdvance(Field(typeof(VRCameraAim), nameof(VRCameraAim.instance)))
            .Set(OpCodes.Callvirt, PropertyGetter(typeof(VRCameraAim), nameof(VRCameraAim.IsActive)))
            .InstructionEnumeration();
    }
}

[RepoXRPatch(RepoXRPatchTarget.Universal)]
internal static class UniversalItemMeleeWhipPatches
{
    /// <summary>
    /// Force the input gesture detection to use our hand as input instead of our camera
    /// </summary>
    [HarmonyPatch(typeof(ItemMeleeWhip), nameof(ItemMeleeWhip.InputTick))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> InputTickFromHandPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            // Use our hand override transform instead
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt,
                    Method(typeof(PlayerLocalCamera), nameof(PlayerLocalCamera.GetOverrideTransform))))
            .Set(OpCodes.Call, PlayerLocalCameraExtensions.GetHandOverrideTransformMethod)
            // Force the if statement to always fail (never use CameraAim)
            .Advance(2)
            .SetOpcodeAndAdvance(OpCodes.Ldc_I4_1)
            .RemoveInstructions(2)
            .InstructionEnumeration();
    }

    [HarmonyPatch(typeof(ItemMeleeWhip), nameof(ItemMeleeWhip.AimDirection))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> AimDirectionFromHandPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt,
                    Method(typeof(PlayerLocalCamera), nameof(PlayerLocalCamera.GetOverrideTransform))))
            .Repeat(m => m.Set(OpCodes.Call, PlayerLocalCameraExtensions.GetHandOverrideTransformMethod))
            .InstructionEnumeration();
    }

    [HarmonyPatch(typeof(ItemMeleeWhip), nameof(ItemMeleeWhip.CrackPositionTryGet))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> CrackPositionTryGetFromHandPatch(
        IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt,
                    Method(typeof(PlayerLocalCamera), nameof(PlayerLocalCamera.GetOverrideTransform))))
            .Repeat(m => m.Set(OpCodes.Call, PlayerLocalCameraExtensions.GetHandOverrideTransformMethod))
            .InstructionEnumeration();
    }
}
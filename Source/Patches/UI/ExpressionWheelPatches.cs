using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using RepoXR.UI.Expressions;
using UnityEngine;
using static HarmonyLib.AccessTools;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class ExpressionWheelPatches
{
    /// <summary>
    /// Run our custom state open handler and cancel the games built-in handler
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.StateOpen))]
    [HarmonyPrefix]
    private static bool ExpressionWheelStateOpen(PlayerExpressionWheel __instance)
    {
        __instance.GetComponent<ExpressionWheel>().StateOpen();
        return false;
    }

    /// <summary>
    /// Detect wheel state updates
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.StateSet))]
    [HarmonyPrefix]
    private static void OnStateSet(PlayerExpressionWheel __instance, PlayerExpressionWheel.State state)
    {
        if (state == PlayerExpressionWheel.State.Opening)
            __instance.GetComponent<ExpressionWheel>().OnOpen();
    }

    /// <summary>
    /// Make all the expression segments grow from and shrink towards the middle of the wheel
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.WheelItemsUpdate))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ExpressionSegmentMiddle(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    Method(typeof(Vector2), nameof(Vector2.LerpUnclamped),
                        [typeof(Vector2), typeof(Vector2), typeof(float)])))
            .Advance(-2)
            // Replace second parameter in call to LerpUnclamped with Vector2.zero
            .Set(OpCodes.Call, PropertyGetter(typeof(Vector2), nameof(Vector2.zero)))
            .InstructionEnumeration();
    }

    /// <summary>
    /// Patch the avatar animations so they'll work properly with the in-world expression wheel
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.AvatarMoveUpdate))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> AvatarAnimationPatch(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            // = Make sure the avatar preview stays in the middle of the wheel during opening/closing
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, PropertySetter(typeof(Transform), nameof(Transform.position))))
            .Advance(-4)
            // Remove _homePosition param from stack
            .RemoveInstruction()
            .Advance(1)
            // Remove _avatarMoveBlend param and call to lerp
            .RemoveInstructions(2)
            // = Make avatar grow/shrink with the wheel during opening/closing
            .Start()
            .MatchForward(false,
                new CodeMatch(OpCodes.Callvirt, PropertySetter(typeof(Transform), nameof(Transform.localScale))))
            .Advance(-4)
            // Remove _homeScale param from stack
            .RemoveInstruction()
            .Advance(2)
            // Make sure _avatarMoveBlend doesn't go negative
            .InsertAndAdvance(new CodeInstruction(OpCodes.Call, Method(typeof(Mathf), nameof(Mathf.Clamp01))))
            // Replace LerpUnclamped call with Vector3.op_Multiply
            .SetOperandAndAdvance(Method(typeof(Vector3), "op_Multiply", [typeof(Vector3), typeof(float)]))
            // = Make sure circle mask is static
            .Start()
            .MatchForward(false, new CodeMatch(OpCodes.Callvirt, Method(typeof(UISoftCircle), nameof(UISoftCircle.CircleSet))))
            .Advance(-1)
            .Set(OpCodes.Ldc_R4, 1.0f) // Mask always enabled
            .InstructionEnumeration();
    }

    /// <summary>
    /// Hide the player avatar once the wheel is closed (normally it sticks to the bottom of the screen)
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.AvatarHomeRestore))]
    [HarmonyPostfix]
    private static void HideUIOnWheelClose(PlayerExpressionWheel __instance)
    {
        if (__instance.expressionUI.PlayerAvatarMenu == null) return;

        __instance.expressionUI.PlayerAvatarMenu.SetActive(false);
    }

    /// <summary>
    /// Apply some changes to the avatar image that work better with world space UI
    /// </summary>
    [HarmonyPatch(typeof(PlayerExpressionWheel), nameof(PlayerExpressionWheel.AvatarImagePrepare))]
    [HarmonyPostfix]
    private static void SetupAvatarImageVR(PlayerExpressionWheel __instance)
    {
        __instance.avatarWheelHomeRotation = Quaternion.identity;
        __instance.avatarWheelFullScale = Vector3.one;
    }
}
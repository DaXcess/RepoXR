using HarmonyLib;

namespace RepoXR.Patches.UI;

[RepoXRPatch]
internal static class ChatPatches
{
    /// <summary>
    /// Attach a custom VR chat script to the chat UI
    /// </summary>
    [HarmonyPatch(typeof(ChatUI), nameof(ChatUI.Start))]
    [HarmonyPostfix]
    private static void OnChatUICreate(ChatUI __instance)
    {
        __instance.gameObject.AddComponent<RepoXR.UI.ChatUI>();
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using RepoXR.Assets;
using RepoXR.Managers;
using RepoXR.Networking;
using Steamworks;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RepoXR;

internal static class Utils
{
    public static string ToHumanReadable(string input)
    {
        var builder = new StringBuilder(input[0].ToString());
        if (builder.Length <= 0)
            return builder.ToString();

        for (var index = 1; index < input.Length; index++)
        {
            var prevChar = input[index - 1];
            var nextChar = index + 1 < input.Length ? input[index + 1] : '\0';

            var isNextLower = char.IsLower(nextChar);
            var isNextUpper = char.IsUpper(nextChar);
            var isPresentUpper = char.IsUpper(input[index]);
            var isPrevLower = char.IsLower(prevChar);
            var isPrevUpper = char.IsUpper(prevChar);

            if (!string.IsNullOrWhiteSpace(prevChar.ToString()) &&
                ((isPrevUpper && isPresentUpper && isNextLower) ||
                 (isPrevLower && isPresentUpper && isNextLower) ||
                 (isPrevLower && isPresentUpper && isNextUpper)))
                builder.Append(' ');

            builder.Append(input[index]);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Parse a Unity Input System control path into separate components (adapted for VR inputs)
    /// </summary>
    public static void ParseInputPath(string controlPath, out string? deviceToken, out string? deviceHand,
        out string? control, out string? subControl)
    {
        deviceToken = null;
        deviceHand = null;
        control = null;
        subControl = null;

        if (string.IsNullOrEmpty(controlPath))
            return;

        var st = controlPath.IndexOf('<');
        var en = controlPath.IndexOf('>');

        if (st >= 0 && en > st)
            deviceToken = controlPath[(st + 1)..(en - st)].ToLowerInvariant();

        controlPath = en >= 0 ? controlPath[(en + 1)..] : controlPath;

        st = controlPath.IndexOf('{');
        en = controlPath.IndexOf('}');

        if (st >= 0 && en > st)
            deviceHand = controlPath[(st + 1)..(en - st)].ToLowerInvariant();

        controlPath = en >= 0 ? controlPath[(en + 1)..] : controlPath;
        controlPath = controlPath.TrimStart('/');

        var slash = controlPath.IndexOf('/');
        if (slash >= 0)
        {
            control = controlPath[..slash].ToLowerInvariant().TrimStart('{').TrimEnd('}');
            subControl = controlPath[(slash + 1)..].Trim('/').ToLowerInvariant();
            return;
        }

        control = controlPath.ToLowerInvariant().TrimStart('{').TrimEnd('}');
    }

    public static bool GetControlHand(string controlPath, out HapticManager.Hand hand)
    {
        hand = HapticManager.Hand.Both;

        if (string.IsNullOrEmpty(controlPath))
            return false;

        var path = Regex.Replace(controlPath.ToLowerInvariant(), @"<[^>]+>([^ ]+)", "$1");
        var handText = path.Split('/')[0].TrimStart('{').TrimEnd('}');

        hand = handText == "lefthand" ? HapticManager.Hand.Left : HapticManager.Hand.Right;

        return true;
    }

    public static T? ExecuteWithSteamAPI<T>(Func<T> func)
    {
        try
        {
            var isValid = SteamClient.IsValid;

            if (!isValid)
                SteamClient.Init(3241660, false);

            var result = func();

            if (!isValid)
                SteamClient.Shutdown();

            return result;
        }
        catch
        {
            return default;
        }
    }

    public static bool Collide(Collider lhs, params Collider[] rhs)
    {
        return rhs.Any(collider => Physics.ComputePenetration(lhs, lhs.transform.position, lhs.transform.rotation,
            collider,
            collider.transform.position, collider.transform.rotation, out _, out _));
    }

    public static void DisableScanlines(this SemiUI ui)
    {
        if (ui.GetComponentInChildren<UIScanlines>() is not { } scanlines)
            return;

        scanlines.enabled = false;
        scanlines.image.color = Color.clear;
    }

    public static void SetUIAnchoredPosition(this SemiUI ui, Vector2 anchoredPosition)
    {
        var hidePosition = ui.hidePosition - ui.showPosition;
        var rect = ui.GetComponent<RectTransform>();

        rect.anchoredPosition = anchoredPosition;
        ui.showPosition = Vector2.zero;
        ui.hidePosition = hidePosition;
        ui.Start();
    }

    public static void ReplaceOrInsert<T>(this List<T> list, T item, Predicate<T> match)
    {
        var index = list.FindIndex(match);
        if (index >= 0)
            list[index] = item;
        else
            list.Add(item);
    }

    public static Color GetTextColor(Color baseColor, float minBrightness = 0.6f, float alpha = 1f)
    {
        var brightness = 0.2126f * baseColor.r + 0.7152f * baseColor.g + 0.0722f * baseColor.b;

        if (brightness < minBrightness)
        {
            var blendAmount = Mathf.Clamp01((minBrightness - brightness) / minBrightness);
            baseColor = Color.Lerp(baseColor, Color.white, blendAmount);
        }

        baseColor.a = alpha;
        return baseColor;
    }

    public static string StripSuffix(this string @string, string suffix)
    {
        return @string.EndsWith(suffix) ? @string[..^suffix.Length] : @string;
    }

    public static Camera? FindSceneMainCamera(Scene currentScene)
    {
        return currentScene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<Camera>())
            .FirstOrDefault(camera => camera.CompareTag("MainCamera"));
    }

    public static GameObject? FindSceneObject(Scene currentScene, string objectPath)
    {
        var components = objectPath.Split('/');
        var root = components[0];
        var children = components.Skip(1);

        var rootObject = currentScene.GetRootGameObjects().FirstOrDefault(obj => obj.name == root);

        return rootObject == null ? null : rootObject.transform.Find(string.Join("/", children)).gameObject;
    }

    /// <summary>
    /// Resolve a translation key to its localized value
    /// </summary>
    public static LocalizedAsset L(string name) => AssetCollection.GetLocalizedAsset(name).WaitForCompletion();

    /// <summary>
    /// Resolve a translation key to its localized string value
    /// </summary>
    public static string Ls(string name) =>
        AssetCollection.GetLocalizedAsset(name).WaitForCompletion()?.GetLocalizedString() ?? name;

    public class WaitUntilTimeout(Func<bool> predicate, float timeout) : CustomYieldInstruction
    {
        private readonly float timeStarted = Time.realtimeSinceStartup;

        public override bool keepWaiting => !predicate() && Time.realtimeSinceStartup - timeStarted < timeout;
    }
}

public static class PlayerLocalCameraExtensions
{
    public static MethodInfo GetHandOverrideTransformMethod => AccessTools.Method(typeof(PlayerLocalCameraExtensions),
        nameof(GetHandOverrideTransform), [typeof(PlayerLocalCamera)]);

    extension(PlayerLocalCamera camera)
    {
        public Transform GetHandOverrideTransform()
        {
            camera.GetHandOverrideTransform(out var transform);
            return transform;
        }

        public bool GetHandOverrideTransform(out Transform transform)
        {
            // If overriden, always return the override transform
            if (camera.GetOverrideActive())
            {
                transform = camera.playerAvatar.PlayerVisionTarget.VisionTransform;
                return true;
            }

            // If we are in VR and the camera is local, return our VR hand transform
            if (VRSession.Instance is { } instance && camera.playerAvatar.isLocal)
            {
                transform = instance.Player.MainHand;
                return true;
            }

            // If the player is a VR player, return their VR hand transform
            if (NetworkSystem.instance && NetworkSystem.instance.GetNetworkPlayer(camera.playerAvatar, out var player))
            {
                transform = player.PrimaryHand;
                return true;
            }

            // Fallback, return the camera transform
            transform = camera.transform;
            return false;
        }
    }
}

public static class HashExtensions
{
    private const ulong FNV_OFFSET_BASIS = 0xA953453332BAB083;
    private const ulong FNV_PRIME = 0x1B2534321;
    
    private static Dictionary<Type, ulong> typeHashCache = [];
    private static Dictionary<MethodBase, ulong> methodHashCache = [];
    
    public static ulong GetNetworkHash(this Type type)
    {
        if (typeHashCache.TryGetValue(type, out var hash))
            return hash;
        
        hash = ComputeHash(Encoding.UTF8.GetBytes(type.GetFullNameWithGenericArguments()));
        typeHashCache[type] = hash;
        
        return hash;
    }

    public static ulong GetNetworkHash(this MethodBase method)
    {
        if (methodHashCache.TryGetValue(method, out var hash))
            return hash;
        
        var typeName = method.DeclaringType.GetFullNameWithGenericArguments();
        var methodName =
            $"{method.Name}<{string.Join(", ", method.GetGenericArguments().Select(a => a.DeclaringType.GetFullNameWithGenericArguments()))}>({string.Join(",", method.GetParameters().Select(p => p.ParameterType.GetFullNameWithGenericArguments()))})";
        var fullName = $"{typeName}::{methodName}";
        
        hash = ComputeHash(Encoding.UTF8.GetBytes(fullName));
        methodHashCache[method] = hash;

        return hash;
    }

    private static ulong ComputeHash(byte[] input)
    {
        var hash = FNV_OFFSET_BASIS;
        
        foreach (var b in input)
        {
            hash ^= b;
            hash *= FNV_PRIME;
        }

        return hash;
    }
}
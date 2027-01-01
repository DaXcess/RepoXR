using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using RepoXR.Assets;
using RepoXR.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RepoXR.Input;

public class VRInputSystem : MonoBehaviour
{
    public static VRInputSystem Instance => _instance ?? InputManager.instance.gameObject.AddComponent<VRInputSystem>();
    private static VRInputSystem? _instance;

    private PlayerInput playerInput;

    public InputActionAsset Actions => playerInput.actions;
    public string CurrentControlScheme => playerInput.currentControlScheme ?? "";

    private Dictionary<string, bool> inputToggle = [];
    private string lastControlScheme;

    private void Awake()
    {
        _instance = this;

        playerInput = gameObject.AddComponent<PlayerInput>();
        playerInput.actions = AssetCollection.VRInputs;
        playerInput.defaultActionMap = "VR Actions";
        playerInput.defaultControlScheme = "Oculus";
        playerInput.neverAutoSwitchControlSchemes = false;
        playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;

        if (VRSession.IsLeftHanded)
        {
            playerInput.actions.LoadBindingOverridesFromJson(AssetCollection.RemappableControls.defaultLeftHandedBindings);
            playerInput.actions.LoadBindingOverridesFromJson(Plugin.Config.ControllerBindingsOverrideLeft.Value, false);
        }
        else
            playerInput.actions.LoadBindingOverridesFromJson(Plugin.Config.ControllerBindingsOverride.Value);

        playerInput.ActivateInput();

        inputToggle =
            JsonConvert.DeserializeObject<Dictionary<string, bool>>(Plugin.Config.InputToggleBindings.Value) ?? [];
    }

    private void OnEnable()
    {
        playerInput.onControlsChanged += OnControlsChanged;

        TMP_Text.OnSpriteAssetRequest += OnSpriteAssetRequest;
        Plugin.Config.LeftHandDominant.SettingChanged += DominantHandChanged;
    }

    private void OnDisable()
    {
        playerInput.onControlsChanged -= OnControlsChanged;

        TMP_Text.OnSpriteAssetRequest -= OnSpriteAssetRequest;
        Plugin.Config.LeftHandDominant.SettingChanged -= DominantHandChanged;
    }

    // Other input system related methods

    public void ActivateInput()
    {
        playerInput.ActivateInput();
    }

    public void DeactivateInput()
    {
        playerInput.DeactivateInput();
    }

    public PlayerInput GetPlayerInput()
    {
        return playerInput;
    }
    
    public void InputToggleRebind(string inputAction, bool toggle)
    {
        inputToggle[inputAction] = toggle;
        
        SaveInputToggles();
    }

    public bool InputToggleGet(string action)
    {
        if (inputToggle.TryGetValue(action, out var value))
            return value;
        
        // Check for default
        foreach (var control in AssetCollection.RemappableControls.controls)
            if (control.currentInput.action.name == action)
            {
                inputToggle[action] = control.defaultToggle;

                return control.defaultToggle;
            }

        // If all else fails: default to hold
        return false;
    }

    private void SaveInputToggles()
    {
        Plugin.Config.InputToggleBindings.Value = JsonConvert.SerializeObject(inputToggle);
    }

    /// <summary>
    /// Reload bindings on dominant hand change
    /// </summary>
    private void DominantHandChanged(object sender, EventArgs e)
    {
        if (VRSession.IsLeftHanded)
        {
            playerInput.actions.LoadBindingOverridesFromJson(AssetCollection.RemappableControls.defaultLeftHandedBindings);
            playerInput.actions.LoadBindingOverridesFromJson(Plugin.Config.ControllerBindingsOverrideLeft.Value, false);
        }
        else
            playerInput.actions.LoadBindingOverridesFromJson(Plugin.Config.ControllerBindingsOverride.Value);
    }

    private void OnControlsChanged(PlayerInput input)
    {
        Logger.LogInfo($"Detected controllers: {input.currentControlScheme}");

        if (lastControlScheme == input.currentControlScheme)
            return;

        lastControlScheme = input.currentControlScheme;
        InputGlyphs.NotifyGlyphsChanged();
    }

    private static TMP_SpriteAsset OnSpriteAssetRequest(int _hashCode, string assetName) =>
        AssetCollection.LoadAsset<TMP_SpriteAsset>(assetName);
}
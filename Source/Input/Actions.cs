using RepoXR.Assets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RepoXR.Input;

public class Actions : MonoBehaviour
{
    private static Actions _instance;

    public static Actions Instance { get; private set; } =
        _instance ?? new GameObject("VR Tracking Actions").AddComponent<Actions>();
    
    public InputAction HeadPosition { get; private set; }
    public InputAction HeadRotation { get; private set; }
    public InputAction HeadTrackingState { get; private set; }
    
    public InputAction LeftHandPosition { get; private set; }
    public InputAction LeftHandRotation { get; private set; }
    public InputAction LeftHandTrackingState { get; private set; }
    public InputAction LeftHandAngularVelocity { get; private set; }
    
    public InputAction RightHandPosition { get; private set; }
    public InputAction RightHandRotation { get; private set; }
    public InputAction RightHandTrackingState { get; private set; }
    public InputAction RightHandAngularVelocity { get; private set; }
    
    public InputAction EyeGazePosition { get; private set; }
    public InputAction EyeGazeRotation { get; private set; }

    private void Awake()
    {
        if (_instance)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(this);

        HeadPosition = AssetCollection.DefaultXRActions.FindAction("Head/Position");
        HeadRotation = AssetCollection.DefaultXRActions.FindAction("Head/Rotation");
        HeadTrackingState = AssetCollection.DefaultXRActions.FindAction("Head/Tracking State");

        LeftHandPosition = AssetCollection.DefaultXRActions.FindAction("Left/Position");
        LeftHandRotation = AssetCollection.DefaultXRActions.FindAction("Left/Rotation");
        LeftHandTrackingState = AssetCollection.DefaultXRActions.FindAction("Left/Tracking State");
        LeftHandAngularVelocity = AssetCollection.DefaultXRActions.FindAction("Left/Angular Velocity");

        RightHandPosition = AssetCollection.DefaultXRActions.FindAction("Right/Position");
        RightHandRotation = AssetCollection.DefaultXRActions.FindAction("Right/Rotation");
        RightHandTrackingState = AssetCollection.DefaultXRActions.FindAction("Right/Tracking State");
        RightHandAngularVelocity = AssetCollection.DefaultXRActions.FindAction("Right/Angular Velocity");

        EyeGazePosition = AssetCollection.DefaultXRActions.FindAction("Eye Gaze/Position");
        EyeGazeRotation = AssetCollection.DefaultXRActions.FindAction("Eye Gaze/Rotation");

        AssetCollection.DefaultXRActions.Enable();
    }

    public InputAction this[string input] => VRInputSystem.Instance.Actions[input];
}
using RepoXR.Input;
using RepoXR.Managers;
using RepoXR.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RepoXR.UI.Expressions;

public class ExpressionWheel : MonoBehaviour
{
    private PlayerExpressionWheel wheel;
    private VRRig playerRig;

    private HapticManager.Hand currentHand = HapticManager.Hand.Both;

    private void Awake()
    {
        var expressionCanvas = new GameObject("Expression Canvas")
        {
            transform = { parent = CameraUtils.Instance.MainCamera.transform.parent },
            layer = 5
        }.AddComponent<Canvas>();
        expressionCanvas.renderMode = RenderMode.WorldSpace;
        transform.parent = expressionCanvas.transform;
        transform.localRotation = Quaternion.identity;
        transform.localPosition = Vector3.zero;
        expressionCanvas.transform.localScale = Vector3.one * 0.0006f;

        wheel = GetComponent<PlayerExpressionWheel>();
        playerRig = VRSession.Instance.Player.Rig;

        wheel.wheelCanvas = expressionCanvas;
    }

    internal void OnOpen()
    {
        // Reposition expression wheel to the hand on which the wheel binding is set

        var expressionAction = InputManager.instance.GetAction(InputKey.ExpressionWheel);
        var bindingIndex = Mathf.Max(expressionAction.GetBindingIndex(VRInputSystem.Instance.CurrentControlScheme), 0);
        var bindingPath = expressionAction.bindings[bindingIndex].effectivePath;
        var camTransform = CameraUtils.Instance.MainCamera.transform;

        if (!Utils.GetControlHand(bindingPath, out currentHand))
        {
            Logger.LogWarning("Expression wheel binding does not specify a left or right hand");

            wheel.wheelCanvas.transform.position = camTransform.position + camTransform.forward;
            wheel.wheelCanvas.transform.LookAt(camTransform.position);

            return;
        }

        var handTransform = currentHand == HapticManager.Hand.Left ? playerRig.leftArmTarget : playerRig.rightArmTarget;

        wheel.wheelCanvas.transform.position = handTransform.position;
        wheel.wheelCanvas.transform.LookAt(camTransform.position);
    }

    internal void StateOpen()
    {
        var handTransform = currentHand == HapticManager.Hand.Left
            ? playerRig.leftArmTarget
            : playerRig.rightArmTarget;

        var localPos = wheel.wheelRoot.InverseTransformPoint(handTransform.position);
        var worldPos = wheel.wheelRoot.TransformPoint(new Vector3(localPos.x, localPos.y, 0));
        var canvasPos = wheel.wheelCanvas.transform.InverseTransformPoint(worldPos);

        CursorMoveUpdate(new Vector2(canvasPos.x, canvasPos.y));
    }

    private void CursorMoveUpdate(Vector2 input)
    {
        var previousPosition = wheel.cursor.rectTransform.anchoredPosition;
        var cursorPosition = wheel.CursorMousePositionGet(input);

        wheel.cursor.rectTransform.anchoredPosition = cursorPosition;
        wheel.CursorSelectionUpdate(previousPosition, cursorPosition);
    }
}
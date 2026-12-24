using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace RepoXR.UI;

public class XRRayInteractorManager : MonoBehaviour
{
    public static XRRayInteractorManager? Instance { get; private set; }

    [SerializeField] private XRRayInteractor leftInteractor;
    [SerializeField] private XRRayInteractor rightInteractor;
    [SerializeField] private XRInteractorLineVisual leftLineVisual;
    [SerializeField] private XRInteractorLineVisual rightLineVisual;
    [SerializeField] private LineRenderer leftLineRenderer;
    [SerializeField] private LineRenderer rightLineRenderer;

    private ActiveController activeController;

    public XRRayInteractor ActiveInteractor => activeController switch
    {
        ActiveController.Left => leftInteractor,
        ActiveController.Right => rightInteractor,
        _ => throw new ArgumentOutOfRangeException()
    };

    private void Awake()
    {
        Instance = this;

        leftInteractor.uiPressInput.inputActionReferencePerformed.action.performed += LeftControllerPressed;
        rightInteractor.uiPressInput.inputActionReferencePerformed.action.performed += RightControllerPressed;

        UpdateActiveController(ActiveController.Right);
    }

    private void OnDestroy()
    {
        Instance = null;

        leftInteractor.uiPressInput.inputActionReferencePerformed.action.performed -= LeftControllerPressed;
        rightInteractor.uiPressInput.inputActionReferencePerformed.action.performed -= RightControllerPressed;
    }

    public void SetVisible(bool visible)
    {
        leftLineVisual.enabled = rightLineVisual.enabled = visible;
    }

    public void SetLineSortingOrder(int sortingOrder)
    {
        leftLineRenderer.sortingOrder = rightLineRenderer.sortingOrder = sortingOrder;
    }

    private void LeftControllerPressed(InputAction.CallbackContext obj)
    {
        UpdateActiveController(ActiveController.Left);
    }

    private void RightControllerPressed(InputAction.CallbackContext obj)
    {
        UpdateActiveController(ActiveController.Right);
    }

    public Vector2 GetUIHitPosition(RectTransform? rect)
    {
        if (!ActiveInteractor.TryGetCurrentUIRaycastResult(out var result))
            return Vector2.one * -1000;

        var canvas = rect is null
            ? result.gameObject.GetComponentInParent<Canvas>().transform
            : rect.GetComponentInParent<Canvas>().transform;

        var local = canvas.InverseTransformPoint(result.worldPosition);
        return new Vector2(local.x, local.y);
    }

    public RectTransform GetUIHitRectTransform() => !ActiveInteractor.TryGetCurrentUIRaycastResult(out var result)
        ? HUDCanvas.instance.GetComponent<RectTransform>()
        : result.gameObject.GetComponent<RectTransform>();

    public bool GetTriggerDown() =>
        ActiveInteractor.uiPressInput.inputActionReferencePerformed.action.WasPressedThisFrame();

    public bool GetTriggerButton() => ActiveInteractor.uiPressInput.inputActionReferencePerformed.action.IsPressed();

    public float GetUIScrollX() => ActiveInteractor.uiScrollInput.inputActionReference.action.ReadValue<Vector2>().x;

    public float GetUIScrollY() => ActiveInteractor.uiScrollInput.inputActionReference.action.ReadValue<Vector2>().y;

    private void UpdateActiveController(ActiveController newValue)
    {
        activeController = newValue;

        var oldInteractor = newValue == ActiveController.Left ? rightInteractor : leftInteractor;
        var newInteractor = newValue == ActiveController.Left ? leftInteractor : rightInteractor;

        var oldVisual = oldInteractor.GetComponent<XRInteractorLineVisual>();
        var newVisual = newInteractor.GetComponent<XRInteractorLineVisual>();

        oldVisual.lineLength = 1;
        newVisual.lineLength = 20;

        oldVisual.invalidColorGradient = oldVisual.validColorGradient = new Gradient
        {
            mode = GradientMode.Blend,
            alphaKeys =
            [
                new GradientAlphaKey(0.05f, 0),
                new GradientAlphaKey(0.05f, 0.8f),
                new GradientAlphaKey(0f, 1),
            ],
            colorKeys =
            [
                new GradientColorKey(Color.white, 0),
                new GradientColorKey(Color.white, 1)
            ]
        };

        newVisual.invalidColorGradient = new Gradient
        {
            mode = GradientMode.Blend,
            alphaKeys =
            [
                new GradientAlphaKey(0.2f, 0),
                new GradientAlphaKey(0.2f, 1),
            ],
            colorKeys =
            [
                new GradientColorKey(Color.white, 0),
                new GradientColorKey(Color.white, 1)
            ]
        };

        newVisual.validColorGradient = new Gradient
        {
            mode = GradientMode.Blend,
            alphaKeys =
            [
                new GradientAlphaKey(1, 0),
                new GradientAlphaKey(1, 1),
            ],
            colorKeys =
            [
                new GradientColorKey(Color.white, 0),
                new GradientColorKey(Color.white, 1)
            ]
        };
    }

    private enum ActiveController
    {
        Left,
        Right
    }
}
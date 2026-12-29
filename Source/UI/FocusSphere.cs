using UnityEngine;

namespace RepoXR.UI;

public class FocusSphere : MonoBehaviour
{
    private const float RESTRICTION_SCALE = 0.92f;

    private static readonly int Restriction = Shader.PropertyToID("_Restriction");

    [SerializeField] protected Renderer renderer;
    [SerializeField] protected AnimationCurve animIn;
    [SerializeField] protected AnimationCurve animOut;

    private Transform camera;

    private Transform? lookAtTarget;
    private float lookAtTimer;
    private float lookAtSpeed;
    private float lookAtStrength;

    private float strengthLerp;

    private void Awake()
    {
        renderer.material.SetFloat(Restriction, 0f);

        camera = Camera.main!.transform;
    }

    private void Update()
    {
        transform.localPosition = camera.localPosition;

        var hasTarget = lookAtTarget != null;
        var visible = hasTarget && lookAtTimer > 0;

        strengthLerp = Mathf.Clamp01(strengthLerp + (visible ? lookAtSpeed : -lookAtSpeed) * Time.deltaTime);

        if (lookAtTimer > 0)
        {
            lookAtTimer = Mathf.Max(0, lookAtTimer - Time.deltaTime);

            renderer.material.SetFloat(Restriction, animIn.Evaluate(strengthLerp) * lookAtStrength * RESTRICTION_SCALE);
        }
        else if (strengthLerp > 0)
            renderer.material.SetFloat(Restriction,
                animOut.Evaluate(strengthLerp) * lookAtStrength * RESTRICTION_SCALE);

        if (hasTarget && strengthLerp > 0)
            transform.LookAt(lookAtTarget);
    }

    public void SetLookAtTarget(Transform target, float time, float speed, float strength)
    {
        lookAtTarget = target;
        lookAtTimer = time;
        lookAtSpeed = speed;
        lookAtStrength = Mathf.Clamp01(strength);
    }
}
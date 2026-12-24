using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RepoXR.Input.Processors;

[PublicAPI]
public class Vector2AxisDeadzone : InputProcessor<Vector2>
{
    public float min;
    public float max = 1f;

    public override Vector2 Process(Vector2 value, InputControl control)
    {
            return new Vector2(ProcessAxis(value.x), ProcessAxis(value.y));
    }

    private float ProcessAxis(float value)
    {
        var abs = Mathf.Abs(value);

        if (abs < min)
            return 0;

        return Mathf.Sign(value) * Mathf.InverseLerp(min, max, abs);
    }

    public static void Initialize()
    {
        InputSystem.RegisterProcessor<Vector2AxisDeadzone>();
    }
}
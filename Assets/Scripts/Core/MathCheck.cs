using UnityEngine;

// Guards for values coming from tuning, physics or other systems.
public static class MathCheck
{
    public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    public static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
}

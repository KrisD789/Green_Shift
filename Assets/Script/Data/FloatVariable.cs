using UnityEngine;

[CreateAssetMenu(fileName = "NewFloatVariable", menuName = "GreenShift/Data/Float Variable")]
public class FloatVariable : ScriptableObject
{
    public float Value;
    public float MaxValue = 100f;

    public void ResetValue(float defaultValue = 0f)
    {
        Value = defaultValue;
    }
}
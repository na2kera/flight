using UnityEngine;

/// <summary>
/// Spins the propeller around its local Z (nose) axis.
/// Attach to the SP_Propeller node of the Seaplane model.
/// </summary>
public class PropellerSpin : MonoBehaviour
{
    [SerializeField] private float rpm = 1200f;

    public float Rpm
    {
        get => rpm;
        set => rpm = value;
    }

    void Update()
    {
        // rpm * 360 / 60 = rpm * 6 degrees per second
        transform.Rotate(0f, 0f, rpm * 6f * Time.deltaTime, Space.Self);
    }
}

using UnityEngine;

/// <summary>
/// Spins the propeller around the aircraft's nose axis.
/// The spin axis is derived from the rig root's forward at startup,
/// so FBX node orientations don't matter.
/// </summary>
public class PropellerSpin : MonoBehaviour
{
    [SerializeField] private float rpm = 1200f;

    private Vector3 localAxis = Vector3.forward;

    public float Rpm
    {
        get => rpm;
        set => rpm = value;
    }

    void Start()
    {
        var noseDir = transform.root.forward;
        localAxis = transform.InverseTransformDirection(noseDir).normalized;
    }

    void Update()
    {
        transform.Rotate(localAxis, rpm * 6f * Time.deltaTime, Space.Self);
    }
}

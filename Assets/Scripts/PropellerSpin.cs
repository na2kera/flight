using UnityEngine;
using Flight;

/// <summary>
/// Spins the propeller around the aircraft's nose axis.
/// If a PlaneController exists in the parents, RPM follows its speed
/// (throttle response comes for free since CurrentSpeed is already smoothed);
/// otherwise the fixed rpm value is used.
/// The spin axis is derived from the rig root's forward at startup,
/// so FBX node orientations don't matter.
/// </summary>
public class PropellerSpin : MonoBehaviour
{
    [SerializeField] private float rpm = 1200f;        // fallback when no PlaneController is found
    [SerializeField] private float rpmPerSpeed = 30f;  // rpm per (m/s): cruise 45 -> 1350rpm, max 80 -> 2400rpm

    private PlaneController plane;
    private Vector3 localAxis = Vector3.forward;

    public float Rpm
    {
        get => rpm;
        set => rpm = value;
    }

    void Start()
    {
        plane = GetComponentInParent<PlaneController>();
        var noseDir = transform.root.forward;
        localAxis = transform.InverseTransformDirection(noseDir).normalized;
    }

    void Update()
    {
        float currentRpm = plane != null ? plane.CurrentSpeed * rpmPerSpeed : rpm;
        transform.Rotate(localAxis, currentRpm * 6f * Time.deltaTime, Space.Self);
    }
}

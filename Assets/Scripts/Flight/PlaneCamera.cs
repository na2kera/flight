using UnityEngine;

namespace Flight
{
    /// <summary>三人称追従カメラ。機体の後方上空から滑らかに追いかける。</summary>
    public class PlaneCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 14f;
        [SerializeField] private float height = 5f;
        [SerializeField] private float followResponse = 4f;
        [SerializeField] private float lookUpOffset = 2f;

        public void SetTarget(Transform t) => target = t;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 1e-4f) flatForward = transform.forward;
            flatForward.Normalize();

            Vector3 desired = target.position - flatForward * distance + Vector3.up * height;
            float k = 1f - Mathf.Exp(-followResponse * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, k);
            transform.LookAt(target.position + Vector3.up * lookUpOffset);
        }
    }
}

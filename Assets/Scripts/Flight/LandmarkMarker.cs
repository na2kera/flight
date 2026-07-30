using UnityEngine;

namespace Flight
{
    /// <summary>
    /// iポイント風マーカーの制御。常にカメラの方を向くビルボードで、
    /// 対応するランドマークが発見されると波紋を止めて表示を薄くする。
    /// </summary>
    public class LandmarkMarker : MonoBehaviour
    {
        [SerializeField] private Renderer discRenderer;
        [SerializeField] private GameObject ringsRoot;

        private Landmark landmark;

        public void Bind(Renderer disc, GameObject rings)
        {
            discRenderer = disc;
            ringsRoot = rings;
        }

        private void Awake()
        {
            landmark = GetComponentInParent<Landmark>();
        }

        private void OnEnable() => Landmark.OnDiscovered += HandleDiscovered;
        private void OnDisable() => Landmark.OnDiscovered -= HandleDiscovered;

        private void HandleDiscovered(Landmark lm)
        {
            if (lm != landmark) return;
            if (ringsRoot != null) ringsRoot.SetActive(false);
            if (discRenderer != null)
            {
                var c = discRenderer.material.color;
                c.a = 0.35f;
                discRenderer.material.color = c;
            }
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}

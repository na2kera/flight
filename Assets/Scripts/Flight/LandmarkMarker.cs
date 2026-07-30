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
            StartCoroutine(ShrinkAndHide());
        }

        /// <summary>取得したマークは素早く縮んで消える(演出の主役は機体側のバーストに任せる)。</summary>
        private System.Collections.IEnumerator ShrinkAndHide()
        {
            if (ringsRoot != null) ringsRoot.SetActive(false);
            const float shrinkTime = 0.25f;
            Vector3 startScale = transform.localScale;
            float t = 0f;
            while (t < shrinkTime)
            {
                t += Time.deltaTime;
                transform.localScale = startScale * Mathf.Max(0f, 1f - t / shrinkTime);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}

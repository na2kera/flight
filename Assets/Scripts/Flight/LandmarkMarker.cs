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
        [SerializeField] private Material dissolveGlowMaterial;

        private Landmark landmark;

        public void Bind(Renderer disc, GameObject rings, Material dissolveGlow)
        {
            discRenderer = disc;
            ringsRoot = rings;
            dissolveGlowMaterial = dissolveGlow;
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

            // 光に包まれて溶ける+緑のスパークルが散る(本家の取得演出風)
            if (dissolveGlowMaterial != null)
            {
                float markerScale = discRenderer != null ? discRenderer.transform.localScale.x : 28f;
                MarkerDissolveEffect.Spawn(transform.position, dissolveGlowMaterial, markerScale);
            }

            StartCoroutine(ShrinkAndHide());
        }

        /// <summary>マーク本体は光に紛れて素早く縮んで消える。</summary>
        private System.Collections.IEnumerator ShrinkAndHide()
        {
            if (ringsRoot != null) ringsRoot.SetActive(false);
            const float shrinkTime = 0.15f;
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

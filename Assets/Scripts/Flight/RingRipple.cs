using UnityEngine;

namespace Flight
{
    /// <summary>iポイントの周囲に広がる波紋リング。拡大しながらフェードアウトを繰り返す。</summary>
    [RequireComponent(typeof(Renderer))]
    public class RingRipple : MonoBehaviour
    {
        [SerializeField] private float period = 2.4f;
        [SerializeField] private float phase;
        [SerializeField] private float startScale = 30f;
        [SerializeField] private float endScale = 68f;
        [SerializeField] private Color color = new Color(0.25f, 0.55f, 1f, 0.85f);

        private Renderer rend;

        public void SetPhase(float p) => phase = p;

        private void Awake()
        {
            rend = GetComponent<Renderer>();
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.time / period + phase, 1f);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            var c = color;
            c.a *= 1f - t; // 広がりきるほど薄くなる
            rend.material.color = c;
        }
    }
}

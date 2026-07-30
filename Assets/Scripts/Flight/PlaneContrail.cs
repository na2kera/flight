using UnityEngine;

namespace Flight
{
    /// <summary>
    /// 機体後方に伸びる飛行機雲。TrailRendererをコードで構成する。
    /// 本家(Wii Sports Resort)の見た目に寄せて、機体側は細く後方ほど広がる白い半透明とし、
    /// 一定時間でフェードアウトして消える。パラメータはInspectorで調整可能。
    /// </summary>
    [RequireComponent(typeof(TrailRenderer))]
    public class PlaneContrail : MonoBehaviour
    {
        [Tooltip("軌跡が消えるまでの秒数")]
        [SerializeField] private float lifetime = 3f;
        [Tooltip("機体側(最新部分)の幅 m")]
        [SerializeField] private float startWidth = 0.5f;
        [Tooltip("末尾(最も古い部分)の幅 m")]
        [SerializeField] private float endWidth = 5f;
        [Tooltip("本家風の淡い青みがかった白")]
        [SerializeField] private Color color = new Color(0.92f, 0.97f, 1f, 0.75f);

        private void Awake()
        {
            Configure();
        }

        private void OnValidate()
        {
            if (TryGetComponent<TrailRenderer>(out _)) Configure();
        }

        private void Configure()
        {
            var trail = GetComponent<TrailRenderer>();
            trail.time = lifetime;
            trail.minVertexDistance = 0.5f;
            // 幅・色のカーブはt=0が機体側(最新)、t=1が末尾(最も古い部分)
            trail.widthCurve = AnimationCurve.Linear(0f, startWidth, 1f, endWidth);

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(color, 0f),
                    new GradientColorKey(color, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(color.a, 0f),
                    new GradientAlphaKey(color.a * 0.55f, 0.5f),
                    new GradientAlphaKey(0f, 1f),
                });
            trail.colorGradient = grad;

            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Tile; // 幅方向のフェードだけを全長に適用する
            trail.numCapVertices = 4;
            trail.numCornerVertices = 2;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
        }
    }
}

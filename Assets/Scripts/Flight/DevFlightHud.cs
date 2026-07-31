using System.Collections.Generic;
using UnityEngine;

namespace Flight
{
    /// <summary>
    /// 技術検証用の最小HUD。FPS・速度・高度・発見トースト・クロスヘアを表示する。
    /// 検証基準③(60fps)の計測のため、開始5秒後からのFPS統計をログと静的プロパティに出す。
    /// </summary>
    public class DevFlightHud : MonoBehaviour
    {
        [SerializeField] private PlaneController plane;

        private float smoothedDt;
        private int discoveredCount;

        // 発見バナー(本家風: 緑の地名バー+白い説明パネル)
        private Landmark bannerLandmark;
        private float bannerShownAt = -100f;
        private const float BannerDuration = 5.5f;
        private const float BannerSlideTime = 0.3f;
        private readonly Dictionary<Color, Texture2D> solidTexCache = new Dictionary<Color, Texture2D>();

        private float statStartTime;
        private int frames;
        private float accumDt;
        private float worstDt;

        /// <summary>直近のFPS統計(検証用に外部から読める)。</summary>
        public static string FpsReport { get; private set; } = "";

        public void SetPlane(PlaneController p) => plane = p;

        private void OnEnable()
        {
            Landmark.OnDiscovered += HandleDiscovered;
            statStartTime = Time.time + 5f;
        }

        private void OnDisable()
        {
            Landmark.OnDiscovered -= HandleDiscovered;
        }

        private void HandleDiscovered(Landmark lm)
        {
            discoveredCount++;
            bannerLandmark = lm;
            bannerShownAt = Time.time;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            smoothedDt = smoothedDt <= 0f ? dt : Mathf.Lerp(smoothedDt, dt, 0.1f);

            if (Time.time < statStartTime) return;
            frames++;
            accumDt += dt;
            worstDt = Mathf.Max(worstDt, dt);
            if (frames % 300 == 0)
            {
                FpsReport = $"avg={frames / accumDt:F1}fps worst={1f / worstDt:F1}fps frames={frames}";
                Debug.Log($"[DevFlightHud] {FpsReport}");
            }
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            float fps = smoothedDt > 0f ? 1f / smoothedDt : 0f;
            GUI.Label(new Rect(10, 10, 400, 25), $"FPS: {fps:F0}", style);
            if (plane != null)
            {
                GUI.Label(new Rect(10, 35, 400, 25), $"速度: {plane.CurrentSpeed * 3.6f:F0} km/h", style);
                GUI.Label(new Rect(10, 60, 400, 25), $"高度: {plane.transform.position.y:F0} m", style);
            }
            GUI.Label(new Rect(10, 85, 400, 25), $"発見: {discoveredCount}", style);

            // クロスヘア(中央の点)
            GUI.Label(new Rect(Screen.width / 2f - 10, Screen.height / 2f - 12, 20, 24), "・", style);

            DrawDiscoveryBanner();
        }

        /// <summary>本家風の発見バナー(画面左下: 緑の地名バー+白い説明パネル)を描く。</summary>
        private void DrawDiscoveryBanner()
        {
            if (bannerLandmark == null) return;
            float bt = Time.time - bannerShownAt;
            if (bt > BannerDuration) return;

            // スライドイン/アウト
            float slideIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bt / BannerSlideTime));
            float slideOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((BannerDuration - bt) / BannerSlideTime));
            float slide = Mathf.Min(slideIn, slideOut);
            float x = Mathf.Lerp(-620f, 20f, slide);
            float h = Screen.height;

            // 地名バー(緑)
            var barRect = new Rect(x, h - 175f, 480f, 46f);
            GUI.DrawTexture(barRect, SolidTex(new Color(0.10f, 0.52f, 0.30f, 0.95f)));

            // iアイコン(白い角丸風の四角+緑のi)
            var iconRect = new Rect(x + 8f, h - 169f, 34f, 34f);
            GUI.DrawTexture(iconRect, SolidTex(new Color(0.97f, 0.97f, 0.95f, 1f)));
            var iconStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            };
            iconStyle.normal.textColor = new Color(0.05f, 0.47f, 0.33f);
            GUI.Label(iconRect, "i", iconStyle);

            var nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
            };
            nameStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x + 52f, h - 175f, 420f, 46f), bannerLandmark.DisplayName, nameStyle);

            // 説明パネル(白)
            if (!string.IsNullOrEmpty(bannerLandmark.Description))
            {
                var descRect = new Rect(x + 24f, h - 122f, 540f, 44f);
                GUI.DrawTexture(descRect, SolidTex(new Color(0.97f, 0.97f, 0.97f, 0.92f)));
                var descStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15, alignment = TextAnchor.MiddleLeft,
                };
                descStyle.normal.textColor = new Color(0.15f, 0.15f, 0.15f);
                GUI.Label(new Rect(x + 38f, h - 122f, 520f, 44f), bannerLandmark.Description, descStyle);
            }
        }

        /// <summary>単色テクスチャをキャッシュしつつ返す(OnGUIの矩形塗りつぶし用)。</summary>
        private Texture2D SolidTex(Color color)
        {
            if (solidTexCache.TryGetValue(color, out var tex) && tex != null) return tex;
            tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            solidTexCache[color] = tex;
            return tex;
        }
    }
}

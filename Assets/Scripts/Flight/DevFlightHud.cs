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
        private string toast;
        private float toastUntil;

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
            toast = $"発見! {lm.DisplayName}";
            toastUntil = Time.time + 4f;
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

            if (Time.time < toastUntil)
            {
                var toastStyle = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height * 0.2f, 400, 44), toast, toastStyle);
            }
        }
    }
}

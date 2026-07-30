using UnityEngine;
using UnityEngine.InputSystem;

namespace Flight
{
    /// <summary>
    /// アーケード操作の飛行機コントローラ(遊覧飛行スタイル)。
    /// スティックを傾けるとバンクし、バンクに応じて旋回する。スティックを離すと自動で水平に戻る。
    /// 失速・墜落の概念はなし(衝突時の挙動は本家調査後に別途実装する)。
    /// </summary>
    public class PlaneController : MonoBehaviour
    {
        [Header("速度 (m/s)")]
        [SerializeField] private float cruiseSpeed = 45f;
        [SerializeField] private float minSpeed = 25f;
        [SerializeField] private float maxSpeed = 80f;
        [SerializeField] private float acceleration = 25f;

        [Header("姿勢・旋回")]
        [SerializeField] private float maxPitchDeg = 40f;
        [SerializeField] private float maxRollDeg = 60f;
        [SerializeField] private float pitchResponse = 3f;
        [SerializeField] private float rollResponse = 3f;
        [SerializeField] private float maxTurnRateDegPerSec = 30f;

        [Header("高度制限")]
        [SerializeField] private float minAltitude = 5f;

        [Header("トラックパッド/マウス操作")]
        [Tooltip("カーソルの画面中央からのずれを仮想スティックにする(行きたい方向を指す操作)")]
        [SerializeField] private bool enableMouseSteering = true;
        [Tooltip("画面高さの何割のカーソル移動で最大舵になるか")]
        [SerializeField] [Range(0.1f, 1f)] private float mouseSteerRadius = 0.35f;
        [SerializeField] private float mouseDeadZone = 0.08f;
        [Tooltip("2本指スクロール1ノッチあたりのスロットル変化量")]
        [SerializeField] private float scrollThrottleStep = 0.02f;
        [Tooltip("スクロールで加速する向きを反転する(macOSのナチュラルスクロール設定に合わせて調整)")]
        [SerializeField] private bool invertScrollThrottle;

        private float mouseThrottle; // スクロールで増減する持続スロットル [-1, 1]

        private float speed;
        private float yawDeg;
        private float pitchDeg;
        private float rollDeg;

        public float CurrentSpeed => speed;

        private void Start()
        {
            speed = cruiseSpeed;
            yawDeg = transform.eulerAngles.y;
        }

        private void Update()
        {
            ReadInput(out Vector2 stick, out float throttle);
            float dt = Time.deltaTime;

            // 入力に応じた目標姿勢へ滑らかに追従(スティックを離すと水平へ戻る)
            float targetPitch = stick.y * maxPitchDeg; // スティック前倒し(+y)=機首下げ
            float targetRoll = -stick.x * maxRollDeg;  // スティック右=右バンク
            pitchDeg = Mathf.Lerp(pitchDeg, targetPitch, 1f - Mathf.Exp(-pitchResponse * dt));
            rollDeg = Mathf.Lerp(rollDeg, targetRoll, 1f - Mathf.Exp(-rollResponse * dt));

            // バンク・トゥ・ターン: バンク角に比例してヨーが変化する
            yawDeg += (-rollDeg / maxRollDeg) * maxTurnRateDegPerSec * dt;

            // スロットル: 正で加速・負で減速、無操作時は巡航速度へ戻る
            float targetSpeed = throttle > 0f
                ? Mathf.Lerp(cruiseSpeed, maxSpeed, throttle)
                : throttle < 0f
                    ? Mathf.Lerp(cruiseSpeed, minSpeed, -throttle)
                    : cruiseSpeed;
            speed = Mathf.MoveTowards(speed, targetSpeed, acceleration * dt);

            transform.rotation = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);
            Vector3 pos = transform.position + transform.forward * (speed * dt);
            if (pos.y < minAltitude)
            {
                pos.y = minAltitude;
                pitchDeg = Mathf.Min(pitchDeg, 0f); // 地面付近ではそれ以上の機首下げを止める
            }
            transform.position = pos;
        }

        /// <summary>
        /// ゲームパッド優先・トラックパッド(マウス)/キーボード補助で入力を読む。
        /// パッド: 左スティック=姿勢 / 右トリガー=加速 / 左トリガー=減速
        /// トラックパッド: カーソルで行きたい方向を指す(上=上昇・右=右旋回) / 2本指スクロール=加減速
        /// キーボード: WASD=姿勢(W=機首下げ) / 左Shift=加速 / 左Ctrl=減速
        /// </summary>
        private void ReadInput(out Vector2 stick, out float throttle)
        {
            stick = Vector2.zero;
            throttle = 0f;

            var gp = Gamepad.current;
            if (gp != null)
            {
                stick = gp.leftStick.ReadValue();
                throttle = gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
            }

            var mouse = Mouse.current;
            if (enableMouseSteering && mouse != null && stick == Vector2.zero)
            {
                // カーソルの中央からのずれ → 仮想スティック(上に動かすと上昇なのでyは反転)
                var center = new Vector2(Screen.width, Screen.height) * 0.5f;
                float radius = Screen.height * mouseSteerRadius;
                Vector2 offset = (mouse.position.ReadValue() - center) / radius;
                offset = Vector2.ClampMagnitude(offset, 1f);
                if (offset.magnitude > mouseDeadZone) stick = new Vector2(offset.x, -offset.y);

                // 2本指スクロールでスロットルを持続的に調整
                float scrollY = mouse.scroll.ReadValue().y;
                if (invertScrollThrottle) scrollY = -scrollY;
                if (Mathf.Abs(scrollY) > 0.01f)
                    mouseThrottle = Mathf.Clamp(mouseThrottle + scrollY * scrollThrottleStep, -1f, 1f);
                if (throttle == 0f) throttle = mouseThrottle;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                var kbStick = Vector2.zero;
                if (kb.wKey.isPressed) kbStick.y += 1f;
                if (kb.sKey.isPressed) kbStick.y -= 1f;
                if (kb.dKey.isPressed) kbStick.x += 1f;
                if (kb.aKey.isPressed) kbStick.x -= 1f;
                if (kbStick != Vector2.zero) stick = kbStick;
                if (kb.leftShiftKey.isPressed) throttle = 1f;
                else if (kb.leftCtrlKey.isPressed) throttle = -1f;
            }

            if (stick.sqrMagnitude > 1f) stick.Normalize();
            if (stick.magnitude < 0.08f) stick = Vector2.zero; // デッドゾーン
        }
    }
}

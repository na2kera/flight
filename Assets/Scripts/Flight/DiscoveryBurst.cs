using UnityEngine;

namespace Flight
{
    /// <summary>
    /// 発見時のバースト演出。白い閃光と放射状のレイが一気に広がったあと、
    /// 機体へ吸い込まれるように収束しながら消える。
    /// </summary>
    public class DiscoveryBurst : MonoBehaviour
    {
        private Transform followTarget;
        private Material glowMat;
        private Material raysMat;
        private float duration = 0.9f;
        private const float ExpandRatio = 0.25f; // 前半は拡大、残りで吸収
        private const float MaxScale = 46f;

        private float elapsed;
        private Transform glow;
        private Transform rays;
        private Renderer glowRend;
        private Renderer raysRend;
        private readonly Color glowColor = Color.white;
        private readonly Color raysColor = new Color(0.55f, 1f, 0.6f, 0.9f);

        public static void Spawn(Transform target, Material glowMaterial, Material raysMaterial, float durationScale = 1f)
        {
            var go = new GameObject("DiscoveryBurst");
            var burst = go.AddComponent<DiscoveryBurst>();
            burst.followTarget = target;
            burst.glowMat = glowMaterial;
            burst.raysMat = raysMaterial;
            burst.duration = 0.9f * Mathf.Max(0.1f, durationScale);
            burst.Build();
        }

        private void Build()
        {
            rays = CreateQuad("Rays", raysMat);
            glow = CreateQuad("Glow", glowMat);
            UpdatePose(0f);
        }

        private Transform CreateQuad(string name, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            var r = q.GetComponent<Renderer>();
            r.material = mat; // ランタイムのインスタンスにして個別にフェードさせる
            if (name == "Glow") glowRend = r; else raysRend = r;
            return q.transform;
        }

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            UpdatePose(t);
            if (t >= 1f) Destroy(gameObject);
        }

        private void UpdatePose(float t)
        {
            var cam = Camera.main;
            if (cam == null || followTarget == null)
            {
                Destroy(gameObject);
                return;
            }

            // 機体の少し奥(カメラから見て背面側)に置き、機体が手前に見えるようにする
            Vector3 back = (followTarget.position - cam.transform.position).normalized;
            transform.position = followTarget.position + back * 6f;
            transform.rotation = Quaternion.LookRotation(back);

            float scale;
            float alpha;
            if (t < ExpandRatio)
            {
                float e = t / ExpandRatio;
                scale = Mathf.Lerp(4f, MaxScale, 1f - (1f - e) * (1f - e)); // ease-outで一気に弾ける
                alpha = 1f;
            }
            else
            {
                float e = (t - ExpandRatio) / (1f - ExpandRatio);
                scale = Mathf.Lerp(MaxScale, 0.5f, e * e); // ease-inで機体へ吸い込まれる
                alpha = 1f - e * e;
            }

            glow.localScale = Vector3.one * scale;
            rays.localScale = Vector3.one * (scale * 1.35f);
            rays.localRotation = Quaternion.Euler(0f, 0f, elapsed / duration * 45f); // ゆっくり回転

            var gc = glowColor; gc.a *= alpha;
            glowRend.material.color = gc;
            var rc = raysColor; rc.a *= alpha;
            raysRend.material.color = rc;
        }
    }
}

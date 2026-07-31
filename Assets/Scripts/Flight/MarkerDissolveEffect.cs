using System.Collections.Generic;
using UnityEngine;

namespace Flight
{
    /// <summary>
    /// 取得したiポイントが白い光に包まれて溶け、緑の粒(スパークル)が飛び散る演出。
    /// 本家の取得時のマーカー側エフェクトを再現したもの。
    /// </summary>
    public class MarkerDissolveEffect : MonoBehaviour
    {
        private const float GlowDuration = 0.6f;
        private const float SparkleDuration = 1.1f;
        private const int SparkleCount = 14;

        private Material baseMat;
        private Transform glow;
        private Renderer glowRend;
        private readonly Color glowColor = new Color(0.88f, 0.96f, 1f, 0.95f);
        private readonly Color sparkleColor = new Color(0.55f, 1f, 0.6f, 0.95f);
        private float glowStartScale = 34f;
        private float elapsed;

        private class Sparkle
        {
            public Transform Tr;
            public Renderer Rend;
            public Vector3 Vel;
            public float Scale;
        }

        private readonly List<Sparkle> sparkles = new List<Sparkle>();

        public static void Spawn(Vector3 position, Material glowMaterial, float markerScale)
        {
            var go = new GameObject("MarkerDissolveEffect");
            go.transform.position = position;
            var fx = go.AddComponent<MarkerDissolveEffect>();
            fx.baseMat = glowMaterial;
            fx.glowStartScale = markerScale * 1.25f;
            fx.Build();
        }

        private void Build()
        {
            glow = CreateQuad("Glow", out glowRend);
            glow.localScale = Vector3.one * glowStartScale;

            for (int i = 0; i < SparkleCount; i++)
            {
                var s = new Sparkle();
                s.Tr = CreateQuad($"Sparkle{i}", out s.Rend);
                s.Scale = 1.5f + Random.value * 2.5f;
                s.Tr.localScale = Vector3.one * s.Scale;
                s.Vel = Random.onUnitSphere * (7f + Random.value * 12f);
                sparkles.Add(s);
            }
        }

        private Transform CreateQuad(string name, out Renderer rend)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            rend = q.GetComponent<Renderer>();
            rend.material = baseMat; // インスタンス化して個別にフェードさせる
            return q.transform;
        }

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            var cam = Camera.main;
            if (cam == null)
            {
                Destroy(gameObject);
                return;
            }
            var look = Quaternion.LookRotation(transform.position - cam.transform.position);

            // 光の玉: マーカーを包みながら少し膨らんで消える
            float gt = Mathf.Clamp01(elapsed / GlowDuration);
            glow.rotation = look;
            glow.localScale = Vector3.one * (glowStartScale * (1f + gt * 0.8f));
            var gc = glowColor;
            gc.a *= 1f - gt * gt;
            glowRend.material.color = gc;
            glow.gameObject.SetActive(gt < 1f);

            // スパークル: 減速しながら散って消える
            float st = Mathf.Clamp01(elapsed / SparkleDuration);
            foreach (var s in sparkles)
            {
                s.Tr.position += s.Vel * Time.deltaTime;
                s.Vel *= Mathf.Max(0f, 1f - 1.5f * Time.deltaTime);
                s.Tr.rotation = look;
                s.Tr.localScale = Vector3.one * (s.Scale * (1f - st * 0.6f));
                var sc = sparkleColor;
                sc.a *= 1f - st;
                s.Rend.material.color = sc;
            }

            if (elapsed >= SparkleDuration) Destroy(gameObject);
        }
    }
}

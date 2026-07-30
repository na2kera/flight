using UnityEngine;

namespace Flight
{
    /// <summary>ランドマーク発見時に、機体へ吸い込まれる光のバースト演出を再生する。</summary>
    public class DiscoveryBurstSpawner : MonoBehaviour
    {
        [SerializeField] private Material glowMaterial;
        [SerializeField] private Material raysMaterial;

        public void Bind(Material glow, Material rays)
        {
            glowMaterial = glow;
            raysMaterial = rays;
        }

        private void OnEnable() => Landmark.OnDiscovered += HandleDiscovered;
        private void OnDisable() => Landmark.OnDiscovered -= HandleDiscovered;

        private void HandleDiscovered(Landmark lm) => SpawnBurst();

        /// <summary>演出を再生する(検証用にスロー再生も指定可能)。</summary>
        public void SpawnBurst(float durationScale = 1f)
        {
            if (glowMaterial == null || raysMaterial == null) return;
            DiscoveryBurst.Spawn(transform, glowMaterial, raysMaterial, durationScale);
        }
    }
}

using System;
using UnityEngine;

namespace Flight
{
    /// <summary>通過すると「発見」となる観光ランドマーク(本家のiポイント相当)。</summary>
    [RequireComponent(typeof(SphereCollider))]
    public class Landmark : MonoBehaviour
    {
        [SerializeField] private string displayName = "ランドマーク";
        [SerializeField] [TextArea] private string description = "";

        public bool Discovered { get; private set; }
        public string DisplayName => displayName;
        public string Description => description;

        public static event Action<Landmark> OnDiscovered;

        public void Initialize(string name, string desc)
        {
            displayName = name;
            description = desc;
        }

        private void Reset()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Discovered) return;
            if (!other.CompareTag("Player")) return;
            Discovered = true;
            Debug.Log($"[Landmark] 発見: {displayName}");
            OnDiscovered?.Invoke(this);
        }
    }
}

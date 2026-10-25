using UnityEngine;

namespace EmeraldFalls
{
    public sealed class EmeraldPickup : MonoBehaviour
    {
        public enum Kind { Coin, Crystal, Health, Amber, Treasure, Energy }
        public Kind kind;
        public float phase;
        Vector3 origin;
        void Start() { origin = transform.position; }
        void Update()
        {
            if (kind != Kind.Treasure)
                transform.position = origin + Vector3.up * Mathf.Sin(Time.time * 2.6f + phase) * 0.12f;
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<EmeraldPlayer>();
            if (player && player.Collect(kind)) Destroy(gameObject);
        }
    }
}

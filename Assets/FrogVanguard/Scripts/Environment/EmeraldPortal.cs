using UnityEngine;
namespace EmeraldFalls
{
    public sealed class EmeraldPortal : MonoBehaviour
    {
        public bool finalPortal;
        public Vector3 respawnPosition;
        public Transform respawnPoint;
        public bool useLocalRespawn = true;
        public Vector3 localRespawnOffset = new Vector3(-1.1f, .12f, 0);
        public Vector3 RespawnPosition => respawnPoint ? respawnPoint.position
            : useLocalRespawn ? transform.TransformPoint(localRespawnOffset) : respawnPosition;
        bool activated;
        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<EmeraldPlayer>();
            if (!player) return;
            if (finalPortal) player.Complete();
            else if (!activated) { player.SetCheckpoint(RespawnPosition); activated = true; VanguardAudio.Play("Pickup", .8f); }
        }
        void Update()
        {
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer) renderer.color = activated ? new Color(0.72f,1,0.85f) : Color.Lerp(Color.white,new Color(0.76f,0.93f,1),0.5f+0.5f*Mathf.Sin(Time.time*2));
        }
    }
}

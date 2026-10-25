using UnityEngine;
namespace EmeraldFalls
{
    public sealed class EmeraldHazard : MonoBehaviour
    {
        void OnTriggerStay2D(Collider2D other)
        {
            var player = other.GetComponentInParent<EmeraldPlayer>();
            if (player) player.TakeDamage(transform.position);
        }
    }
}

using UnityEngine;
namespace EmeraldFalls
{
    public struct VanguardHit
    {
        public int amount;
        public Vector2 direction;
        public float knockback, poison;
        public bool heavy;
        public GameObject source;
        public VanguardHit(int amount,Vector2 direction,float knockback,GameObject source,bool heavy=false,float poison=0)
        {this.amount=amount;this.direction=direction;this.knockback=knockback;this.source=source;this.heavy=heavy;this.poison=poison;}
    }
    public interface IVanguardDamageable { bool ReceiveHit(VanguardHit hit); }
}

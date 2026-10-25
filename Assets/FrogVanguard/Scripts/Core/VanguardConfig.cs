using System;
using UnityEngine;

namespace EmeraldFalls
{
    [Serializable] public sealed class VanguardAnimationSet
    {
        public Sprite[] idle=Array.Empty<Sprite>(),run=Array.Empty<Sprite>(),jump=Array.Empty<Sprite>(),doubleJump=Array.Empty<Sprite>(),
            slam=Array.Empty<Sprite>(),attackA=Array.Empty<Sprite>(),attackB=Array.Empty<Sprite>(),airAttack=Array.Empty<Sprite>(),
            hurt=Array.Empty<Sprite>(),transform=Array.Empty<Sprite>(),revert=Array.Empty<Sprite>();
    }
    [Serializable] public sealed class VanguardEnemyArt
    {
        public EmeraldEnemy.Species species;
        public Sprite[] frames;
        public int health=3;
    }
    [CreateAssetMenu(menuName="Frog Vanguard/Game Configuration")]
    public sealed class VanguardConfig : ScriptableObject
    {
        public string gameTitle="Frog Vanguard";
        public string subtitle="Emerald Falls";
        public string gameplayScene="Assets/FrogVanguard/Scenes/EmeraldFalls.unity";
        public string menuScene="Assets/FrogVanguard/Scenes/MainMenu.unity";
        public LayerMask groundMask, enemyMask;
        public const float PowerDuration=6f;
        [Header("Movement and abilities")]
        public float moveSpeed=6.7f, jumpSpeed=11.8f, secondJumpSpeed=11.2f;
        public float dashSpeed=22, dashDuration=.16f, dashCooldown=.8f;
        public float blinkRange=3.8f, blinkCooldown=2.4f, grappleRange=9f;
        [Header("Combat and energy")]
        public int swordDamage=1, poweredSwordDamage=3;
        public float energyPerHit=9, energyPerKill=18, energyPerPickup=25;
        public float slamRadius=1.8f, poweredSlamRadius=3.1f;
        public int slamDamage=2, poweredSlamDamage=5;
        public VanguardAnimationSet normal=new VanguardAnimationSet(), powered=new VanguardAnimationSet();
        public VanguardEnemyArt[] enemies;
        public Sprite sword, heart, coin, crystal, background;
        public Material worldMaterial, waterfallMaterial;
        public Font regularFont, titleFont;
        public AudioClip music, ambience;
        public AudioClip[] eventSounds;
        public string Title => gameTitle+": "+subtitle;
        public VanguardEnemyArt EnemyArt(EmeraldEnemy.Species species)
        { if(enemies!=null)foreach(var art in enemies)if(art.species==species)return art;return null; }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmeraldFalls
{
    [RequireComponent(typeof(Rigidbody2D),typeof(CapsuleCollider2D))]
    public sealed class EmeraldPlayer : MonoBehaviour,IVanguardDamageable
    {
        public enum ActionState { Locomotion, Dash, Grapple, Attack, SlamWindup, SlamFall, Transform, Hurt, Grabbed }
        public VanguardConfig config;
        public SpriteRenderer visual, swordVisual;
        public LineRenderer tongue;
        // Preserve serialized animation references from the existing player prefab.
        public Sprite[] idleFrames,runFrames,jumpFrames,doubleJumpFrames,smashFrames;
        public Vector3 checkpoint;
        public int Health {get;private set;}=3;
        public int Coins {get;private set;}
        public int Crystals {get;private set;}
        public bool Finished {get;private set;}
        public bool IsGrounded {get;private set;}
        public bool IsPowered {get;private set;}
        public bool IsSmashing=>State==ActionState.SlamWindup||State==ActionState.SlamFall;
        public bool Grappling=>State==ActionState.Grapple;
        public bool EnergyReady=>!IsPowered&&Energy>=99.99f;
        public float Energy {get;private set;}
        public float PowerRemaining {get;private set;}
        public float DashRemaining {get;private set;}
        public float TeleportRemaining {get;private set;}
        public float PoisonRemaining {get;private set;}
        public float GrabRemaining {get;private set;}
        public ActionState State {get;private set;}
        public Rigidbody2D Body {get;private set;}
        public float Facing=>facing;
        public int SwingCount {get;private set;}
        public int DamageEvents {get;private set;}
        public int JumpsUsed=>jumps;
        public bool HeldBy(EmeraldEnemy enemy)=>State==ActionState.Grabbed&&holder==enemy;
        CapsuleCollider2D capsule;
        EmeraldAnchor anchor;
        EmeraldEnemy holder;
        VanguardPlatform platform;
        readonly ContactPoint2D[] contacts=new ContactPoint2D[20];
        readonly RaycastHit2D[] casts=new RaycastHit2D[20];
        readonly HashSet<IVanguardDamageable> swingHits=new HashSet<IVanguardDamageable>();
        float facing=1,axis,stateTime,animTime,jumpStart,lastGrounded=-10,jumpBuffered=-10;
        float invulnerableUntil,knockbackUntil,landing,reversion,grabImmunity,poisonTick,attackDuration;
        int jumps,combo,escapePresses;
        bool queuedAttack,wasGrounded,airAttack;
        Vector2 aim,dashDirection;
        Vector3 baseVisualScale;
        ContactFilter2D solids;

        void Awake()
        {
            if(!config)config=Resources.Load<VanguardConfig>("VanguardConfig");
            Body=GetComponent<Rigidbody2D>();capsule=GetComponent<CapsuleCollider2D>();
            if(checkpoint==Vector3.zero)checkpoint=transform.position;
            baseVisualScale=visual?visual.transform.localScale:Vector3.one;
            solids=new ContactFilter2D();solids.SetLayerMask(config.groundMask);solids.useTriggers=false;
            if(tongue)tongue.enabled=false;
            ResetShape();
        }
        void Update()
        {
            if(Finished)return;
            float dt=Time.deltaTime;
            DashRemaining=Mathf.Max(0,DashRemaining-dt);TeleportRemaining=Mathf.Max(0,TeleportRemaining-dt);
            landing=Mathf.Max(0,landing-dt);reversion=Mathf.Max(0,reversion-dt);
            if(IsPowered)
            {
                PowerRemaining=Mathf.Max(0,PowerRemaining-dt);Energy=100*PowerRemaining/VanguardConfig.PowerDuration;
                if(PowerRemaining<=0)RevertPower();
            }
            if(PoisonRemaining>0&&dt>0)
            {
                PoisonRemaining=Mathf.Max(0,PoisonRemaining-dt);poisonTick-=dt;
                if(poisonTick<=0){poisonTick=1;ReceiveHit(new VanguardHit(1,Vector2.zero,0,null));}
            }
            if(VanguardSession.GameplayBlocked)
            {axis=0;jumpBuffered=-10;return;}
            axis=(VanguardControls.Held(Key.D)||VanguardControls.Held(Key.RightArrow)?1:0)
                -(VanguardControls.Held(Key.A)||VanguardControls.Held(Key.LeftArrow)?1:0);
            aim=new Vector2(axis,(VanguardControls.Held(Key.W)||VanguardControls.Held(Key.UpArrow)?1:0)
                -(VanguardControls.Held(Key.S)||VanguardControls.Held(Key.DownArrow)?1:0));
            if(axis!=0&&State!=ActionState.Attack)facing=Mathf.Sign(axis);
            bool jump=VanguardControls.Pressed(VanguardControls.Jump),attack=VanguardControls.AttackPressed;
            if(State==ActionState.Grabbed)
            {
                GrabRemaining-=dt;
                if(jump||attack)escapePresses++;
                if(GrabRemaining<=0||escapePresses>=2||!holder||!holder.gameObject.activeInHierarchy)ReleaseGrab();
            }
            else
            {
                if(jump)jumpBuffered=Time.time;
                if(attack)TryAttack();
                if(VanguardControls.Pressed(VanguardControls.Transform))TryTransform();
                if(VanguardControls.Pressed(VanguardControls.Dash))TryDash(aim);
                if(VanguardControls.Pressed(VanguardControls.Teleport))TryTeleport(aim);
                if((VanguardControls.Pressed(VanguardControls.Slam)||VanguardControls.Pressed(Key.DownArrow))&&!IsGrounded)TrySlam();
                if(VanguardControls.Pressed(VanguardControls.Grapple))TryGrapple();
                if(State==ActionState.Grapple&&!VanguardControls.Held(VanguardControls.Grapple))EndAction();
            }
            TickAction(dt);
            if(Body.position.y<-11)Respawn();
            Animate(dt);UpdateTongue();
        }
        void FixedUpdate()
        {
            if(Finished||VanguardSession.GameplayBlocked)return;
            wasGrounded=IsGrounded;IsGrounded=false;platform=null;
            int count=Body.GetContacts(contacts);
            for(int i=0;i<count;i++)if(contacts[i].normal.y>.5f)
            {
                IsGrounded=true;
                platform=contacts[i].collider?contacts[i].collider.GetComponent<VanguardPlatform>():null;
                if(!platform&&contacts[i].otherCollider)platform=contacts[i].otherCollider.GetComponent<VanguardPlatform>();
            }
            if(IsGrounded&&Body.linearVelocity.y<1)
            {
                lastGrounded=Time.time;jumps=0;
                if(!wasGrounded){landing=.17f;if(State==ActionState.SlamFall)SlamImpact();}
                if(platform)
                {
                    Vector2 carry=platform.FrameDelta;
                    if(carry.sqrMagnitude>.000001f)
                        Body.position+=carry.normalized*AllowedDistance(carry.normalized,carry.magnitude);
                }
            }
            if(State==ActionState.Grabbed)
            {
                Body.linearVelocity=Vector2.zero;
                if(holder)
                {
                    Vector2 desired=holder.GrabPoint;
                    if(ClearAt(desired,IsPowered))Body.position=desired;
                }
                return;
            }
            if(State==ActionState.Dash)
            {
                float distance=config.dashSpeed*Time.fixedDeltaTime;
                float allowed=AllowedDistance(dashDirection,distance);
                Body.linearVelocity=dashDirection*(allowed/Time.fixedDeltaTime);
                if(allowed<distance-.02f)EndAction();
                return;
            }
            if(State==ActionState.Grapple)
            {
                if(!anchor||!anchor.isActiveAndEnabled){EndAction();return;}
                Vector2 delta=(Vector2)anchor.transform.position+Vector2.up*.45f-Body.position-Vector2.up*.7f;
                Body.linearVelocity=Vector2.Lerp(Body.linearVelocity,delta.normalized*12.5f,Time.fixedDeltaTime*9);
                if(delta.magnitude<1){EndAction();Body.linearVelocity=new Vector2(facing*6,8);jumps=1;}
                return;
            }
            if(State==ActionState.SlamWindup){Body.linearVelocity=new Vector2(0,1);return;}
            if(State==ActionState.SlamFall){Body.linearVelocity=new Vector2(0,-25);return;}
            if(State==ActionState.Transform){Body.linearVelocity=Vector2.zero;return;}
            if(Time.time-jumpBuffered<.13f&&(State==ActionState.Locomotion||State==ActionState.Attack&&stateTime>.24f))
            {
                if(!IsGrounded&&jumps==0&&Time.time-lastGrounded>.11f)jumps=1;
                if(jumps<2)
                {
                    Body.linearVelocity=new Vector2(Body.linearVelocity.x,jumps==0?config.jumpSpeed:config.secondJumpSpeed);
                    jumps++;jumpStart=Time.time;jumpBuffered=-10;EndAction();landing=0;
                    VanguardAudio.Play("Jump",.5f);
                    if(jumps==2)VanguardEffect.Burst(Body.position,new Color(.3f,1,.8f,.7f),.8f);
                }
            }
            if(Time.time>=knockbackUntil)
            {
                float target=axis*config.moveSpeed*(State==ActionState.Attack&&IsGrounded?.35f:1);
                Body.linearVelocity=new Vector2(Mathf.MoveTowards(Body.linearVelocity.x,target,(IsGrounded?45:25)*Time.fixedDeltaTime),Body.linearVelocity.y);
            }
        }
        bool Available=>!Finished&&(State==ActionState.Locomotion||State==ActionState.Grapple);
        void Enter(ActionState next){State=next;stateTime=0;Body.gravityScale=next==ActionState.Dash||next==ActionState.Transform||next==ActionState.Grabbed||next==ActionState.SlamWindup?0:2.8f;}
        void EndAction(){anchor=null;holder=null;Enter(ActionState.Locomotion);}
        void TickAction(float dt)
        {
            stateTime+=dt;
            if(State==ActionState.Dash&&stateTime>=config.dashDuration)EndAction();
            else if(State==ActionState.Transform&&stateTime>=.4f)EndAction();
            else if(State==ActionState.Hurt&&stateTime>=.28f)EndAction();
            else if(State==ActionState.SlamWindup&&stateTime>=.12f)Enter(ActionState.SlamFall);
            else if(State==ActionState.Attack)
            {
                if(stateTime>=.10f&&stateTime<.24f)SwordHits();
                if(stateTime>=attackDuration)
                {if(queuedAttack&&IsGrounded){combo=(combo+1)%3;BeginAttack();}else{combo=0;EndAction();}}
            }
        }
        public bool TryAttack()
        {
            if(State==ActionState.Attack){if(stateTime>=.17f)queuedAttack=true;return false;}
            if(!Available)return false;
            BeginAttack();return true;
        }
        void BeginAttack()
        {
            airAttack=!IsGrounded;queuedAttack=false;swingHits.Clear();SwingCount++;
            attackDuration=IsPowered?.43f:.36f;Enter(ActionState.Attack);VanguardAudio.Play("Sword",IsPowered?.95f:.6f);
        }
        void SwordHits()
        {
            Vector2 center=Body.position+new Vector2(facing*(IsPowered?1.05f:.85f),IsPowered?1.15f:.85f);
            foreach(var hit in Physics2D.OverlapCircleAll(center,IsPowered?1.15f:.8f,config.enemyMask))
            {
                var target=hit.GetComponentInParent<IVanguardDamageable>();
                if(target==null||swingHits.Contains(target))continue;
                swingHits.Add(target);
                int amount=(IsPowered?config.poweredSwordDamage:config.swordDamage)+(combo==2?1:0);
                if(target.ReceiveHit(new VanguardHit(amount,new Vector2(facing,.25f),IsPowered?8:4,gameObject,IsPowered||combo==2)))
                {DamageEvents++;AddEnergy(config.energyPerHit);VanguardSession.HitStop(IsPowered?.055f:.035f);EmeraldCamera.Shake(IsPowered?.13f:.06f);}
            }
        }
        public bool TryDash(Vector2 direction)
        {
            if(!Available||DashRemaining>0)return false;
            dashDirection=direction.sqrMagnitude>.01f?direction.normalized:Vector2.right*facing;
            DashRemaining=config.dashCooldown;Enter(ActionState.Dash);
            VanguardAudio.Play("Dash");AfterImage();return true;
        }
        public bool TryTeleport(Vector2 direction)
        {
            if(!Available||TeleportRemaining>0)return false;
            direction=direction.sqrMagnitude>.01f?direction.normalized:Vector2.right*facing;
            float distance=AllowedDistance(direction,config.blinkRange);
            while(distance>=.6f&&!ClearAt(Body.position+direction*distance,IsPowered))distance-=.1f;
            if(distance<.6f){VanguardSession.Notify("No clear blink destination");return false;}
            AfterImage();EndAction();Body.position+=direction*distance;
            Body.linearVelocity=new Vector2(Body.linearVelocity.x,Mathf.Max(Body.linearVelocity.y,0));
            TeleportRemaining=config.blinkCooldown;VanguardAudio.Play("Teleport");VanguardEffect.Burst(Body.position+Vector2.up*.8f,new Color(.3f,1,1,.8f),1.2f);return true;
        }
        float AllowedDistance(Vector2 direction,float distance)
        {
            int n=Body.Cast(direction,solids,casts,distance);
            for(int i=0;i<n;i++)if(Vector2.Dot(casts[i].normal,-direction)>.35f)
                distance=Mathf.Min(distance,Mathf.Max(0,casts[i].distance-.06f));
            return distance;
        }
        bool ClearAt(Vector2 feet,bool powered)
        {
            Vector2 size=powered?new Vector2(1.01f,2.01f):new Vector2(.65f,1.20f);
            Vector2 center=feet+Vector2.up*(powered?1.12f:.72f);
            return !Physics2D.OverlapCapsule(center,size,CapsuleDirection2D.Vertical,0,config.groundMask);
        }
        public bool TryGrapple()
        {
            if(!Available)return false;
            EmeraldAnchor best=null;float near=config.grappleRange;
            // Query on a grapple press so newly enabled or instantiated hooks work too.
            foreach(var candidate in FindObjectsByType<EmeraldAnchor>(FindObjectsSortMode.None))
            {
                if(!candidate)continue;Vector2 delta=(Vector2)candidate.transform.position-Body.position;
                if(delta.y<1||delta.x*facing<-.5f||delta.magnitude>=near)continue;
                Vector2 rayOrigin=Body.position+Vector2.up*.9f;
                Vector2 rayDelta=(Vector2)candidate.transform.position+Vector2.up*.45f-rayOrigin;
                var obstruction=Physics2D.Raycast(rayOrigin,rayDelta.normalized,Mathf.Max(0,rayDelta.magnitude-.5f),config.groundMask);
                if(obstruction)continue;
                best=candidate;near=delta.magnitude;
            }
            if(!best){VanguardSession.Notify("Face a clear gold anchor and hold E");return false;}
            Enter(ActionState.Grapple);anchor=best;VanguardAudio.Play("Dash",.35f);return true;
        }
        public bool TrySlam()
        {
            if(IsGrounded||!Available)return false;
            anchor=null;Enter(ActionState.SlamWindup);return true;
        }
        void SlamImpact()
        {
            float radius=IsPowered?config.poweredSlamRadius:config.slamRadius;
            var damaged=new HashSet<IVanguardDamageable>();
            foreach(var col in Physics2D.OverlapCircleAll(Body.position,radius,config.enemyMask))
            {
                var target=col.GetComponentInParent<IVanguardDamageable>();if(target==null||!damaged.Add(target))continue;
                if(target.ReceiveHit(new VanguardHit(IsPowered?config.poweredSlamDamage:config.slamDamage,(Vector2)col.bounds.center-Body.position,IsPowered?10:6,gameObject,true)))AddEnergy(config.energyPerHit);
            }
            VanguardEffect.Burst(Body.position,new Color(.3f,1,.8f,.9f),radius);VanguardAudio.Play("Slam",IsPowered?1:.65f);
            EmeraldCamera.Shake(IsPowered?.22f:.12f);VanguardSession.HitStop(.045f);EndAction();landing=.24f;
        }
        public bool TryTransform()
        {
            if(!EnergyReady||!Available)return false;
            if(!ClearAt(Body.position,true)){VanguardSession.Notify("More headroom is needed to transform");return false;}
            IsPowered=true;PowerRemaining=VanguardConfig.PowerDuration;ResetShape();Enter(ActionState.Transform);
            VanguardAudio.Play("Transform");VanguardEffect.Burst(Body.position+Vector2.up,new Color(.4f,1,.5f,.9f),2);return true;
        }
        void RevertPower()
        {
            IsPowered=false;PowerRemaining=0;Energy=0;reversion=.35f;ResetShape();EndAction();
            VanguardEffect.Burst(Body.position+Vector2.up,new Color(.4f,1,1,.65f),1.4f);VanguardAudio.Play("Transform",.4f);
        }
        void ResetShape()
        {
            capsule.size=IsPowered?new Vector2(1.05f,2.08f):new Vector2(.7f,1.28f);
            capsule.offset=new Vector2(0,IsPowered?1.1f:.7f);
            if(visual)visual.transform.localScale=baseVisualScale*(IsPowered?1.42f:1);
        }
        public void AddEnergy(float amount){if(!IsPowered)Energy=Mathf.Clamp(Energy+amount,0,100);}
        public bool TryGrab(EmeraldEnemy enemy,float seconds)
        {
            if(IsPowered||Finished||State==ActionState.Grabbed||Time.time<grabImmunity||State==ActionState.Dash)return false;
            Enter(ActionState.Grabbed);holder=enemy;GrabRemaining=Mathf.Clamp(seconds,.1f,1.6f);escapePresses=0;
            VanguardSession.Notify("Trapped! Tap Space or J twice to escape");return true;
        }
        public void ReleaseGrab()
        {
            if(State!=ActionState.Grabbed)return;
            GrabRemaining=0;holder=null;grabImmunity=Time.time+4;EndAction();jumps=1;Body.linearVelocity=new Vector2(-facing*3,6);invulnerableUntil=Time.time+1;
        }
        public bool ReceiveHit(VanguardHit hit)
        {
            if(Finished||Time.time<invulnerableUntil||State==ActionState.Dash)return false;
            Health-=Mathf.Max(0,hit.amount);PoisonRemaining=Mathf.Max(PoisonRemaining,Mathf.Min(3,hit.poison));poisonTick=1;
            if(State==ActionState.Grabbed)ReleaseGrab();
            invulnerableUntil=Time.time+1.05f;knockbackUntil=Time.time+.20f;
            Enter(ActionState.Hurt);Body.linearVelocity=new Vector2(hit.direction.x*hit.knockback,hit.knockback>0?5:Body.linearVelocity.y);
            VanguardAudio.Play("Hit");EmeraldCamera.Shake(.09f);
            if(Health<=0)Defeat();return true;
        }
        public void TakeDamage(Vector2 source){ReceiveHit(new VanguardHit(1,Body.position-source,7,null));}
        void Defeat()
        {
            ReleaseGrab();if(IsPowered)RevertPower();Finished=true;PoisonRemaining=0;Energy=0;PowerRemaining=0;
            GrabRemaining=0;EndAction();Body.linearVelocity=Vector2.zero;Body.gravityScale=0;
            if(tongue)tongue.enabled=false;VanguardSession.Instance?.ShowDefeat();
        }
        public bool Collect(EmeraldPickup.Kind kind)
        {
            if(Finished)return false;
            if(kind==EmeraldPickup.Kind.Health){if(Health>=3)return false;Health++;}
            else if(kind==EmeraldPickup.Kind.Crystal){Crystals++;AddEnergy(10);}
            else if(kind==EmeraldPickup.Kind.Energy){if(IsPowered||EnergyReady)return false;AddEnergy(config.energyPerPickup);}
            else Coins+=kind==EmeraldPickup.Kind.Treasure?10:kind==EmeraldPickup.Kind.Amber?3:1;
            VanguardAudio.Play("Pickup",.5f);return true;
        }
        public void Bounce(){Body.linearVelocity=new Vector2(Body.linearVelocity.x,8);jumps=1;if(IsSmashing)EndAction();}
        public void SetCheckpoint(Vector3 point)
        {checkpoint=point;if(IsPowered)RevertPower();ReleaseGrab();VanguardSession.Notify("Checkpoint secured");}
        public void Respawn()
        {
            Finished=false;IsPowered=false;PowerRemaining=0;Energy=0;Health=3;PoisonRemaining=0;GrabRemaining=0;
            DashRemaining=0;TeleportRemaining=0;EndAction();ResetShape();Body.position=checkpoint;Body.linearVelocity=Vector2.zero;
            jumps=0;axis=0;queuedAttack=false;combo=0;jumpBuffered=-10;reversion=0;landing=0;
            invulnerableUntil=Time.time+1.5f;knockbackUntil=0;grabImmunity=Time.time+4;
            foreach(var projectile in FindObjectsByType<VanguardProjectile>(FindObjectsSortMode.None))Destroy(projectile.gameObject);
            foreach(var enemy in FindObjectsByType<EmeraldEnemy>(FindObjectsSortMode.None))enemy.ResetThreat();
            foreach(var moving in FindObjectsByType<VanguardPlatform>(FindObjectsSortMode.None))moving.ResetThreat();
            foreach(var trap in FindObjectsByType<VanguardTrap>(FindObjectsSortMode.None))trap.ResetThreat();
            if(tongue)tongue.enabled=false;
        }
        public void Complete(){Finished=true;ReleaseGrab();if(IsPowered)RevertPower();Body.linearVelocity=Vector2.zero;if(tongue)tongue.enabled=false;VanguardSession.Instance?.ShowCompletion();}
        void UpdateTongue()
        {
            if(!tongue)return;tongue.enabled=Grappling&&anchor;
            if(!tongue.enabled)return;
            tongue.SetPosition(0,transform.position+new Vector3(facing*.4f,IsPowered?1.45f:1.05f,-.1f));
            tongue.SetPosition(1,anchor.transform.position+Vector3.up*.45f);
        }
        void AfterImage()
        {
            if(!visual)return;var go=new GameObject("Frog afterimage");go.transform.position=visual.transform.position;go.transform.localScale=visual.transform.lossyScale;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=visual.sprite;sr.flipX=visual.flipX;sr.sharedMaterial=visual.sharedMaterial;sr.sortingOrder=19;sr.color=new Color(.25f,1,1,.45f);
            go.AddComponent<VanguardEffect>().duration=.25f;
        }
        void Animate(float dt)
        {
            if(!visual)return;animTime+=dt;visual.flipX=facing<0;
            var art=IsPowered?config.powered:config.normal;Sprite[] frames=art.idle;int frame=(int)(animTime*(IsPowered?5:12f/2.2f));
            if(reversion>0){frames=config.powered.revert;frame=Mathf.Clamp((int)((.35f-reversion)/.35f*4),0,3);}
            else if(State==ActionState.Transform){frames=config.powered.transform;frame=Mathf.Clamp((int)(stateTime/.4f*4),0,3);}
            else if(State==ActionState.Hurt||State==ActionState.Grabbed){frames=art.hurt;frame=Mathf.Clamp((int)(stateTime*12),0,3);}
            else if(State==ActionState.Attack)
            {frames=airAttack&&art.airAttack.Length>0?art.airAttack:combo%2==1&&art.attackB.Length>0?art.attackB:art.attackA;frame=stateTime<.10f?0:stateTime<.17f?1:stateTime<.24f?2:3;}
            else if(IsSmashing){frames=art.slam;frame=State==ActionState.SlamWindup?0:IsPowered?0:2;}
            else if(landing>0){frames=IsPowered?art.slam:art.jump;frame=IsPowered?2:5;}
            else if(!IsGrounded)
            {frames=jumps>1&&art.doubleJump.Length>0?art.doubleJump:art.jump;float age=Time.time-jumpStart;frame=jumps>1&&art.doubleJump.Length>0?Mathf.Clamp((int)(age*14),0,5):age<.09f?0:age<.15f?1:Body.linearVelocity.y>2?2:Body.linearVelocity.y<-2?(IsPowered?3:4):3;}
            else if(Mathf.Abs(axis)>.1f||State==ActionState.Dash){frames=art.run;frame=(int)(animTime*12);}
            if(frames!=null&&frames.Length>0)visual.sprite=frames[Mathf.Abs(frame)%frames.Length];
            visual.color=Time.time<invulnerableUntil&&Mathf.FloorToInt(Time.time*14)%2==0?new Color(1,1,1,.35f):Color.white;
            if(swordVisual)
            {
                swordVisual.enabled=!IsPowered&&State!=ActionState.Attack&&State!=ActionState.Hurt&&reversion<=0;
                swordVisual.transform.localPosition=new Vector3(facing*.5f,.65f,-.02f);
                swordVisual.flipX=facing<0;swordVisual.transform.localRotation=Quaternion.Euler(0,0,facing<0?25:-25);
            }
        }
    }
}

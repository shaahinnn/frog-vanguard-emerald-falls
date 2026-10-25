using UnityEngine;

namespace EmeraldFalls
{
    /// <summary>Shared damage reception with deliberately different, readable attack patterns.</summary>
    [DisallowMultipleComponent]
    public sealed class EmeraldEnemy : MonoBehaviour, IVanguardDamageable
    {
        public enum Species { Spiker, Snake, Plant, Eagle, Beetle, Insect }
        public enum Behaviour { Patrol, Telegraph, Attack, Carry, Recovery, Hurt, Dead }
        // Keep the original serialized scene and prefab fields.
        public float left, right, speed = 1.2f;
        [Tooltip("Patrol offsets travel with this enemy when its root is duplicated or moved.")]
        public bool patrolRelativeToSpawn;
        public Vector2 patrolOffsets = new Vector2(-2, 2);
        public SpriteRenderer visual;
        public VanguardConfig config;
        public Species species;
        [Min(0)] public int maxHealth;
        public float detectionRange = 7f, attackRange = 1.5f;
        public Behaviour State { get; private set; }
        public int Health { get; private set; }
        public bool IsDead => State == Behaviour.Dead;
        public bool IsGrabbing => State == Behaviour.Carry && captive && captive.HeldBy(this);
        public Vector2 GrabPoint => (Vector2)transform.position + (species == Species.Eagle
            ? new Vector2(0, -.75f) : new Vector2(facing * .72f, .1f));
        Rigidbody2D body;
        Collider2D hitbox;
        EmeraldPlayer player, captive;
        Sprite[] frames;
        Sprite originalSprite;
        Vector2 home, desired, strikeOrigin, strikeTarget, knockVelocity;
        Vector3 baseScale;
        Color baseColor;
        float facing = -1, phase, attackCooldown, nextGrab, nextContact, hitFlash, invulnerableUntil;
        int attackNumber;
        bool hitThisAttack, grabAttempt;
        int initialHealth;
        bool Flying => species == Species.Eagle || species == Species.Insect;

        void Awake()
        {
            if (!config) config = Resources.Load<VanguardConfig>("VanguardConfig");
            if (!visual) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual) { originalSprite = visual.sprite; baseScale = visual.transform.localScale; baseColor = visual.color; }
            var art = config ? config.EnemyArt(species) : null;
            frames = art != null ? art.frames : null;
            Health = maxHealth > 0 ? maxHealth : art != null ? Mathf.Max(1, art.health) : species == Species.Spiker ? 2 : 3;
            initialHealth = Health;
            home = desired = transform.position;
            if (patrolRelativeToSpawn) { left = home.x + patrolOffsets.x; right = home.x + patrolOffsets.y; }
            else if (right > left && (home.x < left || home.x > right))
            {
                float halfWidth = (right - left) * .5f;
                left = home.x - halfWidth; right = home.x + halfWidth;
            }
            if (right <= left) { left = home.x - 2; right = home.x + 2; }
            hitbox = GetComponent<Collider2D>();
            body = GetComponent<Rigidbody2D>();
            if (!body) body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player = FindFirstObjectByType<EmeraldPlayer>();
            attackCooldown = .75f + Mathf.Repeat(home.x * .13f, .7f);
            SetFrame(0);
        }
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            phase += dt; attackCooldown -= dt; hitFlash = Mathf.Max(0, hitFlash - dt);
            if (State == Behaviour.Dead) { AnimateDeath(); return; }
            if (!player) player = FindFirstObjectByType<EmeraldPlayer>();
            if (player && player.Finished) { ReleaseCaptive(); State = Behaviour.Patrol; Animate(); return; }
            switch (State)
            {
                case Behaviour.Patrol: Patrol(dt); break;
                case Behaviour.Telegraph: if (phase >= Windup) StartAttack(); break;
                case Behaviour.Attack: Attack(dt); break;
                case Behaviour.Carry: Carry(dt); break;
                case Behaviour.Recovery: ReturnToAltitude(dt); if (phase >= Recovery) Enter(Behaviour.Patrol); break;
                case Behaviour.Hurt:
                    MoveSafely(knockVelocity * dt);
                    knockVelocity = Vector2.MoveTowards(knockVelocity, Vector2.zero, dt * 24);
                    if (phase >= .22f) Enter(Behaviour.Recovery);
                    break;
            }
            Animate();
        }
        void FixedUpdate()
        {
            if (Time.timeScale <= 0 || !body) return;
            body.MovePosition(desired);
        }
        float Windup => species == Species.Plant ? .65f : species == Species.Insect ? .48f : species == Species.Eagle ? .8f : .6f;
        float Recovery => species == Species.Beetle ? 1.15f : species == Species.Insect ? .95f : species == Species.Eagle ? 1.3f : .8f;
        Vector2 PlayerCenter => player ? (Vector2)player.transform.position + Vector2.up * .7f : desired;
        void Enter(Behaviour next) { State = next; phase = 0; }
        void Patrol(float dt)
        {
            if (species != Species.Plant)
            {
                if (desired.x <= left + .03f) facing = 1;
                if (desired.x >= right - .03f) facing = -1;
                Vector2 step = new Vector2(facing * speed * (Flying ? 1.15f : 1) * dt, 0);
                if (Flying) step.y = (home.y + Mathf.Sin(Time.time * (species == Species.Eagle ? 2 : 4) + home.x) * .22f - desired.y) * dt * 3;
                if (!MoveSafely(step)) facing = -facing;
            }
            if (!player || attackCooldown > 0 || player.Finished) return;
            Vector2 delta = PlayerCenter - (desired + Vector2.up * .5f);
            float range = species == Species.Plant ? attackRange + .6f : species == Species.Beetle ? 4.5f : detectionRange;
            if (species == Species.Spiker || delta.magnitude > range || (!Flying && Mathf.Abs(delta.y) > 2.5f)) return;
            if (config && Physics2D.Linecast(desired + Vector2.up * .65f, PlayerCenter, config.groundMask)) return;
            if (Mathf.Abs(delta.x) > .05f) facing = Mathf.Sign(delta.x);
            strikeOrigin = desired; strikeTarget = PlayerCenter - Vector2.up * (Flying ? 0 : .5f);
            attackNumber++; grabAttempt = species == Species.Plant || species == Species.Eagle && attackNumber % 3 == 0 && Time.time >= nextGrab;
            hitThisAttack = false; Enter(Behaviour.Telegraph);
            VanguardAudio.Play("EnemyCue", .28f);
            VanguardEffect.Burst(desired + Vector2.up * (Flying ? .5f : 1.2f), grabAttempt ? new Color(1, .35f, .35f, .8f) : new Color(1, .8f, .15f, .65f), .42f, true, Windup);
        }
        void StartAttack()
        {
            Enter(Behaviour.Attack);
            if (species == Species.Snake)
            {
                Vector2 mouth = desired + new Vector2(facing * .65f, .75f);
                VanguardProjectile.Launch(mouth, (strikeTarget + Vector2.up * .65f - mouth).normalized * 6.2f, gameObject, config);
            }
        }
        void Attack(float dt)
        {
            switch (species)
            {
                case Species.Snake: if (phase > .23f) Recover(); break;
                case Species.Plant:
                    if (phase > .09f && phase < .34f && player && Vector2.Distance(PlayerCenter, desired + Vector2.up * .65f) < attackRange + .4f) StrikePlayer();
                    if (State == Behaviour.Attack && phase > .45f) Recover();
                    break;
                case Species.Eagle:
                case Species.Insect:
                    float duration = species == Species.Eagle ? .8f : .42f;
                    MoveSafely((strikeTarget - strikeOrigin).normalized * (species == Species.Eagle ? 8 : 10) * dt);
                    if (player && Vector2.Distance(PlayerCenter, desired + Vector2.up * .3f) < attackRange * .73f) StrikePlayer();
                    if (State == Behaviour.Attack && (phase > duration || Vector2.Distance(desired, strikeTarget) < .3f)) Recover();
                    break;
                case Species.Beetle:
                    bool clear = MoveSafely(new Vector2(facing * 6.4f * dt, 0));
                    if (!clear || phase > .6f || desired.x <= left || desired.x >= right) Recover();
                    break;
            }
        }
        void Recover() { ReleaseCaptive(); attackCooldown = species == Species.Insect ? .65f : species == Species.Eagle ? 1.2f : .95f; Enter(Behaviour.Recovery); }
        void ReturnToAltitude(float dt) { if (Flying) MoveSafely(Vector2.ClampMagnitude(home - desired, 3f * dt)); }
        bool MoveSafely(Vector2 delta)
        {
            if (delta.sqrMagnitude < .000001f) return true;
            if (config && config.groundMask.value != 0)
            {
                var wall = Physics2D.CircleCast(desired + Vector2.up * .5f, Flying ? .3f : .25f, delta.normalized, delta.magnitude + .08f, config.groundMask);
                if (wall) return false;
                if (!Flying && species != Species.Plant && !Physics2D.Raycast(desired + new Vector2(delta.x + Mathf.Sign(delta.x) * .3f, .25f), Vector2.down, .8f, config.groundMask)) return false;
            }
            desired += delta;
            if (!Flying) desired.x = Mathf.Clamp(desired.x, left, right);
            return true;
        }
        void StrikePlayer()
        {
            if (hitThisAttack || !player || player.Finished) return;
            Vector2 toPlayer = PlayerCenter - (desired + Vector2.up * .65f);
            if ((species == Species.Plant || species == Species.Beetle) && toPlayer.x * facing < -.25f) return;
            if (config && Physics2D.Linecast(desired + Vector2.up * .65f, PlayerCenter, config.groundMask)) return;
            hitThisAttack = true;
            bool grabClear = !config || !Physics2D.OverlapCapsule(GrabPoint + Vector2.up * .7f,
                new Vector2(.72f, 1.3f), CapsuleDirection2D.Vertical, 0, config.groundMask);
            if (grabAttempt && grabClear && Time.time >= nextGrab && player.TryGrab(this, species == Species.Plant ? 1.05f : 1.35f))
            {
                captive = player; nextGrab = Time.time + (species == Species.Eagle ? 9 : 5);
                strikeOrigin = desired; Enter(Behaviour.Carry); return;
            }
            Vector2 away = PlayerCenter - desired;
            if (away.sqrMagnitude < .001f) away = Vector2.right * facing;
            player.ReceiveHit(new VanguardHit(1, away.normalized, species == Species.Beetle ? 7 : 5, gameObject));
        }
        void Carry(float dt)
        {
            if (!captive || !captive.HeldBy(this) || captive.IsPowered || phase >= (species == Species.Eagle ? 1.35f : 1.05f)) { Recover(); return; }
            if (species == Species.Eagle) MoveSafely(new Vector2(facing * 1.1f, phase < .65f ? 1.2f : 0) * dt);
        }
        void ReleaseCaptive() { if (captive && captive.HeldBy(this)) captive.ReleaseGrab(); captive = null; }
        void OnTriggerStay2D(Collider2D other)
        {
            if (IsDead || Time.timeScale <= 0) return;
            var target = other.GetComponentInParent<EmeraldPlayer>();
            if (!target || target.Finished) return;
            if (!player) player = target;
            if (species == Species.Spiker)
            {
                if (target.Body.linearVelocity.y < -1 && target.transform.position.y > transform.position.y + .45f)
                { if (ReceiveHit(new VanguardHit(target.IsSmashing ? 3 : 2, Vector2.down, 2, target.gameObject, true))) target.Bounce(); }
                else if (Time.time >= nextContact) { nextContact = Time.time + 1.25f; target.ReceiveHit(new VanguardHit(1, (PlayerCenter - desired).normalized, 6, gameObject)); }
            }
            else if (State == Behaviour.Attack && species != Species.Snake && phase >= (species == Species.Plant ? .09f : 0)) StrikePlayer();
        }
        public bool ReceiveHit(VanguardHit hit)
        {
            if (IsDead || hit.amount <= 0 || Time.time < invulnerableUntil) return false;
            bool front = hit.source ? (hit.source.transform.position.x - desired.x) * facing > .05f : hit.direction.x * facing < 0;
            if (species == Species.Beetle && front && !hit.heavy && State != Behaviour.Recovery && State != Behaviour.Hurt)
            {
                VanguardEffect.Burst(desired + new Vector2(facing * .5f, .7f), new Color(1, .8f, .3f), .65f, true, .17f);
                VanguardAudio.Play("EnemyCue", .22f); return false;
            }
            Health -= hit.amount; invulnerableUntil = Time.time + .10f; hitFlash = .16f; ReleaseCaptive();
            if (Health <= 0)
            {
                Enter(Behaviour.Dead);
                if (hitbox) hitbox.enabled = false;
                if (body) body.linearVelocity = Vector2.zero;
                SetFrame(3);
                var attacker = hit.source ? hit.source.GetComponentInParent<EmeraldPlayer>() : null;
                if (attacker) attacker.AddEnergy(config ? config.energyPerKill : 18);
                VanguardAudio.Play("Hit", .35f);
                VanguardEffect.Burst(desired + Vector2.up * .55f, new Color(.5f, 1, .7f, .7f), 1, false, .45f);
            }
            else
            {
                knockVelocity = Vector2.ClampMagnitude(hit.direction, 1) * Mathf.Min(hit.knockback, Flying ? 5 : 3);
                if (!Flying) knockVelocity.y = 0;
                Enter(Behaviour.Hurt); attackCooldown = .8f;
            }
            return true;
        }
        void SetFrame(int index)
        {
            if (!visual) return;
            if (frames != null && index < frames.Length && frames[index]) visual.sprite = frames[index];
            else if (originalSprite) visual.sprite = originalSprite;
        }
        void Animate()
        {
            if (!visual) return;
            SetFrame(State == Behaviour.Telegraph ? 1 : State == Behaviour.Attack || State == Behaviour.Carry ? 2 : Flying && Mathf.Sin(Time.time * 13) < 0 ? 1 : 0);
            visual.flipX = facing > 0; visual.color = hitFlash > 0 ? new Color(1, .6f, .5f, baseColor.a) : baseColor;
            if (visual.transform != transform)
                visual.transform.localScale = new Vector3(baseScale.x, baseScale.y * (1 + Mathf.Sin(Time.time * (Flying ? 11 : 3) + home.x) * .018f), baseScale.z);
        }
        void AnimateDeath()
        {
            SetFrame(3);
            if (visual) visual.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1 - Mathf.Clamp01((phase - .28f) / .65f));
            if (phase >= .95f) Destroy(gameObject);
        }
        public void ResetThreat()
        {
            ReleaseCaptive();
            // A checkpoint must not resurrect already defeated enemies or award their energy twice.
            if (IsDead) return;
            desired = home;
            if (body) { body.position = home; body.linearVelocity = Vector2.zero; }
            else transform.position = home;
            Health = initialHealth; knockVelocity = Vector2.zero;
            hitFlash = 0; invulnerableUntil = Time.time + .3f;
            nextGrab = Time.time + 4; nextContact = Time.time + 1.5f;
            attackCooldown = 1.5f; hitThisAttack = false; grabAttempt = false; attackNumber = 0;
            facing = -1; Enter(Behaviour.Patrol);
            if (hitbox) hitbox.enabled = true;
            if (visual) { visual.color = baseColor; visual.transform.localScale = baseScale; }
            SetFrame(0);
        }
        void OnDisable() { ReleaseCaptive(); }
        void OnDestroy() { ReleaseCaptive(); }
    }
}

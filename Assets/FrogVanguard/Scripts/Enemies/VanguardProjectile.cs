using UnityEngine;
namespace EmeraldFalls
{
    /// <summary>One poison glob, one hit, bounded lifetime; all clocks follow gameplay time.</summary>
    public sealed class VanguardProjectile : MonoBehaviour
    {
        public VanguardConfig config;
        public GameObject owner;
        public Vector2 velocity;
        public float lifetime = 3f, poisonDuration = 2.6f;
        float age;
        bool spent;
        Rigidbody2D body;
        static Sprite glob;
        void Awake()
        {
            body = GetComponent<Rigidbody2D>(); if (!body) body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        public static VanguardProjectile Launch(Vector2 position, Vector2 velocity, GameObject source, VanguardConfig config)
        {
            var go = new GameObject("Snake venom glob"); go.transform.position = position;
            var render = go.AddComponent<SpriteRenderer>();
            if (!glob)
            {
                var tex = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var colors = new Color[48 * 48];
                for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f)) / 23.5f;
                    float shine = Mathf.Exp(-((x - 17) * (x - 17) + (y - 31) * (y - 31)) / 20f);
                    colors[y * 48 + x] = new Color(.25f + shine * .7f, .6f + shine * .4f, .08f + shine * .5f, Mathf.Clamp01((1 - r) * 7));
                }
                tex.SetPixels(colors); tex.Apply(); glob = Sprite.Create(tex, new Rect(0, 0, 48, 48), Vector2.one * .5f, 110);
            }
            render.sprite = glob; render.sortingOrder = 22;
            if (config && config.worldMaterial) render.sharedMaterial = config.worldMaterial;
            var collider = go.AddComponent<CircleCollider2D>(); collider.radius = .16f; collider.isTrigger = true;
            var projectile = go.AddComponent<VanguardProjectile>(); projectile.config = config; projectile.owner = source; projectile.velocity = velocity;
            if (source) foreach (var sourceCollider in source.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(collider, sourceCollider);
            return projectile;
        }
        void Update()
        {
            age += Time.deltaTime; if (age >= lifetime) Spend();
            if (Time.deltaTime > 0) transform.localScale = Vector3.one * (1 + Mathf.Sin(age * 16) * .07f);
        }
        void FixedUpdate()
        {
            if (spent || Time.timeScale <= 0) return;
            Vector2 step = velocity * Time.fixedDeltaTime;
            if (config && config.groundMask.value != 0 && Physics2D.CircleCast(body.position, .13f, step.normalized, step.magnitude, config.groundMask)) { Spend(); return; }
            body.MovePosition(body.position + step);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent || Time.timeScale <= 0 || owner && (other.gameObject == owner || other.transform.IsChildOf(owner.transform))) return;
            var player = other.GetComponentInParent<EmeraldPlayer>();
            if (player) { player.ReceiveHit(new VanguardHit(1, velocity.normalized, 3, owner, false, Mathf.Clamp(poisonDuration, 0, 3))); Spend(); return; }
            if (config && (config.groundMask.value & (1 << other.gameObject.layer)) != 0) Spend();
        }
        void Spend()
        {
            if (spent) return; spent = true;
            VanguardEffect.Burst(transform.position, new Color(.5f, .9f, .2f, .6f), .5f, false, .22f); Destroy(gameObject);
        }
    }
}

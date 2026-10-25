using UnityEngine;

namespace EmeraldFalls
{
    /// <summary>Deterministic kinematic platforms; the player consumes one delta per physics step.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class VanguardPlatform : MonoBehaviour
    {
        public enum Motion { Horizontal, Vertical, Falling }
        public enum FallingStage { Waiting, Warning, Falling, Resetting }
        public Motion motion;
        public Vector2 travel = new Vector2(3, 0);
        [Min(1)] public float period = 4;
        [Min(.2f)] public float fallDelay = .7f;
        [Min(.5f)] public float resetDelay = 3;
        public SpriteRenderer visual;
        public Vector2 FrameDelta { get; private set; }
        public FallingStage Stage { get; private set; }
        public Vector2 Origin => origin;
        Rigidbody2D body;
        BoxCollider2D surface;
        Vector2 origin;
        Vector3 visualOrigin;
        Color baseColor;
        float elapsed, fallVelocity;
        bool resetPending;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>(); surface = GetComponent<BoxCollider2D>();
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            surface.isTrigger = false; origin = body.position;
            if (!visual) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual) { visualOrigin = visual.transform.localPosition; baseColor = visual.color; }
        }
        void FixedUpdate()
        {
            FrameDelta = Vector2.zero;
            if (Time.timeScale <= 0) return;
            if (resetPending)
            {
                if (!ClearAtOrigin()) { body.linearVelocity = Vector2.zero; body.MovePosition(body.position); return; }
                ApplyReset(); return;
            }
            float dt = Time.fixedDeltaTime; elapsed += dt;
            Vector2 target = body.position;
            if (motion != Motion.Falling)
            {
                Vector2 offset = motion == Motion.Horizontal ? new Vector2(travel.x, 0) : new Vector2(0, travel.y);
                target = origin + offset * (.5f - .5f * Mathf.Cos(elapsed * Mathf.PI * 2 / Mathf.Max(1, period)));
            }
            else
            {
                switch (Stage)
                {
                    case FallingStage.Warning:
                        if (elapsed >= fallDelay) { Stage = FallingStage.Falling; elapsed = 0; fallVelocity = 0; }
                        break;
                    case FallingStage.Falling:
                        fallVelocity = Mathf.Min(14, fallVelocity + dt * 14);
                        target += Vector2.down * fallVelocity * dt;
                        if (target.y < origin.y - 6)
                        {
                            surface.enabled = false; Stage = FallingStage.Resetting; elapsed = 0;
                            if (visual) visual.enabled = false;
                        }
                        break;
                    case FallingStage.Resetting:
                        if (elapsed >= resetDelay && ClearAtOrigin())
                        {
                            body.position = origin; target = origin; surface.enabled = true;
                            if (visual) { visual.enabled = true; visual.color = baseColor; }
                            Stage = FallingStage.Waiting; elapsed = 0;
                        }
                        break;
                }
            }
            FrameDelta = target - body.position;
            body.MovePosition(target);
        }
        bool ClearAtOrigin()
        {
            Vector2 scale = new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
            Vector2 size = Vector2.Scale(surface.size, scale);
            Vector2 offset = Vector2.Scale(surface.offset, new Vector2(transform.lossyScale.x, transform.lossyScale.y));
            foreach (var col in Physics2D.OverlapBoxAll(origin + offset, size + Vector2.one * .08f, transform.eulerAngles.z))
                if (col.GetComponentInParent<EmeraldPlayer>()) return false;
            return true;
        }
        void Update()
        {
            if (!visual || motion != Motion.Falling || Time.deltaTime <= 0) return;
            if (Stage == FallingStage.Warning)
            {
                visual.color = Color.Lerp(baseColor, new Color(1, .55f, .18f), .5f + Mathf.Sin(elapsed * 35) * .2f);
                if (visual.transform != transform) visual.transform.localPosition = visualOrigin + Vector3.right * Mathf.Sin(elapsed * 48) * .035f;
            }
            else
            {
                visual.color = baseColor;
                if (visual.transform != transform) visual.transform.localPosition = visualOrigin;
            }
        }
        void OnCollisionEnter2D(Collision2D collision) { CheckRider(collision); }
        void OnCollisionStay2D(Collision2D collision) { CheckRider(collision); }
        void CheckRider(Collision2D collision)
        {
            if (motion != Motion.Falling || Stage != FallingStage.Waiting) return;
            var rider = collision.gameObject.GetComponentInParent<EmeraldPlayer>();
            if (!rider || rider.transform.position.y < surface.bounds.max.y - .18f) return;
            Stage = FallingStage.Warning; elapsed = 0;
            VanguardAudio.Play("EnemyCue", .18f);
        }
        public void ResetThreat()
        {
            FrameDelta = Vector2.zero;
            if (!body) return;
            if (!ClearAtOrigin()) { resetPending = true; body.linearVelocity = Vector2.zero; return; }
            ApplyReset();
        }
        void ApplyReset()
        {
            resetPending = false; elapsed = 0; fallVelocity = 0; Stage = FallingStage.Waiting;
            FrameDelta = Vector2.zero; body.position = origin; body.linearVelocity = Vector2.zero;
            surface.enabled = true;
            if (visual)
            {
                visual.enabled = true; visual.color = baseColor;
                if (visual.transform != transform) visual.transform.localPosition = visualOrigin;
            }
        }
        void OnDisable() { FrameDelta = Vector2.zero; }
        void OnDrawGizmosSelected()
        {
            Vector3 start = Application.isPlaying ? (Vector3)origin : transform.position;
            Gizmos.color = new Color(.4f, 1, .8f, .7f);
            Vector3 delta = motion == Motion.Horizontal ? Vector3.right * travel.x : motion == Motion.Vertical ? Vector3.up * travel.y : Vector3.down * 6;
            Gizmos.DrawLine(start, start + delta); Gizmos.DrawWireCube(start + delta, new Vector3(2, .3f, 0));
        }
    }
}

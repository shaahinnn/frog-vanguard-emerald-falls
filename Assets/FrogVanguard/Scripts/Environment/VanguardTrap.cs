using System.Collections.Generic;
using UnityEngine;

namespace EmeraldFalls
{
    /// <summary>Telegraphed, cyclic hazards with guaranteed safe windows.</summary>
    public sealed class VanguardTrap : MonoBehaviour
    {
        public enum Kind { Crusher, PoisonPool }
        public Kind kind;
        public VanguardConfig config;
        public Vector2 travel = new Vector2(0, -2.5f);
        public float cycle = 4, warningDuration = .8f, activeDuration = .7f;
        public float phaseOffset;
        public SpriteRenderer visual;
        public bool IsActive { get; private set; }
        public bool IsWarning { get; private set; }
        Vector2 origin;
        Vector3 visualScale;
        Color baseColor;
        float elapsed;
        bool previousWarning;
        Rigidbody2D body;
        readonly Dictionary<int, float> hitUntil = new Dictionary<int, float>();
        void Awake()
        {
            if (!config) config = Resources.Load<VanguardConfig>("VanguardConfig");
            origin = transform.position; elapsed = phaseOffset;
            if (!visual) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual) { baseColor = visual.color; visualScale = visual.transform.localScale; }
            if (kind == Kind.Crusher)
            {
                body = GetComponent<Rigidbody2D>(); if (!body) body = gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
            var col = GetComponent<Collider2D>(); if (col) col.isTrigger = true;
        }
        void Update()
        {
            if (Time.deltaTime <= 0) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Repeat(elapsed, Mathf.Max(cycle, warningDuration + activeDuration + 1.1f));
            IsWarning = t < warningDuration;
            float activeStart = warningDuration + (kind == Kind.Crusher ? .2f : 0);
            IsActive = t >= activeStart && t < activeStart + activeDuration;
            if (IsWarning && !previousWarning) VanguardAudio.Play("EnemyCue", .18f);
            previousWarning = IsWarning;
            if (visual)
            {
                if (IsWarning) visual.color = Color.Lerp(baseColor, new Color(1, .85f, .3f, baseColor.a), .3f + Mathf.Sin(t * 21) * .18f);
                else if (kind == Kind.PoisonPool)
                    visual.color = new Color(baseColor.r, baseColor.g, baseColor.b, IsActive ? baseColor.a : baseColor.a * .28f);
                else visual.color = baseColor;
                if (kind == Kind.PoisonPool)
                    visual.transform.localScale = new Vector3(visualScale.x, visualScale.y * (1 + Mathf.Sin(elapsed * 5) * .07f), visualScale.z);
            }
        }
        void FixedUpdate()
        {
            if (!body || Time.timeScale <= 0) return;
            float t = Mathf.Repeat(elapsed, Mathf.Max(cycle, warningDuration + activeDuration + 1.1f));
            float attackStart = warningDuration;
            float displacement = t < attackStart ? 0 : t < attackStart + .2f ? Mathf.SmoothStep(0, 1, (t - attackStart) / .2f)
                : t < attackStart + .2f + activeDuration ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - attackStart - .2f - activeDuration) / .55f);
            body.MovePosition(origin + travel * displacement);
        }
        void OnTriggerStay2D(Collider2D other)
        {
            if (!IsActive || Time.timeScale <= 0) return;
            var player = other.GetComponentInParent<EmeraldPlayer>();
            if (!player || player.Finished) return;
            int id = player.GetInstanceID();
            if (hitUntil.TryGetValue(id, out float until) && Time.time < until) return;
            hitUntil[id] = Time.time + 1.1f;
            Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
            if (Mathf.Abs(direction.x) < .1f) direction = Vector2.right * player.Facing;
            player.ReceiveHit(new VanguardHit(1, direction, kind == Kind.Crusher ? 7 : 3, gameObject, false, kind == Kind.PoisonPool ? 2 : 0));
        }
        public void ResetThreat()
        {
            // Start at the quiet end of the cycle, then give a full telegraph before rearming.
            elapsed = warningDuration + activeDuration + 1;
            IsActive = false; IsWarning = false; previousWarning = false; hitUntil.Clear();
            if (body) { body.position = origin; body.linearVelocity = Vector2.zero; }
            if (visual)
            {
                visual.color = kind == Kind.PoisonPool ? new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * .28f) : baseColor;
                visual.transform.localScale = visualScale;
            }
        }
        void OnDrawGizmosSelected()
        {
            if (kind != Kind.Crusher) return;
            Vector3 start = Application.isPlaying ? (Vector3)origin : transform.position;
            Gizmos.color = new Color(1, .5f, .2f, .7f); Gizmos.DrawLine(start, start + (Vector3)travel);
        }
    }
}

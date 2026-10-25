using System.Collections.Generic;
using UnityEngine;

namespace EmeraldFalls
{
    /// <summary>Animates only painted water, with local mist and splashes at cascade bases.</summary>
    public sealed class VanguardWaterfall : MonoBehaviour
    {
        public VanguardConfig config;
        public SpriteRenderer visual;
        public Material mistMaterial;
        public bool animateWithUnscaledTime;
        public bool mist = true;
        Material flowMaterial, particleMaterial;
        Texture2D mistTexture;
        readonly List<ParticleSystem> systems = new List<ParticleSystem>();
        static readonly int FlowTime = Shader.PropertyToID("_FlowTime");
        void Start()
        {
            if (!config) config = Resources.Load<VanguardConfig>("VanguardConfig");
            if (!visual) visual = GetComponent<SpriteRenderer>();
            if (!visual) return;
            if (config && config.waterfallMaterial) flowMaterial = new Material(config.waterfallMaterial);
            else
            {
                var shader = Shader.Find("FrogVanguard/FlowingFalls");
                if (shader) flowMaterial = new Material(shader);
            }
            if (flowMaterial) { flowMaterial.name = "Waterfall gameplay clock"; visual.sharedMaterial = flowMaterial; }
            if (mist && visual.sprite) CreateMist();
        }
        void Update()
        {
            if (flowMaterial) flowMaterial.SetFloat(FlowTime, animateWithUnscaledTime ? Time.unscaledTime : Time.time);
            foreach (var system in systems)
                if (system) { var main = system.main; main.useUnscaledTime = animateWithUnscaledTime; }
        }
        Vector3 LocalPoint(Vector2 uv)
        {
            Bounds b = visual.sprite.bounds;
            return new Vector3(Mathf.Lerp(b.min.x, b.max.x, uv.x), Mathf.Lerp(b.min.y, b.max.y, uv.y), -.02f);
        }
        void CreateMist()
        {
            var shader = mistMaterial ? mistMaterial.shader : Shader.Find("FrogVanguard/MistParticles");
            if (!shader) return;
            particleMaterial = mistMaterial ? new Material(mistMaterial) : new Material(shader);
            particleMaterial.name = "Soft illustrated spray";
            mistTexture = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[48 * 48];
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f)) / 23.5f;
                pixels[y * 48 + x] = new Color(.87f, .97f, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 2));
            }
            mistTexture.SetPixels(pixels); mistTexture.Apply(); particleMaterial.mainTexture = mistTexture;
            MakeEmitter(new Vector2(.68f,.285f), .06f, false);
            MakeEmitter(new Vector2(.584f,.23f), .038f, false);
            MakeEmitter(new Vector2(.252f,.43f), .035f, false);
            MakeEmitter(new Vector2(.434f,.44f), .042f, false);
            MakeEmitter(new Vector2(.69f,.28f), .038f, true);
        }
        void MakeEmitter(Vector2 uv, float widthFraction, bool splash)
        {
            float height = visual.sprite.bounds.size.y;
            var go = new GameObject(splash ? "Cascade splash" : "Drifting cascade mist");
            go.transform.SetParent(visual.transform, false); go.transform.localPosition = LocalPoint(uv);
            var system = go.AddComponent<ParticleSystem>(); system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.useUnscaledTime = animateWithUnscaledTime; main.maxParticles = splash ? 35 : 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(splash ? .35f : 2.2f, splash ? .7f : 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(height * (splash ? .007f : .001f), height * (splash ? .018f : .003f));
            main.startSize = new ParticleSystem.MinMaxCurve(height * (splash ? .0009f : .023f), height * (splash ? .0025f : .055f));
            main.startColor = new Color(.8f, .95f, 1, splash ? .52f : .20f);
            main.gravityModifier = splash ? .05f : 0;
            var emission = system.emission; emission.rateOverTime = splash ? 14 : 4;
            var shape = system.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(visual.sprite.bounds.size.x * widthFraction, height * .008f, 0);
            shape.rotation = new Vector3(-90, 0, 0);
            var velocity = system.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-height * .002f, height * .002f);
            velocity.y = new ParticleSystem.MinMaxCurve(height * .001f, height * .004f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var color = system.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .22f), new GradientAlphaKey(.7f, .65f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = particleMaterial;
            renderer.sortingLayerID = visual.sortingLayerID; renderer.sortingOrder = visual.sortingOrder + 1;
            systems.Add(system); system.Play();
        }
        void OnDestroy()
        {
            if (flowMaterial) Destroy(flowMaterial);
            if (particleMaterial) Destroy(particleMaterial);
            if (mistTexture) Destroy(mistTexture);
        }
    }
}

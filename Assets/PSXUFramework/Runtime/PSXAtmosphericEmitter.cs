using UnityEngine.Scripting.APIUpdating;
using System.Collections.Generic;
using UnityEngine;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXAtmosphericPreset
    {
        Rain, Snow, Ash, Dust, Leaves
    }
    [MovedFrom("PSXFramework")]
    public enum PSXParticleShape
    {
        Square, Flake, Soft, Leaf, TextureOnly
    }
    [DisallowMultipleComponent, RequireComponent(typeof(ParticleSystem)), AddComponentMenu("PSX Ultimate Framework/Atmospheric Emitter")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXAtmosphericEmitter : MonoBehaviour
    {
        [Header("Preset (apply explicitly)")]
        [Tooltip("Choose a starting configuration; use Apply preset to restore the preset values where available.")]
        public PSXAtmosphericPreset preset = PSXAtmosphericPreset.Snow;
        [Header("Coverage")]
        [Tooltip("Optional follow target. If empty, Follow Main Camera uses the tagged camera.")] public Transform followTarget;
        [Tooltip("Follow the camera tagged MainCamera if no explicit follow target is assigned.")]
        public bool followMainCamera = true;
        [Tooltip("Horizontal width of the particle spawn area in world units.")]
        [Min(.1f)] public float areaWidth = 18f;
        [Tooltip("Horizontal depth of the particle spawn area in world units.")]
        [Min(.1f)] public float areaDepth = 18f;
        [Tooltip("Height relative to emitter origin.")] public float spawnHeight = 6f;
        [Tooltip("Vertical thickness of the particle spawn volume.")]
        [Min(.01f)] public float spawnThickness = 2f;
        [Min(0), Tooltip("Clear existing particles when the follow target teleports farther than this distance. Zero disables.")] public float teleportClearDistance = 25f;
        [Header("Emission and motion")]
        [Tooltip("Overall intensity of this effect; zero disables its contribution.")]
        [Range(0, 1)] public float intensity = 1f;
        [Tooltip("Emission rate at full intensity.")]
        [Min(0)] public float particlesPerSecond = 150f;
        [Tooltip("Hard cap on simultaneous particles.")]
        [Range(1, 20000)] public int maxParticles = 2000;
        [Tooltip("Particle lifetime in seconds.")]
        [Min(.05f)] public float lifetime = 8f;
        [Tooltip("Positive falls downward, negative rises.")] public float fallSpeed = 1.3f;
        [Tooltip("Multiplier for the global wind contribution. Lower values keep precipitation more evenly distributed across the camera view.")]
        [Min(0)] public float windInfluence = .35f;
        [Tooltip("Automatically widens and shifts the spawn volume upwind so wind does not leave one side of the camera without particles.")]
        public bool windCoverageCompensation = true;
        [Tooltip("Additional horizontal particle motion in world units per second.")]
        public Vector2 localDrift = Vector2.zero;
        [Tooltip("Amount of irregular particle motion.")]
        [Range(0, 1)] public float turbulence = .2f;
        [Tooltip("Rain preset only: drive rain ripples and vegetation wetness globally.")] public bool affectGlobalRain = true;
        [Header("Appearance")]
        [Tooltip("Optional material using the atmospheric particle shader.")]
        public Material particleMaterial;
        [Tooltip("Procedural particle silhouette.")]
        public PSXParticleShape shape = PSXParticleShape.Flake;
        [Tooltip("Color multiplier for particles or material appearance.")]
        public Color tint = new Color(.94f, .96f, 1f, .85f);
        [Tooltip("Particle width in world units.")]
        [Min(.001f)] public float width = .055f;
        [Tooltip("Particle height in world units.")]
        [Min(.001f)] public float height = .055f;
        [Tooltip("Random variation in particle size.")]
        [Range(0, .95f)] public float sizeVariation = .5f;
        [Tooltip("Random rotation for flakes, ash, dust and leaves. Keep off for rain.")] public bool randomRotation = true;
        [Tooltip("Fraction of lifetime used to fade in.")]
        [Range(0, 1)] public float fadeIn = .08f;
        [Tooltip("Fraction of lifetime used to fade out.")]
        [Range(0, 1)] public float fadeOut = .2f;
        ParticleSystem ps;
        ParticleSystemRenderer psRenderer;
        Transform cachedCamera;
        MaterialPropertyBlock block;
        float nextCameraCheck;
        Vector3 lastVelocity = new Vector3(float.NaN, 0, 0);
        float lastRate = -1f;
        int settingsHash;
        Material configuredParticleMaterial;
        static readonly int ShapeId = Shader.PropertyToID("_Shape");
        static readonly List<ParticleSystemVertexStream> Streams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
        };
        void Reset()
        {
            ApplyPreset(PSXAtmosphericPreset.Snow);
        }
        void OnEnable()
        {
            ps = GetComponent<ParticleSystem>();
            psRenderer = GetComponent<ParticleSystemRenderer>();
            cachedCamera = null;
            nextCameraCheck = 0f;
            if (!Application.isPlaying) return;
            Follow(false);
            Configure(true);
            ps.Play(false);
            PSXRainState.Register(this);
        }
        void OnDisable()
        {
            PSXRainState.Remove(this);
            if (Application.isPlaying && ps != null) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void LateUpdate()
        {
            if (!Application.isPlaying || ps == null) return;
            Follow(true);
            int hash = SettingsHash();
            if (hash != settingsHash || !object.ReferenceEquals(particleMaterial, configuredParticleMaterial)) Configure(false);
            UpdateMotion();
            PSXRainState.Register(this);
        }
        void Follow(bool clearOnTeleport)
        {
            Transform target = followTarget;
            if (target == null && followMainCamera)
            {
                if (cachedCamera == null && Time.unscaledTime >= nextCameraCheck)
                {
                    var camera = Camera.main;
                    cachedCamera = camera != null ? camera.transform : null;
                    nextCameraCheck = Time.unscaledTime + 1f;
                }
                target = cachedCamera;
            }
            if (target == null) return;
            if (clearOnTeleport && teleportClearDistance > 0 && (target.position - transform.position).sqrMagnitude > teleportClearDistance * teleportClearDistance) ps.Clear(false);
            transform.position = target.position;
        }
        // Intentionally exclude frequently animated wind/intensity/velocity from structural settings.
        int SettingsHash()
        {
            unchecked
            {
                int h = 17;
                h = h*31 + areaWidth.GetHashCode();
                h = h*31 + areaDepth.GetHashCode();
                h = h*31 + spawnHeight.GetHashCode();
                h = h*31 + spawnThickness.GetHashCode();
                h = h*31 + maxParticles;
                h = h*31 + lifetime.GetHashCode();
                h = h*31 + turbulence.GetHashCode();
                h = h*31 + (int)shape;
                h = h*31 + tint.GetHashCode();
                h = h*31 + width.GetHashCode();
                h = h*31 + height.GetHashCode();
                h = h*31 + sizeVariation.GetHashCode();
                h = h*31 + randomRotation.GetHashCode();
                h = h*31 + fadeIn.GetHashCode();
                h = h*31 + fadeOut.GetHashCode();
                return h;
            }
        }
        public void Configure(bool clearExisting = false)
        {
            if (ps == null) ps = GetComponent<ParticleSystem>();
            if (psRenderer == null) psRenderer = GetComponent<ParticleSystemRenderer>();
            if (ps == null || psRenderer == null) return;
            if (clearExisting) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = Mathf.Clamp(maxParticles, 1, 20000);
            main.startLifetime = Mathf.Max(.05f, lifetime);
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startSize3D = true;
            float v = Mathf.Clamp(sizeVariation,0,.95f), w = Mathf.Max(.001f,width), h = Mathf.Max(.001f,height);
            main.startSizeX = new ParticleSystem.MinMaxCurve(w*(1-v), w*(1+v));
            main.startSizeY = new ParticleSystem.MinMaxCurve(h*(1-v), h*(1+v));
            main.startSizeZ = 1f;
            main.startRotation3D = false;
            main.startRotation = randomRotation ? new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI) : new ParticleSystem.MinMaxCurve(0f);
            main.startColor = tint;
            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverDistance = 0f;
            var spawn = ps.shape;
            spawn.enabled = true;
            spawn.shapeType = ParticleSystemShapeType.Box;
            spawn.position = new Vector3(0,spawnHeight,0);
            spawn.rotation = Vector3.zero;
            spawn.scale = new Vector3(Mathf.Max(.1f,areaWidth),Mathf.Max(.01f,spawnThickness),Mathf.Max(.1f,areaDepth));
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            var noise = ps.noise;
            noise.enabled = turbulence > 0;
            noise.strength = Mathf.Clamp01(turbulence);
            noise.frequency = .35f;
            noise.scrollSpeed = .2f;
            noise.damping = true;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            float fi = Mathf.Clamp(fadeIn,0,.49f), fo = Mathf.Clamp(fadeOut,0,.49f);
            var gradient = new Gradient();
            gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[] {new GradientAlphaKey(fi>0?0:1,0),new GradientAlphaKey(1,Mathf.Max(.0001f,fi)),new GradientAlphaKey(1,Mathf.Min(.9999f,1-fo)),new GradientAlphaKey(fo>0?0:1,1)});
            col.color = new ParticleSystem.MinMaxGradient(gradient);
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.alignment = ParticleSystemRenderSpace.View;
            psRenderer.SetActiveVertexStreams(Streams);
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
            if (particleMaterial != null) psRenderer.sharedMaterial = particleMaterial;
            if (psRenderer.sharedMaterial == null || psRenderer.sharedMaterial.shader == null || psRenderer.sharedMaterial.shader.name != "PSX Framework/Environment/Atmospheric Particles")
            Debug.LogWarning("PSX Ultimate: assign an Atmospheric Particles material, or use the Environment creation menu.", this);
            if (block == null) block = new MaterialPropertyBlock();
            psRenderer.GetPropertyBlock(block);
            block.SetFloat(ShapeId,(float)shape);
            psRenderer.SetPropertyBlock(block);
            configuredParticleMaterial = particleMaterial;
            settingsHash = SettingsHash();
            lastRate = -1f;
            lastVelocity = new Vector3(float.NaN,0,0);
            UpdateMotion();
        }
        void UpdateMotion()
        {
            Vector2 wind = PSXGlobalWind.CurrentVelocity * Mathf.Max(0,windInfluence) + localDrift;
            Vector3 speed = new Vector3(wind.x,-fallSpeed,wind.y);
            if(windCoverageCompensation)
            {
                float travel=Mathf.Max(.05f,lifetime);
                Vector2 coverageWind=PSXGlobalWind.BaseVelocity*Mathf.Max(0,windInfluence)+localDrift;
                var shape=ps.shape;
                shape.position=new Vector3(-coverageWind.x*travel*.5f,spawnHeight,-coverageWind.y*travel*.5f);
                shape.scale=new Vector3(Mathf.Max(.1f,areaWidth+Mathf.Abs(coverageWind.x)*travel),Mathf.Max(.01f,spawnThickness),Mathf.Max(.1f,areaDepth+Mathf.Abs(coverageWind.y)*travel));
            }
            else
            {
                var shape=ps.shape;
                shape.position=new Vector3(0,spawnHeight,0);
                shape.scale=new Vector3(Mathf.Max(.1f,areaWidth),Mathf.Max(.01f,spawnThickness),Mathf.Max(.1f,areaDepth));
            }
            if (float.IsNaN(lastVelocity.x) || (lastVelocity-speed).sqrMagnitude > .000001f)
            {
                var velocity = ps.velocityOverLifetime;
                velocity.x = speed.x;
                velocity.y = speed.y;
                velocity.z = speed.z;
                lastVelocity = speed;
            }
            float rate = Mathf.Max(0, particlesPerSecond) * Mathf.Clamp01(intensity);
            if (!Mathf.Approximately(lastRate,rate))
            {
                var emission = ps.emission;
                emission.rateOverTime = rate;
                lastRate = rate;
            }
        }
        public void ApplyPreset(PSXAtmosphericPreset value)
        {
            preset = value;
            areaWidth=18;
            areaDepth=18;
            spawnHeight=6;
            spawnThickness=2;
            intensity=1;
            windInfluence=.3f;
            windCoverageCompensation=true;
            localDrift=Vector2.zero;
            fadeIn=.08f;
            fadeOut=.2f;
            randomRotation=true;
            sizeVariation=.4f;
            switch(value)
            {
                case PSXAtmosphericPreset.Rain: particlesPerSecond=650;
                maxParticles=2500;
                lifetime=1.4f;
                fallSpeed=10;
                width=.025f;
                height=.35f;
                tint=new Color(.68f,.79f,.88f,.6f);
                shape=PSXParticleShape.Square;
                randomRotation=false;
                turbulence=.03f;
                windInfluence=.28f;
                break;
                case PSXAtmosphericPreset.Snow: particlesPerSecond=180;
                maxParticles=3000;
                lifetime=11;
                fallSpeed=1.25f;
                width=.065f;
                height=.065f;
                tint=new Color(.94f,.96f,1,.85f);
                shape=PSXParticleShape.Flake;
                turbulence=.2f;
                windInfluence=.32f;
                break;
                case PSXAtmosphericPreset.Ash: particlesPerSecond=100;
                maxParticles=2000;
                lifetime=14;
                fallSpeed=.6f;
                width=.055f;
                height=.055f;
                tint=new Color(.7f,.68f,.63f,.8f);
                shape=PSXParticleShape.Square;
                turbulence=.3f;
                windInfluence=.25f;
                break;
                case PSXAtmosphericPreset.Dust: particlesPerSecond=45;
                maxParticles=1000;
                lifetime=12;
                fallSpeed=.08f;
                spawnHeight=1.5f;
                spawnThickness=4;
                width=.045f;
                height=.045f;
                tint=new Color(.82f,.73f,.57f,.45f);
                shape=PSXParticleShape.Soft;
                turbulence=.25f;
                windInfluence=.3f;
                break;
                case PSXAtmosphericPreset.Leaves: particlesPerSecond=12;
                maxParticles=500;
                lifetime=9;
                fallSpeed=1.3f;
                width=.14f;
                height=.22f;
                tint=new Color(.7f,.44f,.2f,.9f);
                shape=PSXParticleShape.Leaf;
                turbulence=.4f;
                windInfluence=.42f;
                break;
            }
            if (Application.isPlaying && isActiveAndEnabled)
            {
                Configure(true);
                ps.Play(false);
            }
        }
    }
}

using UnityEngine;

namespace Blackout.Enemies
{
    internal sealed class GuardianPlasmaEffect
    {
        private readonly ParticleSystem _core;
        private readonly ParticleSystem _embers;
        private readonly TrailRenderer _trail;

        internal GuardianPlasmaEffect(Transform pulse, Material material)
        {
            // 부모의 구체 크기를 물려받지 않도록 효과는 월드 단위로 구성한다.
            Transform root = new GameObject("Guardian Plasma").transform;
            root.SetParent(pulse, true);
            root.localPosition = Vector3.zero;
            pulse.GetComponent<MeshRenderer>().enabled = false;

            _core = CreateParticles(root, "Core", material);
            ParticleSystem.MainModule main = _core.main;
            main.maxParticles = 1;
            main.startLifetime = 5f;
            main.startSpeed = 0f;
            // 셰이더의 중심 절반이 실제 구체이고 나머지는 주변광이다.
            main.startSize = pulse.lossyScale.x * 2f;

            _embers = CreateParticles(root, "Embers", material);
            ConfigureEmbers(_embers);
            _trail = CreateTrail(root, material);

            Light glow = root.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.48f, 0.11f);
            glow.range = 3.5f;
            glow.intensity = 4f;
            glow.shadows = LightShadows.None;
        }

        internal void Play()
        {
            // 같은 탄을 재사용할 때 직전 충돌 지점에서 새 발사 위치까지 선이 이어지지 않게 한다.
            _trail.Clear();
            _core.Clear();
            _core.Play();
            _core.Emit(1);
            _embers.Clear();
            _embers.Play();
        }

        private static ParticleSystem CreateParticles(Transform parent, string name, Material material)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            ParticleSystem particles = child.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            child.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return particles;
        }

        private static void ConfigureEmbers(ParticleSystem particles)
        {
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 140f;
        }

        private static TrailRenderer CreateTrail(Transform root, Material material)
        {
            TrailRenderer trail = root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = 0.12f;
            trail.minVertexDistance = 0.04f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.42f, 1f, 0f);
            trail.textureMode = LineTextureMode.Stretch;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetFloat("_Trail", 1f);
            trail.SetPropertyBlock(properties);
            return trail;
        }
    }
}

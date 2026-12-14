using UnityEngine;
using UnityEngine.Rendering;

namespace Blackout.Enemies
{
    // 각 로봇이 생성될 때 한 번 준비하고 다음 발사에서도 같은 선, 입자, 조명을 사용한다.
    internal sealed class TrackerLaserEffect
    {
        private static readonly int Energy = Shader.PropertyToID("_Energy");
        private static readonly int Flare = Shader.PropertyToID("_Flare");
        private readonly MaterialPropertyBlock _properties = new();
        private readonly TrackerBalance _settings;
        private readonly EnemyView _view;
        private readonly LineRenderer _beam;
        private readonly ParticleSystem _glint;
        private readonly ParticleSystemRenderer _sprite;
        private readonly Light _spill;

        internal TrackerLaserEffect(EnemyView view, TrackerBalance settings)
        {
            _view = view;
            _settings = settings;
            _beam = Create<LineRenderer>("OpticBeam");
            _beam.enabled = false;
            _beam.positionCount = 2;
            _beam.useWorldSpace = true;
            _beam.sharedMaterial = settings.LaserMaterial;
            _beam.shadowCastingMode = ShadowCastingMode.Off;
            _beam.receiveShadows = false;

            _glint = Create<ParticleSystem>("EmitterGlint");
            _sprite = _glint.GetComponent<ParticleSystemRenderer>();
            _sprite.sharedMaterial = settings.LaserMaterial;
            _sprite.renderMode = ParticleSystemRenderMode.Billboard;
            ConfigureParticle();

            _spill = Create<Light>("LaserSpill");
            _spill.enabled = false;
            _spill.type = LightType.Point;
            _spill.shadows = LightShadows.None;
            _spill.color = settings.LaserColor;
            _spill.range = settings.SpillRange;
        }

        internal void Begin()
        {
            // 점광과 가로 섬광은 하나의 입자에서 밝기에 따라 연속적으로 변한다.
            _glint.Play();
            _glint.Emit(1);
        }

        internal void Charge(Vector3 target, float elapsed)
        {
            float progress = Mathf.Clamp01(elapsed / _settings.LaserWarning);
            ShowEmitter(target, Mathf.Lerp(0.08f, 0.5f, progress));
            if (elapsed >= _settings.LaserWarning - _settings.GuideSeconds)
                ShowBeam(target, 0.13f);
        }

        internal void Flash(Vector3 target)
        {
            ShowEmitter(target, 1f);
            ShowBeam(target, 1f);
            _spill.transform.position = Vector3.Lerp(_view.Origin, target, 0.32f);
            _spill.intensity = _settings.SpillIntensity;
            _spill.enabled = true;
        }

        internal void Fade(Vector3 target, float remaining)
        {
            // 빔을 먼저 지우고 발사 순간의 바닥 조명만 그 자리에 남긴다.
            _beam.enabled = false;
            float strength = Mathf.Clamp01(remaining / _settings.Afterglow);
            _spill.intensity = _settings.SpillIntensity * strength * strength;
            ShowEmitter(target, 0.28f * strength);
        }

        internal void Clear()
        {
            _beam.enabled = false;
            _spill.enabled = false;
            _glint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private T Create<T>(string name) where T : Component
        {
            var child = new GameObject(name);
            child.transform.SetParent(_view.transform, false);
            return child.AddComponent<T>();
        }

        private void ConfigureParticle()
        {
            _glint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _glint.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 1;
            main.startSpeed = 0f;
            main.startLifetime = _settings.LaserWarning + _settings.LaserDuration + _settings.Afterglow + 1f;
            main.startSize = _settings.FlareSize;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = _glint.shape;
            shape.enabled = false;
            var emission = _glint.emission;
            emission.enabled = false;
        }

        private void ShowEmitter(Vector3 target, float energy)
        {
            // 3D 모델 안쪽에 있는 판정 원점은 그대로 두고 빛만 흉부 표면으로 옮긴다.
            Vector3 origin = _view.Origin;
            _glint.transform.position = origin + (target - origin).normalized * 0.32f;
            Apply(_sprite, energy, 1f);
        }

        private void ShowBeam(Vector3 target, float energy)
        {
            _beam.enabled = true;
            _beam.widthMultiplier = _settings.BeamWidth;
            _beam.SetPosition(0, _glint.transform.position);
            _beam.SetPosition(1, target);
            Apply(_beam, energy, 0f);
        }

        private void Apply(Renderer renderer, float energy, float flare)
        {
            _properties.SetFloat(Energy, energy);
            _properties.SetFloat(Flare, flare);
            _properties.SetColor("_Tint", _settings.LaserColor);
            renderer.SetPropertyBlock(_properties);
        }
    }
}

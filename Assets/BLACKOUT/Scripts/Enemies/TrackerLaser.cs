using Blackout.Players;
using UnityEngine;

namespace Blackout.Enemies
{
    // 이동은 Enemy가 계속 처리한다. 이 클래스는 예고 시점에 고정한 위치로 한 번만 판정한다.
    internal sealed class TrackerLaser
    {
        private enum Stage { Ready, Aiming, Firing, Afterglow }

        private readonly EnemyView _view;
        private readonly TrackerBalance _settings;
        private readonly Player _player;
        private readonly TrackerLaserEffect _effect;
        private Vector3 _target;
        private Stage _stage;
        private float _deadline;
        private float _readyAt;

        internal TrackerLaser(EnemyView view, TrackerBalance settings, Player player)
        {
            _view = view;
            _settings = settings;
            _player = player;
            _effect = new TrackerLaserEffect(view, settings);
        }

        internal void Tick(Vector3 target)
        {
            if (_stage == Stage.Ready)
            {
                if (Time.time < _readyAt)
                    return;

                _target = target;
                _stage = Stage.Aiming;
                _effect.Begin();
                _deadline = Time.time + _settings.LaserWarning;
            }

            if (_stage == Stage.Aiming && Time.time >= _deadline)
                Fire();

            if (_stage == Stage.Firing && Time.time >= _deadline)
            {
                // 잔광은 재사용 대기시간 안에서만 재생한다.
                _stage = Stage.Afterglow;
                _deadline = Mathf.Min(_readyAt, _deadline + _settings.Afterglow);
            }

            switch (_stage)
            {
                case Stage.Aiming:
                    _effect.Charge(_target, _settings.LaserWarning - (_deadline - Time.time));
                    break;
                case Stage.Firing:
                    _effect.Flash(_target);
                    break;
                case Stage.Afterglow:
                    if (Time.time >= _deadline)
                        Cancel();
                    else
                        _effect.Fade(_target, _deadline - Time.time);
                    break;
            }
        }

        internal void Cancel()
        {
            if (_stage == Stage.Ready)
                return;

            _effect.Clear();
            _stage = Stage.Ready;
        }

        private void Fire()
        {
            _stage = Stage.Firing;
            _deadline = Time.time + _settings.LaserDuration;
            _readyAt = _deadline + _settings.LaserCooldown;

            // 예고 후 옆으로 피하거나 엄폐했다면 현재 플레이어 위치로 방향을 보정하지 않는다.
            Vector3 origin = _view.Origin;
            Vector3 delta = _target - origin;
            if (!Physics.Raycast(origin, delta, out RaycastHit hit, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            _target = hit.point;
            if (hit.transform.IsChildOf(_player.transform))
                _player.TryTakeDamage(_settings.LaserDamage);
        }
    }
}

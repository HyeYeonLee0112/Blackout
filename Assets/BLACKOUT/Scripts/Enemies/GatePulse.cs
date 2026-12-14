using Blackout.Core;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Enemies
{
    // 한 묶음의 펄스를 재사용한다. 전원이 꺼져도 이미 출발한 펄스는 별도로 이동한다
    public sealed class GatePulse : MonoBehaviour
    {
        private const float Speed = 12f;
        private const float Lifetime = 1.6f;
        private GameManager _game;
        private Player _player;
        private int _damage;
        private float _remaining;
        internal bool InFlight => gameObject.activeSelf;

        internal void Initialize(Player player, GameManager game, int damage)
        {
            _player = player;
            _game = game;
            _damage = damage;
        }

        internal void Launch(Vector3 origin, Vector3 direction)
        {
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            _remaining = Lifetime;
            gameObject.SetActive(true);
        }

        // 프레임 사이의 이동 구간을 검사해 얇은 벽과 플레이어를 통과하지 않게 한다
        private void Update()
        {
            if (!_game.IsPlaying)
                return;

            float step = Mathf.Min(_remaining, Time.deltaTime);
            float distance = step * Speed;
            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                gameObject.SetActive(false);
                if (hit.transform.IsChildOf(_player.transform))
                    _player.TryTakeDamage(_damage);
                return;
            }

            transform.position += transform.forward * distance;
            _remaining -= step;
            if (_remaining <= 0f)
                gameObject.SetActive(false);
        }
    }
}

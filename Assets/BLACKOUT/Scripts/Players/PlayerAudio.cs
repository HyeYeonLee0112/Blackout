using UnityEngine;

namespace Blackout.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Player), typeof(PlayerMovement), typeof(CharacterController))]
    public sealed class PlayerAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip[] footsteps;
        [SerializeField] private AudioClip normal;
        [SerializeField] private AudioClip pulse;
        [SerializeField] private AudioClip charged;
        [SerializeField, Min(0.1f)] private float stepDistance = 1.65f;
        [SerializeField, Range(0f, 1f)] private float stepVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float shotVolume = 0.72f;

        private Player _player;
        private PlayerMovement _movement;
        private CharacterController _controller;
        private AudioSource _source;
        private float _distance;
        private int _step;

        private void Awake()
        {
            _player = GetComponent<Player>();
            _movement = GetComponent<PlayerMovement>();
            _controller = GetComponent<CharacterController>();
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            _player.Equipment.AttackPerformed += PlayShot;
        }

        private void OnDisable()
        {
            _player.Equipment.AttackPerformed -= PlayShot;
            _source.Stop();
        }

        // 이동 처리 후 실제 수평 이동량만 센다. 점프, 벽 밀기, 승강기 이동에는 발소리가 나지 않는다.
        private void LateUpdate()
        {
            if (!_movement.IsGrounded || Time.deltaTime <= 0f)
                return;

            Vector3 velocity = _controller.velocity;
            velocity.y = 0f;
            _distance += velocity.magnitude * Time.deltaTime;
            if (_distance < stepDistance)
                return;

            _distance %= stepDistance;
            _source.PlayOneShot(footsteps[_step], stepVolume);
            _step = (_step + 1) % footsteps.Length;
        }

        // 실제로 자원이 소모된 뒤의 알림만 사용해 빈 장비나 충전 취소에는 소리를 내지 않는다.
        private void PlayShot(AttackKind kind)
        {
            AudioClip clip = kind switch
            {
                AttackKind.Pulse => pulse,
                AttackKind.ChargedPulse => charged,
                _ => normal
            };
            _source.PlayOneShot(clip, shotVolume);
        }
    }
}

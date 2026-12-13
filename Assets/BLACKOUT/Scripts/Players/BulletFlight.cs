using System.Collections;
using UnityEngine;

namespace Blackout.Players
{
    // 일반탄은 모델과 궤적을 함께 이동하고 펄스는 궤적만 표시한다
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrailRenderer))]
    public sealed class BulletFlight : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField, Min(0.01f)] private float duration = 0.22f;

        // 도착 위치를 월드 좌표로 받아 한 번만 재생한다
        public void Play(Vector3 destination)
        {
            StartCoroutine(Animate(destination));
        }

        // 첫 구간은 화면에서 이동을 볼 수 있게 천천히 시작하고 게임이 멈추면 함께 정지한다
        private IEnumerator Animate(Vector3 destination)
        {
            TrailRenderer trail = GetComponent<TrailRenderer>();
            Vector3 start = transform.position;
            trail.Clear();
            trail.AddPosition(start);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = Vector3.Lerp(start, destination, t * t);
            }

            if (model != null)
                model.SetActive(false);

            trail.emitting = false;
            Destroy(gameObject, trail.time);
        }
    }
}

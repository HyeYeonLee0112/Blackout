using System;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Blackout.Players
{
    // 프리팹마다 별도의 풀을 만들어 각 연출이 자신의 모델과 재질을 유지하게 한다
    internal sealed class BulletPool : IDisposable
    {
        private const int MaxIdleCount = 8;

        private readonly BulletFlight _prefab;
        private readonly Transform _root;
        private readonly ObjectPool<BulletFlight> _pool;

        // 첫 재생 전에 프리팹 하나를 준비하고 카메라 이동에 영향을 받지 않는 곳에 보관한다
        internal BulletPool(BulletFlight prefab, Transform root)
        {
            _prefab = prefab;
            _root = root;
            _pool = new ObjectPool<BulletFlight>(Create,
                actionOnRelease: flight => flight.ResetForPool(), actionOnDestroy: DestroyFlight,
                defaultCapacity: 1, maxSize: MaxIdleCount);
            _pool.Release(_pool.Get());
        }

        // 월드 좌표의 시작점과 도착점 사이를 이동할 연출 하나를 빌린다
        internal void Play(Vector3 start, Vector3 destination)
        {
            _pool.Get().Play(start, destination);
        }

        // 보관 중인 연출을 정리한다. 재생 중인 연출은 소유자가 루트와 함께 정리한다
        public void Dispose()
        {
            _pool.Dispose();
        }

        // 비어 있는 풀에만 새 연출을 추가하고 반환할 풀을 한 번 연결한다
        private BulletFlight Create()
        {
            BulletFlight flight = Object.Instantiate(_prefab, _root);
            flight.Initialize(_pool);
            return flight;
        }

        // 보관 한도를 넘거나 풀을 비울 때만 오브젝트를 제거한다
        private static void DestroyFlight(BulletFlight flight)
        {
            if (flight != null)
                Object.Destroy(flight.gameObject);
        }
    }
}

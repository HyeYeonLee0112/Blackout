using System;
using Blackout.Core;
using Blackout.Players;
using UnityEngine;
using UnityEngine.AI;

namespace Blackout.Enemies
{
    // 화물역의 순찰 경로와 기존 시설 표시에 각각 이동형과 고정형을 배치한다
    [DisallowMultipleComponent]
    public sealed class EnemyEncounter : MonoBehaviour
    {
        // 전력 표시와 외형은 서로 다른 오브젝트이므로 전원 상태와 파괴 상태를 구분한다
        [Serializable]
        private struct Station
        {
            public Transform mount;
            public GameObject powered;
            public Vector3 localCenter;
        }

        [SerializeField] private Player player;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private NavMeshData navigation;
        [SerializeField] private Enemy tracker;
        [SerializeField] private PatrolRoute[] routes;
        [SerializeField] private Enemy sentinel;
        [SerializeField] private Station[] stations;

        private NavMeshDataInstance _navigation;

        // 이동 가능한 구역을 먼저 등록한 뒤 첫 순찰 지점에 로봇을 생성한다
        private void Start()
        {
            _navigation = NavMesh.AddNavMeshData(navigation);
            foreach (PatrolRoute route in routes)
            {
                if (route.transform.childCount < 2)
                {
                    Debug.LogError($"순찰 경로 {route.name}에 지점이 두 개 이상 필요합니다", route);
                    continue;
                }

                Transform start = route.StartPoint;
                Enemy mobile = Instantiate(tracker, start.position, start.rotation, transform);
                mobile.name = $"Tracker_{route.name}";
                mobile.Initialize(player, gameManager, null, null, route);
                route.Tracker = mobile;
            }

            // 기존 저장 순서를 유지하기 위해 게이트에 추가된 두 번째 개체는 마지막에 등록한다
            var extra = new System.Collections.Generic.List<(Transform mount, GameObject power)>();
            foreach (Station station in stations)
            {
                GateSentinel[] pair = station.mount.GetComponentsInChildren<GateSentinel>();
                if (pair.Length > 0)
                {
                    if (pair.Length == 2)
                        pair[0].PairWith(pair[1]);

                    SpawnGateUnit(pair[0].transform, station.powered);
                    for (int i = 1; i < pair.Length; i++)
                        extra.Add((pair[i].transform, station.powered));
                    continue;
                }

                Vector3 position = station.mount.TransformPoint(station.localCenter);
                Enemy fixedUnit = Instantiate(sentinel, position, station.mount.rotation, transform);
                fixedUnit.Initialize(player, gameManager, station.powered, station.mount);
            }

            foreach (var unit in extra)
                SpawnGateUnit(unit.mount, unit.power);
        }

        private void SpawnGateUnit(Transform mount, GameObject power)
        {
            Enemy enemy = Instantiate(sentinel, mount.position, mount.rotation, transform);
            enemy.Initialize(player, gameManager, power, mount);
        }

        // 재시도 시 이전 씬의 이동 가능 구역을 남기지 않는다
        private void OnDestroy()
        {
            if (_navigation.valid)
                _navigation.Remove();
        }
    }
}

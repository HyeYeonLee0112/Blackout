using System;
using System.Collections.Generic;
using Blackout.Enemies;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Core
{
    // 실패 후 같은 씬을 다시 불러올 때 값만 넘긴다. 이전 씬의 오브젝트는 보관하지 않는다
    internal sealed class StationCheckpoint
    {
        internal enum Stage { None, CorridorClear, GatePassed, LiftClear }

        private sealed class Snapshot
        {
            internal Stage Stage;
            internal Player.Snapshot Player;
            internal Enemy.Snapshot[] Enemies;
            internal int[] Power;
            internal bool[] Searched;
            internal bool[] Open;
            internal bool[] Upper;
            internal bool GatePassed;
            internal bool EnteredCorridor;
        }

        private static Snapshot _pending;
        private Snapshot _latest;
        private readonly Player _player;
        private readonly SecurityGateSocket _gate;
        private readonly Enemy[] _enemies;
        private readonly FacilityPower[] _facilities;
        private readonly LootContainer[] _containers;
        private readonly PulseDoor[] _doors;
        private readonly FreightLift[] _lifts;

        // 적 생성이 끝난 뒤 한 번만 찾는다. 비활성 시설까지 같은 계층 순서로 수집한다
        internal StationCheckpoint(Player player, SecurityGateSocket gate)
        {
            _player = player;
            _gate = gate;
            GameObject[] roots = player.gameObject.scene.GetRootGameObjects();
            Array.Sort(roots, (a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            _enemies = Collect<Enemy>(roots);
            _facilities = Collect<FacilityPower>(roots);
            _containers = Collect<LootContainer>(roots);
            _doors = Collect<PulseDoor>(roots);
            _lifts = Collect<FreightLift>(roots);
        }

        // 에디터에서 도메인 재로드를 꺼도 이전 플레이가 다음 테스트로 넘어가지 않는다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => _pending = null;

        // 로드가 시작된 뒤 실패 재시도에만 기록을 넘긴다
        internal void PrepareRestart(bool retry) => _pending = retry ? _latest : null;

        // 같은 구역에서 다시 수색하거나 뒤로 이동해도 이전 기록을 덮어쓰지 않는다
        internal void TrySave(Stage stage, bool enteredCorridor)
        {
            if (stage <= (_latest?.Stage ?? Stage.None))
                return;
            if (!IsSafe())
                return;

            _latest = new Snapshot
            {
                Stage = stage,
                Player = new Player.Snapshot(_player),
                Enemies = Array.ConvertAll(_enemies, enemy => new Enemy.Snapshot(enemy)),
                Power = Array.ConvertAll(_facilities, facility => facility.Amount),
                Searched = Array.ConvertAll(_containers, container => container.Searched),
                Open = Array.ConvertAll(_doors, door => door.IsOpen),
                Upper = Array.ConvertAll(_lifts, lift => lift.IsUpper),
                GatePassed = _gate.HasPassed,
                EnteredCorridor = enteredCorridor
            };
            _player.NotifyCheckpoint("체크포인트 저장");
        }

        // 첫 Update 전에 전력과 통로, 적, 플레이어 순서로 복원한다
        internal bool TryRestore(out bool enteredCorridor)
        {
            enteredCorridor = false;
            Snapshot saved = _pending;
            _pending = null;
            if (saved == null)
                return false;
            if (!MatchesScene(saved))
            {
                Debug.LogWarning("화물역 구성이 바뀌어 체크포인트를 적용하지 않았습니다.");
                return false;
            }

            for (int i = 0; i < _facilities.Length; i++)
                _facilities[i].Restore(saved.Power[i]);
            _gate.Restore(saved.GatePassed);
            for (int i = 0; i < _lifts.Length; i++)
                _lifts[i].Restore(saved.Upper[i]);
            for (int i = 0; i < _doors.Length; i++)
            {
                if (saved.Open[i])
                    _doors[i].TryOpen();
            }
            for (int i = 0; i < _containers.Length; i++)
            {
                if (saved.Searched[i])
                    _containers[i].MarkSearched();
            }

            Physics.SyncTransforms();
            for (int i = 0; i < _enemies.Length; i++)
                _enemies[i].Restore(saved.Enemies[i]);

            _player.Restore(saved.Player);
            _latest = saved;
            _player.NotifyCheckpoint("체크포인트 복원");
            enteredCorridor = saved.EnteredCorridor;
            return true;
        }

        private bool IsSafe()
        {
            if (!_player.CanSavePosition)
                return false;
            foreach (FreightLift lift in _lifts)
            {
                if (lift.IsMoving)
                    return false;
            }
            foreach (Enemy enemy in _enemies)
            {
                if (enemy.InCombat)
                    return false;
            }
            return true;
        }

        private bool MatchesScene(Snapshot saved)
        {
            return saved.Enemies.Length == _enemies.Length && saved.Power.Length == _facilities.Length
                && saved.Searched.Length == _containers.Length && saved.Open.Length == _doors.Length
                && saved.Upper.Length == _lifts.Length;
        }

        private static T[] Collect<T>(GameObject[] roots) where T : Component
        {
            var result = new List<T>();
            foreach (GameObject root in roots)
                result.AddRange(root.GetComponentsInChildren<T>(true));
            return result.ToArray();
        }
    }
}

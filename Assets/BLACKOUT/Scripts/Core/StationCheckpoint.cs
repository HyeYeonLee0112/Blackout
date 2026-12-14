using System;
using System.Collections.Generic;
using Blackout.Enemies;
using Blackout.Interactions;
using Blackout.Players;
using UnityEngine;

namespace Blackout.Core
{
    // 세션 내 재시도와 시작 화면에서 읽은 기록을 구분한다
    internal sealed class StationCheckpoint
    {
        internal enum RestartMode { Fresh, Retry, Continue }
        // 저장 파일에는 숫자로 기록하므로 새 단계는 마지막에 추가한다
        internal enum Stage { None, CorridorClear, GatePassed, LiftClear, BeforeGuardian }

        [Serializable]
        internal sealed class Snapshot
        {
            public Stage Stage;
            public StationArea Area;
            public string Layout;
            public Player.Snapshot Player;
            public Enemy.Snapshot[] Enemies;
            public int[] Power;
            public bool[] Searched;
            public bool[] Open;
            public bool[] Upper;
            public bool GatePassed;
            public bool EnteredCorridor;
        }

        private static Snapshot _pending;
        private Snapshot _latest;
        private Snapshot _resume;
        private readonly string _layout;
        private readonly bool _useFile = true;

        internal bool CanContinue => _resume != null;
        internal StationArea? LastArea => _latest?.Area;
        internal bool HasGuardianCheckpoint => _latest?.Stage == Stage.BeforeGuardian;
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
            _layout = GetLayout();
#if UNITY_EDITOR
            _useFile = player.Game == null || player.Game.TestPreset == null;
#endif
            if (_useFile && player.Game != null && player.Game.CurrentState == GameState.MainMenu)
            {
                Snapshot saved = CheckpointStore.Load();
                RestoreLegacyDoorLayout(saved);
                if (MatchesScene(saved))
                    _resume = saved;
            }
        }

        // 에디터에서 도메인 재로드를 꺼도 이전 플레이가 다음 테스트로 넘어가지 않는다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => _pending = null;

        // 이어하기는 파일에서 읽은 값, 사망 재시도는 이번 플레이의 최신 값만 넘긴다
        internal void PrepareRestart(RestartMode mode)
        {
            _pending = mode switch
            {
                RestartMode.Continue => _resume,
                RestartMode.Retry => _latest,
                _ => null
            };
        }

        // 같은 구역에서 다시 수색하거나 뒤로 이동해도 이전 기록을 덮어쓰지 않는다
        internal void TrySave(Stage stage, bool enteredCorridor, StationArea area)
        {
            if (stage <= (_latest?.Stage ?? Stage.None))
                return;
            if (!IsSafe())
                return;

            _latest = new Snapshot
            {
                Stage = stage,
                Area = area,
                Layout = _layout,
                Player = new Player.Snapshot(_player),
                Enemies = Array.ConvertAll(_enemies, enemy => new Enemy.Snapshot(enemy)),
                Power = Array.ConvertAll(_facilities, facility => facility.Amount),
                Searched = Array.ConvertAll(_containers, container => container.Searched),
                Open = Array.ConvertAll(_doors, door => door.IsOpen),
                Upper = Array.ConvertAll(_lifts, lift => lift.IsUpper),
                GatePassed = _gate.HasPassed,
                EnteredCorridor = enteredCorridor
            };
            bool stored = _useFile && CheckpointStore.Save(_latest);
            _player.NotifyCheckpoint(stored ? "체크포인트 저장됨" : "이번 플레이에만 저장됨", area);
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
            _player.NotifyCheckpoint("체크포인트 복원됨", saved.Area);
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
            return saved != null && saved.Layout == _layout
                && saved.Stage > Stage.None && saved.Stage <= Stage.BeforeGuardian
                && Enum.IsDefined(typeof(StationArea), saved.Area)
                && saved.Player.Damage >= 0 && saved.Player.Damage < _player.MaxDurability
                && saved.Enemies?.Length == _enemies.Length && saved.Power?.Length == _facilities.Length
                && saved.Searched?.Length == _containers.Length && saved.Open?.Length == _doors.Length
                && saved.Upper?.Length == _lifts.Length;
        }

        // 첫 펄스 문이 없던 기록은 나머지 배치가 모두 같을 때만 닫힌 문 한 개를 추가해 읽는다
        private void RestoreLegacyDoorLayout(Snapshot saved)
        {
            if (_doors.Length != 1 || saved?.Open?.Length != 0)
                return;
            if (saved.Layout != GetLayout(includeDoors: false))
                return;

            saved.Open = new bool[1];
            saved.Layout = _layout;
        }

        // 배열 길이가 같아도 대상 순서가 바뀌면 이전 전력이나 보상을 다른 곳에 넣지 않는다
        private string GetLayout(bool includeDoors = true)
        {
            var names = new System.Text.StringBuilder();
            AppendPaths(_enemies);
            AppendPaths(_facilities);
            AppendPaths(_containers);
            if (includeDoors)
                AppendPaths(_doors);
            AppendPaths(_lifts);
            return Hash128.Compute(names.ToString()).ToString();

            void AppendPaths(Component[] items)
            {
                foreach (Component item in items)
                {
                    for (Transform node = item.transform; node != null; node = node.parent)
                        names.Append('/').Append(node.name);
                    names.Append('|');
                }
            }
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

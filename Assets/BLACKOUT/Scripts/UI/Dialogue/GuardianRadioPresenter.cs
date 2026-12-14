using System.Collections.Generic;
using Blackout.Core;
using Blackout.Dialogue;
using Blackout.Interactions;
using UnityEngine;

namespace Blackout.UI
{
    // 구역 목표와 첫 작업등 안내를 자동 송신한다. 전투 입력과 게임 시간은 그대로 유지한다.
    public sealed class GuardianRadioPresenter : MonoBehaviour
    {
        private enum Cue { Engage, Cool, Core, Reset }

        [SerializeField] private GameManager game;
        [SerializeField] private StationProgress progress;
        [SerializeField] private DialogueSequence sequence;
        [SerializeField] private DialogueView radioPrefab;
        [SerializeField, Min(1f)] private float duration = 5f;

        [SerializeField] private StationRadioGuide guide;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private PowerSocket[] worklightSockets = System.Array.Empty<PowerSocket>();

        private bool _worklightQueued;
        private bool _worklightHeard;

        private readonly HashSet<StationRadioGuide.Cue> _heard = new();
        private StationRadioGuide.Cue _pending;
        private StationArea _area;
        private float _delay;
        private DialogueView _view;
        private StationGoal? _previous;
        private float _remaining;

        private void LateUpdate()
        {
            if (!game.IsPlaying)
            {
                SetVisible(false);
                return;
            }

            if (_previous != progress.Goal || _area != progress.Area)
            {
                _area = progress.Area;
                Schedule(progress.Goal);
                _previous = progress.Goal;
            }

            UpdateGuidance();
            UpdateWorklightTip();

            SetVisible(_remaining > 0f);
            if (_remaining <= 0f)
                return;

            _view.Render(Time.deltaTime, Mathf.Clamp01(_remaining / 0.35f));
            _remaining -= Time.deltaTime;
        }

        // 경계만 스치거나 계단으로 우회하면 이전 목표의 대기 중인 안내를 폐기한다.
        private void Schedule(StationGoal goal)
        {
            _pending = null;
            _remaining = 0f;
            StationRadioGuide.Cue cue = guide.Find(_area, goal);
            if (cue == null)
            {
                AnnounceGuardian(goal);
                return;
            }

            if (_heard.Contains(cue))
                return;

            _pending = cue;
            _delay = cue.Delay;
        }

        // 한 번 송신한 구역 안내는 역주행해도 반복하지 않는다. 보스 패턴은 매번 안내한다.
        private void UpdateGuidance()
        {
            if (_pending == null)
                return;

            _delay -= Time.deltaTime;
            if (_delay > 0f)
                return;

            Play(_pending.Line, _pending.Duration);
            _heard.Add(_pending);
            _pending = null;
        }

        // 첫 조준은 기억하되 진행 중인 임무 무전이 끝난 후에만 안내한다.
        private void UpdateWorklightTip()
        {
            if (_worklightHeard || interaction == null)
                return;

            if (!_worklightQueued && interaction.CurrentTarget is PowerSocket socket)
                _worklightQueued = System.Array.IndexOf(worklightSockets, socket) >= 0;

            if (!_worklightQueued || _pending != null)
                return;
            if (_remaining > 0f)
                return;

            _worklightHeard = true;
            Play(guide.WorklightTip, duration);
        }

        private void AnnounceGuardian(StationGoal goal)
        {
            // 전력 한 칸을 회수하면 목표가 다시 Cool로 바뀌므로 첫 충전 안내를 반복하지 않는다.
            if (goal == StationGoal.Cool && _previous == StationGoal.ResetCooler)
                return;

            Cue? cue = goal switch
            {
                StationGoal.Guard => Cue.Engage,
                StationGoal.Cool => Cue.Cool,
                StationGoal.RearCore => Cue.Core,
                StationGoal.ResetCooler => Cue.Reset,
                _ => null
            };
            if (!cue.HasValue || (int)cue.Value >= sequence.Lines.Count)
                return;

            Play(sequence.Lines[(int)cue.Value], duration);
        }

        private void Play(DialogueLine line, float seconds)
        {
            if (_view == null)
                _view = Instantiate(radioPrefab, transform);

            SetVisible(true);
            _view.ShowRadio(sequence, line);
            _remaining = seconds;
        }

        private void SetVisible(bool visible)
        {
            if (_view != null && _view.gameObject.activeSelf != visible)
                _view.gameObject.SetActive(visible);
        }
    }
}

using System;
using Blackout.Dialogue;
using UnityEngine;

namespace Blackout.UI
{
    public sealed class DialoguePresenter : MonoBehaviour
    {
        [SerializeField] private DialogueView view;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.22f;
        [SerializeField, Min(0.1f)] private float skipSeconds = 1f;

        private DialogueSequence _sequence;
        private DialogueController _controller;
        private Action _onFinished;
        private int _startFrame;
        private float _opacity;
        private float _skipTime;
        private bool _closing;

        private void Update()
        {
            if (_controller == null || Time.frameCount == _startFrame)
                return;

            if (!Application.isFocused)
            {
                ResetSkip();
                return;
            }

            // 브리핑 중 게임 시간은 정지하므로 UI만 실제 경과 시간으로 진행한다.
            float delta = Time.unscaledDeltaTime;
            if (!_closing)
            {
                bool skipHeld = Input.GetKey(KeyCode.Escape);
                bool advancePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
                HandleInput(delta, skipHeld, advancePressed);
            }

            _opacity = Mathf.MoveTowards(_opacity, _closing ? 0f : 1f, delta / fadeSeconds);
            view.Render(delta, _opacity);
            if (_closing && _opacity <= 0f)
            {
                _controller = null;
                _onFinished();
            }
        }

        public void Begin(DialogueSequence sequence, Action onFinished)
        {
            _sequence = sequence;
            _controller = new DialogueController(sequence);
            _onFinished = onFinished;
            _startFrame = Time.frameCount;
            _closing = false;
            _opacity = 0f;
            ResetSkip();
            view.Show(sequence, _controller.Current, _controller.IsLast);
            view.Render(0f, _opacity);
        }

        private void HandleInput(float delta, bool skipHeld, bool advancePressed)
        {
            if (_sequence.AllowSkip && skipHeld)
            {
                _skipTime += delta;
                view.SetSkipProgress(_skipTime / skipSeconds);
                _closing = _skipTime >= skipSeconds;
                return;
            }

            if (_skipTime > 0f)
                ResetSkip();

            if (advancePressed)
                Advance();
        }

        private void Advance()
        {
            if (view.IsTyping)
            {
                view.Reveal();
                return;
            }

            if (!_controller.TryAdvance())
            {
                _closing = true;
                return;
            }

            view.Show(_sequence, _controller.Current, _controller.IsLast);
        }

        private void ResetSkip()
        {
            _skipTime = 0f;
            view.SetSkipProgress(0f);
        }
    }
}

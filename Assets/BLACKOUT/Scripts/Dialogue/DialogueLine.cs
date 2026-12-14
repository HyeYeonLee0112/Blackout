using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackout.Dialogue
{
    [Serializable]
    public sealed class DialogueLine
    {
        [Tooltip("강조할 단어는 <highlight>전력</highlight>처럼 감쌉니다.")]
        [SerializeField, TextArea(2, 4)] private string text;
        [SerializeField] private ControlAction[] controlHints = Array.Empty<ControlAction>();

        public string Text => text;
        public IReadOnlyList<ControlAction> ControlHints => controlHints;
    }
}

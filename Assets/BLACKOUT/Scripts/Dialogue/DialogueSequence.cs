using System.Collections.Generic;
using UnityEngine;

namespace Blackout.Dialogue
{
    // 한 번의 교신을 한 에셋에 저장한다. 재생 위치는 실행마다 별도로 관리한다.
    [CreateAssetMenu(menuName = "Blackout/Dialogue/Sequence", fileName = "DialogueSequence")]
    public sealed class DialogueSequence : ScriptableObject
    {
        [SerializeField] private string speaker;
        [SerializeField] private bool allowSkip = true;
        [SerializeField] private string completionText;
        [SerializeField] private DialogueLine[] lines = System.Array.Empty<DialogueLine>();

        public string Speaker => speaker;
        public bool AllowSkip => allowSkip;
        public string CompletionText => completionText;
        public IReadOnlyList<DialogueLine> Lines => lines;
    }
}

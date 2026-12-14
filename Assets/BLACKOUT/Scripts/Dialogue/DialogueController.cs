namespace Blackout.Dialogue
{
    public sealed class DialogueController
    {
        private readonly DialogueSequence _sequence;
        private int _index;

        public DialogueLine Current => _sequence.Lines[_index];
        public bool IsLast => _index == _sequence.Lines.Count - 1;

        public DialogueController(DialogueSequence sequence)
        {
            _sequence = sequence;
        }

        // 마지막 대사에서 넘기면 호출자가 종료 연출을 시작한다.
        public bool TryAdvance()
        {
            if (IsLast)
                return false;

            _index++;
            return true;
        }
    }
}

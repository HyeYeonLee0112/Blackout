using Blackout.Core;
using UnityEngine;

namespace Blackout.Dialogue
{
    // 같은 목표라도 검문소와 관제탑에서 필요한 안내가 달라 구역을 함께 비교한다.
    [CreateAssetMenu(menuName = "Blackout/Dialogue/Station Radio Guide")]
    public sealed class StationRadioGuide : ScriptableObject
    {
        [System.Serializable]
        public sealed class Cue
        {
            [SerializeField] private StationArea area;
            [SerializeField] private StationGoal goal;
            [SerializeField, Min(0f)] private float delay = 0.5f;
            [SerializeField, Min(1f)] private float duration = 4f;
            [SerializeField] private DialogueLine line;

            public float Delay => delay;
            public float Duration => duration;
            public DialogueLine Line => line;

            public bool Matches(StationArea currentArea, StationGoal currentGoal)
            {
                return currentArea == area && currentGoal == goal;
            }
        }

        [SerializeField] private Cue[] cues;
        [SerializeField] private DialogueLine worklightTip;

        public DialogueLine WorklightTip => worklightTip;

        public Cue Find(StationArea area, StationGoal goal)
        {
            foreach (Cue cue in cues)
            {
                if (cue.Matches(area, goal))
                    return cue;
            }
            return null;
        }
    }
}

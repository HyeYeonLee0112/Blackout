using Blackout.Interactions;
using UnityEngine;

namespace Blackout.UI
{
    [DisallowMultipleComponent]
    public sealed class InteractionPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private InteractionView view;

        private string _lastAction;
        private string _progressLabel;

        // 플레이어의 이동과 상호작용 처리가 끝난 뒤 같은 프레임에 안내를 갱신한다
        private void LateUpdate()
        {
            InteractionInfo info = interaction != null ? interaction.GetCurrentInfo() : default;
            if (string.IsNullOrWhiteSpace(info.ActionName))
            {
                view.Hide();
                return;
            }

            if (!info.CanInteract)
            {
                view.ShowBlocked(info.BlockedReason, info.BlockedReason == "전력 부족");
                return;
            }

            if (interaction.IsHolding)
            {
                view.ShowProgress(GetProgressLabel(info.ActionName), interaction.HoldProgress);
                return;
            }

            view.ShowPrompt(info.ActionName, info.HoldDuration > 0f);
        }

        private void OnDisable()
        {
            view.Hide();
        }

        // 같은 작업의 진행률만 달라질 때는 문구를 다시 만들지 않는다
        private string GetProgressLabel(string actionName)
        {
            if (_lastAction == actionName)
                return _progressLabel;

            _lastAction = actionName;
            string label = actionName.EndsWith("하기") ? actionName.Substring(0, actionName.Length - 2) : actionName;
            _progressLabel = label + " 중";
            return _progressLabel;
        }
    }
}

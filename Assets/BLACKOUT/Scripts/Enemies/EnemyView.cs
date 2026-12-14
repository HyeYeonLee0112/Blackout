using System.Collections;
using UnityEngine;

namespace Blackout.Enemies
{
    // 행동 예고는 붉은 선과 발광으로, 적의 피격은 짧은 흰색 점멸로 구분한다
    [DisallowMultipleComponent]
    public sealed class EnemyView : MonoBehaviour
    {
        [SerializeField] private Renderer indicator;
        [SerializeField] private Renderer[] distantBodies = System.Array.Empty<Renderer>();
        [SerializeField] private LineRenderer warning;
        [SerializeField] private Material idle;
        [SerializeField] private Material alert;
        [SerializeField] private Material hit;

        private Material _current;
        private float _flashUntil;

        public Vector3 Origin => transform.position + transform.up * warning.transform.localPosition.y;

        internal void AttachGateLight(Transform housing)
        {
            indicator.transform.SetParent(housing, false);
            indicator.transform.localPosition = new Vector3(0f, 0.18f, 0.535f);
            indicator.transform.localScale = new Vector3(0.52f, 0.05f, 0.09f);
            // 공용 프리팹의 폭 곡선을 유지하고 예고선만 가늘게 표시한다
            warning.widthMultiplier = 0.36f;
        }

        // 피격 도중 거리가 바뀌어도 새로 보이는 몸체가 같은 색을 유지한다.
        private void SetIndicatorMaterial(Material material)
        {
            indicator.sharedMaterial = material;
            foreach (Renderer body in distantBodies)
                body.sharedMaterial = material;
        }

        internal void HideWarning() => warning.enabled = false;

        // 피격 표시가 끝나면 현재 행동의 색상으로 복귀한다
        private void Update()
        {
            if (_flashUntil > 0f && Time.time >= _flashUntil)
            {
                _flashUntil = 0f;
                SetIndicatorMaterial(_current);
            }
        }

        // 전원이 꺼지거나 행동이 취소되면 진행 중인 예고도 숨긴다
        internal void SetPhase(Enemy.Phase phase)
        {
            // 추적 로봇은 몸 전체가 표시 대상이다. 처치 후에도 외형을 끄지 않는다
            bool showBody = indicator is SkinnedMeshRenderer;
            indicator.enabled = showBody || (phase != Enemy.Phase.Offline && phase != Enemy.Phase.Dead);
            if (phase == Enemy.Phase.Dead)
                _flashUntil = 0f;
            warning.enabled = phase == Enemy.Phase.Warning || phase == Enemy.Phase.DashWarning;
            _current = warning.enabled ? alert : idle;
            if (_flashUntil <= 0f)
                SetIndicatorMaterial(_current);
        }

        // 회로가 다시 켜지더라도 고장 난 고정형의 경고등과 표시가 살아나지 않게 한다
        internal void PowerDown(Transform mount, GameObject powered, bool restoring)
        {
            foreach (Renderer lamp in powered.GetComponentsInChildren<Renderer>(true))
                lamp.enabled = false;
            foreach (Light light in powered.GetComponentsInChildren<Light>(true))
                light.enabled = false;

            StartCoroutine(Sag(mount, restoring));
        }

        // 시설마다 원점이 달라 실제 본체의 월드 중심을 축으로 아래로 기울인다
        private IEnumerator Sag(Transform mount, bool restoring)
        {
            const float duration = 0.55f;
            Vector3 center = transform.position;
            Vector3 offset = mount.position - center;
            Quaternion initial = mount.rotation;
            Vector3 axis = mount.TransformDirection(Vector3.right);
            if (offset.sqrMagnitude > 1f)
                axis = Vector3.forward;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += restoring ? duration : Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                Quaternion rotation = Quaternion.AngleAxis(38f * progress * progress, axis);
                mount.SetPositionAndRotation(center + rotation * offset, rotation * initial);
                yield return null;
            }
        }

        // 월드 좌표로 전달받은 목적지까지 예고선을 표시한다
        internal void ShowWarning(Vector3 target)
        {
            warning.SetPosition(0, Origin);
            warning.SetPosition(1, target);
        }

        // 행동 시간을 바꾸지 않고 피격 사실만 잠시 보여 준다
        internal void FlashHit()
        {
            SetIndicatorMaterial(hit);
            _flashUntil = Time.time + 0.16f;
        }
    }
}

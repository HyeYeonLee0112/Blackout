using UnityEngine;

namespace Blackout.Interactions
{
    // 한 단자의 전력으로 작업등과 같은 회로의 보안 장치를 함께 켠다
    [DisallowMultipleComponent]
    public sealed class WorklightCircuit : MonoBehaviour
    {
        [SerializeField] private FacilityPower power;
        [SerializeField] private GameObject[] outputs;
        [SerializeField] private Renderer[] bulbs = System.Array.Empty<Renderer>();

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _properties;

        internal bool IsLit => isActiveAndEnabled && power.IsPowered;

        // 시설이 다시 켜져도 현재 보관량을 적용하고 이후 전력 이동을 구독한다
        private void OnEnable()
        {
            power.Changed += Refresh;
            Refresh();
        }

        // 관제탑의 초기 미리보기 적용이 끝난 뒤 실제 플레이 상태로 맞춘다
        private void Start()
        {
            Refresh();
        }

        // 회로가 꺼진 동안 조명과 보안 장치가 계속 동작하지 않게 한다
        private void OnDisable()
        {
            power.Changed -= Refresh;
            // 씬을 내리는 동안에는 다른 루트의 출력이 이미 파괴될 수 있다
            if (!gameObject.scene.isLoaded)
                return;
            SetActive(false);
        }

        // 전력이 필요한 만큼 모인 경우에만 회로를 작동시킨다
        private void Refresh()
        {
            SetActive(power.IsPowered);
        }

        // 연결된 조명과 경계 표시의 활성 상태를 함께 변경한다
        private void SetActive(bool powered)
        {
            foreach (GameObject output in outputs)
            {
                if (output != null)
                    output.SetActive(powered);
            }

            // 하역장 전구는 공유 재질을 유지하고 이 회로에 연결된 표면만 밝힌다
            foreach (Renderer bulb in bulbs)
            {
                if (bulb == null)
                    continue;

                _properties ??= new MaterialPropertyBlock();
                bulb.GetPropertyBlock(_properties);
                _properties.SetColor(Emission, powered ? new Color(2.4f, 2.76f, 3f) : Color.black);
                bulb.SetPropertyBlock(_properties);
            }
        }
    }
}

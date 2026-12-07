using System;
using Blackout.Infrastructure.SceneManagement;
using UnityEngine;
using VContainer;

namespace Blackout.Infrastructure.Bootstrap
{
    // 공통 객체의 연결이 끝나면 첫 플레이 장면으로 진입을 요청한다.
    [DisallowMultipleComponent]
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("Build Profiles의 장면 목록에 활성화된 전체 에셋 경로")]
        private string _cargoStationScenePath = "Assets/BLACKOUT/Scenes/Levels/CargoStation.unity";

        private SceneLoader _sceneLoader;

        // AppScope에 등록된 이 컴포넌트의 [Inject] 메서드에 VContainer가 SceneLoader를 전달한다.
        // Construct는 공식 예제에서도 쓰는 이름이다. 다른 이름으로 바꿔도 된다.
        [Inject]
        public void Construct(SceneLoader sceneLoader)
        {
            if (sceneLoader is null)
            {
                throw new ArgumentNullException(nameof(sceneLoader));
            }

            _sceneLoader = sceneLoader;
        }

        // async void는 Unity 진입점에만 두고,
        // 실제 작업은 기다릴 수 있는 Awaitable을 반환하는 SceneLoader에 맡긴다.
        private async void Start()
        {
            try
            {
                if (_sceneLoader == null)
                {
                    throw new InvalidOperationException("AppScope의 Bootstrap 참조와 객체 등록을 확인하세요.");
                }

                await _sceneLoader.LoadCargoStationAsync(_cargoStationScenePath);
            }
            catch (Exception exception)
            {
                // async 진입점에서 오류를 삼키지 않고 원인과 호출 위치를 Console에 남긴다.
                Debug.LogException(exception, this);
            }
        }
    }
}

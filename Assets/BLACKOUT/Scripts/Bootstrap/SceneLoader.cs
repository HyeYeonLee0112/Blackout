using System;
using Blackout.Infrastructure.Bootstrap;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Blackout.Infrastructure.SceneManagement
{
    // Bootstrap을 유지하면서 CargoStation을 열고 장면 사이의 연결을 검사한다.
    public sealed class SceneLoader
    {
        private readonly LifetimeScope _appScope;
        private bool _isLoading;

        // VContainer가 이 로더를 등록한 범위의 LifetimeScope를 전달한다.
        // MonoBehaviour가 아니므로 GameObject에 붙이지 않고 컨테이너가 생성한다.
        public SceneLoader(LifetimeScope appScope)
        {
            if (appScope is null)
            {
                throw new ArgumentNullException(nameof(appScope));
            }

            _appScope = appScope;
        }

        public async Awaitable<Scene> LoadCargoStationAsync(string scenePath)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                throw new ArgumentException("열 장면의 경로가 비어 있습니다.", nameof(scenePath));
            }

            if (_isLoading)
            {
                throw new InvalidOperationException("이미 장면을 여는 중입니다.");
            }

            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                throw new InvalidOperationException($"빌드 장면 목록에 활성화된 장면이 없습니다: {scenePath}");
            }

            if (SceneManager.GetSceneByPath(scenePath).isLoaded)
            {
                throw new InvalidOperationException($"이미 열린 장면입니다. BootstrapScene만 열고 시작하세요: {scenePath}");
            }

            _isLoading = true;
            try
            {
                // 이 블록 안에서 만들어진 GameScope가 공통 AppScope를 부모로 삼는다.
                // Additive는 기존 BootstrapScene을 닫지 않고 새 장면을 더하는 방식이다.
                using (LifetimeScope.EnqueueParent(_appScope))
                {
                    AsyncOperation loading = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
                    if (loading == null)
                    {
                        throw new InvalidOperationException($"장면 로드를 시작하지 못했습니다: {scenePath}");
                    }

                    // Unity 6의 Awaitable 지원을 사용한다. 별도 UniTask 패키지는 필요 없다.
                    // await는 화면을 멈추지 않고 로드 완료 뒤에 아래 코드를 이어 실행한다.
                    await loading;
                }

                Scene loadedScene = SceneManager.GetSceneByPath(scenePath);
                if (!loadedScene.IsValid())
                {
                    throw new InvalidOperationException($"로드한 장면을 찾을 수 없습니다: {scenePath}");
                }

                if (!loadedScene.isLoaded)
                {
                    throw new InvalidOperationException($"로드한 장면을 찾을 수 없습니다: {scenePath}");
                }

                ValidateGameScope(loadedScene);

                // 이후 Instantiate한 객체의 기본 소속과 장면 조명 설정을 CargoStation으로 맞춘다.
                // 활성 장면을 바꾸는 것만으로 Bootstrap의 카메라나 조명이 꺼지지는 않는다.
                bool activeSceneChanged = SceneManager.SetActiveScene(loadedScene);
                if (!activeSceneChanged)
                {
                    throw new InvalidOperationException($"활성 장면으로 바꾸지 못했습니다: {scenePath}");
                }

                // 이것은 장면 연결 완료다. 입력 허용·체크포인트 준비 완료 판정은 2단계에서 추가한다.
                return loadedScene;
            }
            finally
            {
                // 성공과 실패 어느 쪽에서도 진행 중 표시를 남기지 않는다.
                _isLoading = false;
            }
        }

        private void ValidateGameScope(Scene scene)
        {
            GameScope gameScope = null;
            GameObject[] sceneRoots = scene.GetRootGameObjects();

            foreach (GameObject root in sceneRoots)
            {
                // 다른 장면까지 전역 검색하지 않고 방금 연 장면의 연결만 검사한다.
                GameScope[] rootGameScopes = root.GetComponentsInChildren<GameScope>(true);

                foreach (GameScope candidate in rootGameScopes)
                {
                    if (gameScope != null)
                    {
                        throw new InvalidOperationException($"GameScope는 장면에 하나만 두어야 합니다: {scene.path}");
                    }

                    gameScope = candidate;
                }
            }

            if (gameScope == null)
            {
                throw new InvalidOperationException(
                    $"활성 GameScope 하나와 AppScope 부모 연결이 필요합니다: {scene.path}");
            }

            if (!gameScope.isActiveAndEnabled)
            {
                throw new InvalidOperationException(
                    $"활성 GameScope 하나와 AppScope 부모 연결이 필요합니다: {scene.path}");
            }

            if (gameScope.Container == null)
            {
                throw new InvalidOperationException(
                    $"활성 GameScope 하나와 AppScope 부모 연결이 필요합니다: {scene.path}");
            }

            if (gameScope.Parent != _appScope)
            {
                throw new InvalidOperationException(
                    $"활성 GameScope 하나와 AppScope 부모 연결이 필요합니다: {scene.path}");
            }
        }
    }
}

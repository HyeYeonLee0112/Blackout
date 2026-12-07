using System;
using Blackout.Infrastructure.SceneManagement;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Blackout.Infrastructure.Bootstrap
{
    // BootstrapScene에서 공통 객체를 만들고 필요한 상대를 연결하는 조립 지점.
    [DisallowMultipleComponent]
    public sealed class AppScope : LifetimeScope
    {
        [SerializeField, Tooltip("같은 BootstrapScene에 있는 시작 담당 컴포넌트")]
        private AppBootstrap _bootstrap;

        // Unity의 Awake에서 LifetimeScope가 호출한다. 직접 호출할 필요는 없다.
        protected override void Configure(IContainerBuilder builder)
        {
            if (_bootstrap == null)
            {
                throw new InvalidOperationException(
                    "AppScope의 Bootstrap에 같은 장면의 AppBootstrap을 연결해야 합니다.");
            }

            if (_bootstrap.gameObject.scene != gameObject.scene)
            {
                throw new InvalidOperationException(
                    "AppScope의 Bootstrap에 같은 장면의 AppBootstrap을 연결해야 합니다.");
            }

            // 이 범위 안에서 로더 하나를 공유한다. 전역 static Instance를 만들지는 않는다.
            // 자식 GameScope도 부모의 등록을 사용하므로 같은 로더를 전달받을 수 있다.
            builder.Register<SceneLoader>(Lifetime.Singleton);

            // Inspector에 이미 있는 컴포넌트를 등록하고 Construct의 인자를 전달한다.
            // 등록은 이곳에서, 첫 장면을 여는 시점의 결정은 AppBootstrap에서 맡는다.
            builder.RegisterComponent(_bootstrap);
        }
    }
}

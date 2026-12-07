using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Blackout.Infrastructure.Bootstrap
{
    // CargoStation에서 사용할 객체의 수명과 등록 범위를 정하는 조립 지점.
    [DisallowMultipleComponent]
    public sealed class GameScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            // 장면 사이의 부모는 Hierarchy의 Transform 부모와 다르다.
            // SceneLoader의 EnqueueParent가 이 장면이 열릴 때 AppScope를 연결한다.
            bool hasAppScopeParent = Parent is AppScope;
            if (!hasAppScopeParent)
            {
                throw new InvalidOperationException(
                    "GameScope에는 준비된 AppScope가 필요합니다. 현재 1단계에서는 BootstrapScene에서 Play하세요.");
            }

            if (Parent.Container == null)
            {
                throw new InvalidOperationException(
                    "GameScope에는 준비된 AppScope가 필요합니다. 현재 1단계에서는 BootstrapScene에서 Play하세요.");
            }

            // 1단계에서는 부모의 공통 등록만 사용한다.
            // 플레이 준비를 구현할 때 이곳에 장면 전용 객체를 등록한다.
            // 부모의 SceneLoader를 다시 등록하면 다른 객체가 생기므로 등록하지 않는다.
        }
    }
}

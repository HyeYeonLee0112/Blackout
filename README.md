# BLACKOUT

> 정전된 화물역에서 제한된 전력을 회수하고 다시 배치해 길과 위험을 바꾸는 3인칭 액션 프로토타입.
## 현재 상태

- Unity: `6000.3.22f1`
- 렌더 파이프라인: URP 17.3.0
- 플랫폼: Windows PC, 키보드·마우스
- 단계: W02 프로젝트 셋업 및 TPS 이동 그레이박스
- 외부 에셋: 주 환경 `Sci-Fi Construction Kit (Modular)`, 주인공 `Striker14` 채택 · **주 환경은 설치·URP 검증 전**

## 핵심 플레이

플레이어는 도시 시설 관리 작업자다. 화물역의 비상 전력 세 칸을 펄스총으로 옮겨 조명과 화물 승강기를 작동시킨다. 전력을 넣으면 길이 열리지만 정지해 있던 방어 장비도 깨어난다. 전력을 회수하면 시설은 다시 꺼지고 위험 배치도 달라진다.

```mermaid
flowchart LR
    A[탐색·전투] --> B[로봇 전력 흡수]
    B --> C[시설에 전력 주입]
    C --> D[길과 위험 변화]
    D --> E[전력 회수 또는 전진]
    E --> A
```

## 기말 필수 범위

- TPS 이동·조준·피격과 펄스총 한 자루
- 기본 사격, 충전 사격, 전력 흡수·주입
- 추적 로봇, 고정 포탑, 2단계 경비 로봇 보스
- 전력 상태에 따라 바뀌는 조명과 화물 승강기
- 적 처치 후 전력 회수, 1회 충전소, 같은 장면의 체크포인트
- 화물역 진입부터 보스 승리까지 10~15분 플레이
- Windows 빌드, 플레이 영상, README, 에셋 출처

5개 구역 전체, 감시 드론, 방패 유닛, 여러 장면을 넘나드는 저장은 기말 이후 확장 범위다.

## 문서

- [공간 설계도 원본과 미리보기](design/README.md) — 두 층의 공간·적 배치·순찰 검토안, 브라우저에서 실행하는 HTML
- [전체 문서 구조와 안내](docs/README.md)
- [BLACKOUT 기술 설계](docs/production/BLACKOUT_TechnicalDesign.md) — 구조·책임·상태 소유권·의존 관계·대안
- [구현 태스크와 단계별 따라하기](docs/production/implementation/README.md) — 42개 태스크의 MD 유무·내용 점검·구현 검증 상태, T00~T08 상세 실습
- [게임 기획서](docs/planning/BLACKOUT_PRD.md)
- [아트 바이블](docs/art-direction/BLACKOUT_ArtBible.md)
- [폰트·타이포그래피 가이드](docs/art-direction/BLACKOUT_Typography.md)
- [무료 에셋 선정·설치 가이드](docs/assets/BLACKOUT_AssetGuide.md)
- [에셋 상태와 출처 원장](docs/assets/BLACKOUT_AssetManifest.json)
- [강의계획서](docs/course/강의계획서.md)

## 주차별 구현

| 주차 | 플레이 가능한 결과 | 기능과 함께 붙이는 최소 UI |
|---|---|---|
| W02 | TPS 이동·회전·점프 그레이박스, Windows 빌드 | 조준점·체력·전력 3칸 틀 |
| W03 | 펄스 발사체의 생성·이동·충돌·제거 | 조준 반응·명중 표시 |
| W04 | NavMesh 추적 로봇과 사격 효과·소리 | 적 감지 개발 표시 |
| W05 | 순찰→발견→추격→공격 AI | 경계 상태 표시 |
| W06 | 이동·조준·사격·피격 1분 전투 | 체력 HUD·피격 피드백 |
| W07 | 적 애니메이션·사망·잔류 전력 | 전력 3칸·흡수 안내 |
| W08 | 중간 필기시험 | A4 요약 메모 |
| W09 | 유한 조우와 초기화 | 남은 적·목표 표시 |
| W10 | 플레이어 사망과 1회 충전소 | 사망·회복 이유 표시 |
| W11 | 시설 상태·체크포인트 복원 | 목표·저장·복원 알림 |
| W12 | 2단계 보스 시제품 | 보스 체력·공격 예고 |
| W13 | 10~15분 화물역–보스 수직 조각 | 목표·시설 상태·승리 화면 |
| W14 | 플레이테스트 상위 문제 3개 수정 | 가독성·크기·타이밍 개선 |
| W15 | 빌드·영상·발표 자료 | 최종 HUD·메뉴 검수 |

## 실행

Unity Hub에서 `BlackOut` 폴더를 Unity `6000.3.22f1`로 연다. 조작법과 실행 파일 링크는 실제 구현이 확인되는 주차에만 이 문서에 추가한다.

## 에셋과 출처

유료 에셋은 사용하지 않는다. 외부 에셋은 원본 배포 페이지와 라이선스를 [에셋 원장](docs/assets/BLACKOUT_AssetManifest.json)에 기록한 뒤, Unity 6 URP에서 재질·리그·성능을 통과한 것만 실제 사용 상태로 바꾼다. 저장소에 포함된 외부 원본 파일은 각 배포처의 재배포 조건을 따른다.

주인공은 Sketchfab의 [Jumpsuit Low Poly Game Ready (Striker14)](https://sketchfab.com/3d-models/jumpsuit-low-poly-game-ready-striker14-da288adbddf949aa85962968732f0999)를 채택했다. CC BY 4.0 출처 표기가 필요하며, 현재는 Unity Humanoid와 TPS 애니메이션 검증 전이다.

주 환경은 Sickhead Games의 [Sci-Fi Construction Kit (Modular)](https://assetstore.unity.com/packages/3d/environments/sci-fi/sci-fi-construction-kit-modular-159280)을 채택했다. 벽·바닥·천장·통로·계단과 창고 소품을 한 팩에서 구성할 수 있다는 점을 우선했으며, 현재는 Unity 6 URP 재질·모듈 결합·콜라이더·성능 검증 전이다. 이미 가져온 `Modern Industrial Pack`은 주환경이 아니라 철골 발판·배관·케이블·조명 보조용으로만 검토한다.

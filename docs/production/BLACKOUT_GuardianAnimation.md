# BLACKOUT 관제탑 경비 로봇 동작 제작 가이드

`TowerGuardian`이 행동과 판정 시점을 결정하고 `GuardianMotion`이 같은 진행률로 관절 동작을 재생한다. `GuardianRig`가 등 장치와 피격 부위, 경고등을 제어한다.

## 제작 기록

- 정면 원화 `Boss_Concept_v01.png`를 Scenario의 [Tripo 3.1](https://app.scenario.com/assets?openAssetId=asset_Fg12UwQ4i5KBHgTjPTFQCR9r)에 입력했다. 생성 비용은 53 CU다.
- Tripo Rigging 1.0의 `biped:walk`로 관절과 보행을 만들었다. 비용은 70 CU다. [관절 모델](https://app.scenario.com/assets?openAssetId=asset_MqbRj7kJckSKfxKxjHRRR1yV)과 [보행 파일](https://app.scenario.com/assets?openAssetId=asset_f8kmyEQbBy2Kr1bQtU7L599e)을 함께 받았다.
- Unity 모델은 `Assets/BLACKOUT/Art/Characters/Enemies/Guardian/GuardianWalk.fbx`에 있다. 높이는 3.3m다. `Walk.anim`은 Tripo 보행의 발 높이를 보정한 사본이다. 나머지 8개 클립은 기본 관절 자세를 복원한 뒤 Unity에서 직접 만들었다. 피격은 진행 중인 자세에 상체 반동을 더한다.
- 등 장치는 `Boss_BackCore_Detail_v01.png`의 청록색 세로 코어와 보호대를 참고해 별도 부품으로 만들었다. 아래 문장은 동작을 다시 제작할 때 사용할 지시문이다.

## 공통 프롬프트

각 동작을 만들 때 아래 공통 문장에 표의 동작 하나를 이어 붙인다. 모델 기준은 `Assets/BLACKOUT/Prefabs/Characters/TowerGuardian.prefab`이다.

> Animate the supplied industrial cargo-station guardian in place, 30 fps, metric scale, Y up, local +Z forward. Preserve the two armored legs, oversized feet, articulated hands, recessed head, dark industrial plating, diagonal ochre hazard stripes, chest projector, rear quarter heat sinks and cyan dorsal core. Keep all panels rigid. Lock scale and topology. Move parts only on their mechanical axes. Convey heavy mass through delayed settling, short travel and planted contacts. Keep the root fixed for gameplay movement. No camera motion, extra limbs, humanoid gestures, stretching, floating, debris, text or baked effects. Use a fixed three-quarter view for review, rear view for maintenance actions. Return to the supplied neutral pose unless an end pose is specified.

## 동작별 프롬프트

| 동작 | 제작용 영문 지시 |
| --- | --- |
| 대기 Standby | Stand on both feet in a wide, balanced stance. Relax the arms at the sides and keep the rear shutters closed. Make the first and last frames identical. |
| 보행 Advance | Loop a heavy biped walk with alternating planted soles, restrained arm counter-swing and a level chest. Ease into a wide stance before aiming. |
| 좌우 선회 Advance | Make mirrored left and right quarter-turn studies. Use short alternating pivot steps, keep the inside foot low and the shoulders aligned with the chassis. Leave world yaw to the controller. Finish planted. |
| 직선 공격 준비 Aim | Brace for 1.2 s. Flex both knees and raise the forearms. Turn the chest slit red. Track the target with the sight for 0.85 s, then freeze its direction for the last 0.35 s. Do not fire early. |
| 발사와 방열 Recoil | Start at discharge. Kick the shoulders back, release elbow tension and settle the torso forward while keeping both soles planted. Extend both amber rear heat sinks within 0.2 s. Hold the feet and heading for 1.6 s total. Keep the central shutters shut. |
| 내려찍기 준비 Raise | Over 1.5 s flex the knees, raise both arms above shoulder height, hold through 88 percent of the motion, then drive both hands down and sink into a deep squat. |
| 충격과 복귀 Recover | Start on floor contact. Keep the wrists straight and the hands low. Rise through the hips over two seconds. Expose both amber heat sinks, keeping the central shutters closed. Hold heading and position for 2 s. |
| 유효 피격 | Overlay a 0.14 s white flash and a six-degree kick with two degrees of roll. Blend rapidly back into the current pose without interrupting the attack cycle. Do not move the root. |
| 장갑 방어 | Give a short cyan lamp response for 0.14 s. Preserve the active pose, current heading and attack timing. Avoid a stagger or open shutters. |
| 과열 Overheat | Interrupt the current wind-up. Over 2 s arch the back, splay the arms outward, then stagger forward into a braced stance. Keep the rear core sealed until coolant arrives. |
| 개방 Opening | Freeze locomotion. Slide the paired rear shutters outward 38 cm each over half a second. Hold clear for the remaining 0.05 s. Reveal the cyan maintenance core only between the rails. |
| 노출 Exposed | Hold the exposed rear core unobstructed at shoulder height for 8 s. Keep the torso, arms and heading fixed. Switch perimeter lamps to red for the last second. Keep the core cyan. |
| 폐쇄와 재시동 Closing, Restart | Start from the current opening distance. Slide both shutters inward symmetrically within 0.5 s. Hold the sealed pose for 1 s before locomotion resumes. Never discharge on restart. |
| 정지 Collapse, Dead | Cut all lights at once. Buckle both knees, drop onto the shins and fold the torso forward with the arms hanging low. Settle with a small asymmetric roll over 1.5 s. Hold the final grounded pose indefinitely. No explosion, disappearance, rebound or reset. |

## 게임에서 확인할 기준

- 승강장과 관제탑의 추적 로봇을 모두 처리하면 관제탑에서 교전이 끝나고 안전하게 발을 디딘 순간을 저장한다. 저장 후 경비 로봇이 깨어나며 배치 지점에서 반경 3.5m 안에서 이동한다. 재시도와 이어하기는 보스가 기동하기 직전의 장비와 회로 상태를 복원한다.
- 직선 공격과 부채꼴 충격을 번갈아 사용한다. 충격 범위는 전방 70도, 거리 7m다. 예고선과 피해 판정은 같은 값을 사용한다.
- 전반에는 몸체가 피해의 절반을 받는다. 공격 직후 양옆으로 펼쳐지는 주황색 방열부는 피해를 전부 받는다. 한 번의 피해로 체력 절반을 건너뛸 수 없다.
- 과열이 끝나면 중앙 냉각기에 전력 두 칸을 넣는다. 개방 중에는 피해를 막는다. 덮개가 다 열린 뒤에만 후면 코어가 피해를 받는다. 충전 펄스는 기존 문 개방 전용 규칙을 유지한다.
- 체력 120 중 과열은 60에서 시작한다. 코어가 열린 동안 체력 30에 도달하면 초과 피해를 버리고 즉시 닫힌다. 마지막 30은 다시 열어야 깎을 수 있다. 각 구간은 기본 펄스 2회 또는 일반탄 3회 분량이다.
- 코어는 한 번에 최대 8초 열린다. 전력 회수 즉시 피해 허용이 끝난다. 시간이 끝나거나 체력 30에 도달해도 전력은 남으므로 한 칸을 회수했다 다시 넣어야 한다. 도중에 회수하면 남은 체력은 유지되고 노출 횟수만으로 다음 구간을 건너뛸 수 없다.
- 정지 동작이 끝나면 잔해를 남기고 최종 송전 잠금을 푼다. 성공 조건은 송전 장치에 전력 한 칸을 넣는 것이다.

# AGENTS.md — GRAVITO 작업 지침

이 문서는 이 저장소에서 작업하는 사람과 AI 에이전트가 지켜야 할 규칙이다.
원본 요구사항은 `gravity_puzzle_prompt_v2.md`이며, 충돌하면 원본 요구사항이 우선한다.

## 핵심 원칙

1. **물리와 시각화는 분리한다.**
   - 물리(`Scripts/Physics`)는 XY 평면(Z = 0)의 Rigidbody2D로만 동작한다.
   - 시각화(`Scripts/Visual`)는 물리 상태를 *읽기만* 한다. 물리 코드는 시각화 코드를 참조하지 않는다.
   - `VisualSettings.Enabled = false`로 시각화를 꺼도 게임 결과가 같아야 한다.
2. **표면 높이는 단 하나의 API로 얻는다.** `GravityFieldSurface.SampleHeight(Vector2)`.
   격자, 공, 그림자, 궤적, 예상 경로, 중력원 구체, 장애물 받침, 포털은 모두 이 함수를 쓴다.
   높이 → 월드 Z 변환은 `GravityFieldSurface.ToSurface()` 하나로 통일한다 (`z = -height`).
3. **화면 → 월드 변환은 카메라 Ray와 Z = 0 평면의 교차로 한다.** `ScreenToWorldPoint` 금지.
   `CameraRig.ScreenToPlane()`을 사용한다.
4. **수동 Inspector 설정 없이 실행 가능해야 한다.** 씬은 `GRAVITO > Bootstrap` 메뉴(또는 최초 로드 시 자동)로 생성한다.
   새 컴포넌트는 기본값만으로 동작하게 만든다.
5. **외부 유료 에셋 금지.** 비주얼은 Mesh / Material / Shader로 절차적으로 만든다. 셰이더는
   `Assets/GRAVITO/Resources/Shaders`에 두어 빌드에 포함되게 한다.
6. **매 프레임 GC Allocation 금지.** Update/LateUpdate/FixedUpdate 안에서 `new` 배열, LINQ, 문자열 결합을 피한다
   (UI 텍스트는 값이 바뀔 때만 갱신).

## 작업 방식

- Phase 단위로 커밋한다. 커밋 메시지는 `Phase N: 요약` 형식.
- 구현하지 않은 기능을 완료로 기록하지 않는다. `ROADMAP.md` 체크박스는 실제 상태만 반영한다.
- Unity Editor에서 검증하지 못한 항목은 `ROADMAP.md`의 "미검증" 표시를 유지한다.
- 과도한 설계보다 플레이 가능한 결과를 우선한다.

## 폴더 구조

```
Assets/GRAVITO/
  Scripts/Core       GameManager, StageManager, StageDefinition, StageLibrary, GravitoSceneBuilder
  Scripts/Physics    GravityMath, GravityManager, GravitySource, BallController, BallSpawner,
                     ObstacleController, GoalController
  Scripts/Visual     GravityFieldSurface, GravityFieldRenderer, BallVisual, TrajectoryRenderer,
                     TrajectoryPredictor, GravitySourceVisual, ObstacleVisual, GoalVisual,
                     BackgroundRenderer, BloomEffect, VisualLibrary, VisualSettings
  Scripts/Input      InputController
  Scripts/CameraRig  CameraRig
  Scripts/UI         UIController, UIFactory, SafeAreaFitter
  Editor             GravitoBootstrap (씬 생성, 빌드 설정)
  Resources/Shaders  절차적 셰이더
Tools/                Unity 밖 검증 도구 (stubcheck, stagesim, bench) — Unity 프로젝트에 포함되지 않음
```

## 검증 절차 (Unity 없이)

1. `Tools/stubcheck/check.sh` — 새 Unity API를 쓰면 `UnityStubs.cs`에 실제 Unity와 같은 시그니처로 추가한다.
2. 물리 상수나 스테이지 배치를 바꾸면 `Tools/stagesim`의 상수/레이아웃도 같이 바꾸고 풀이 가능성을 다시 확인한다.

## 좌표 규약

| 항목 | 규약 |
|---|---|
| 게임 평면 | 월드 XY, Z = 0 |
| 아래 방향 | -Y (화면 아래, 카메라에 가까운 쪽) |
| 높이 h | `SampleHeight` 반환값. 중력원 근처 h < 0 (깔때기), 반중력원 근처 h > 0 (언덕) |
| 시각 Z | `z = -h`. 깔때기는 +Z(카메라에서 멀어짐), 언덕은 -Z(카메라 쪽) |
| 카메라 | -Z 쪽, -Y 쪽에서 평면을 `tiltAngle`(기본 48°)로 내려다봄 |

## 레이어 사용

추가 레이어를 만들지 않기 위해 기본 레이어를 사용한다.

- Default(0): 장애물 — 예상 경로 CircleCast 대상
- TransparentFX(1): 목표 지점 트리거
- Ignore Raycast(2): 공 — 예상 경로 계산에서 제외

# AGENTS.md — GRAVITO 작업 지침

원래 요구사항은 `gravity_puzzle_prompt_v2.md`(v1), 현재 게임 설계는 `GAME_DESIGN.md`(v2: 우주 탐사선 발사 퍼즐).

## 핵심 원칙

1. **비행은 오직 `Gravito.Sim.FlightSim`으로 계산한다.** 예상 경로(TrajectoryPreview)와 실제 비행(MissionManager)은
   같은 `Launch/Step`을 같은 고정 스텝(h = 0.005 s, 틱당 4 스텝)으로 호출한다. 다른 곳에서 위치를 적분하지 않는다.
   이것이 깨지면 "보이는 경로 = 실제 결과"가 깨지고 퍼즐이 불공정해진다.
2. **Sim / Data 폴더는 순수 C#**: `UnityEngine.Vector2`(데이터 타입)와 `System.Math`만 쓴다. MonoBehaviour, Mathf, Time 금지.
   헤드리스 러너(`Tools/simtest`)가 같은 소스를 Mono로 컴파일한다.
3. **물리는 시각화·오디오를 참조하지 않는다.** 시각화와 오디오(`MissionAudio`)는 MissionManager의 상태와 이벤트만 읽는다.
   시각 상태는 `SpaceView`(보간된 시간·위치)에서 읽고, 표면 높이는 `GravityFieldSurface.SampleHeight / ToSurface`(z = −height) 하나로 통일.
4. **스테이지를 바꾸면 반드시 검증한다**: `Tools/simtest/run.sh verify` —
   학습 스테이지는 그 장의 도구 없이 풀리면 안 되고, 모든 기준 해답(`ReferenceSolutions.cs`)이 도킹해야 하며,
   기획 규칙 검사(`run.sh rules`)가 통과해야 한다: 정답 폭(1a 조작 단위 × 2, 학습 스테이지 1b 좁은 입력 ≤ 2),
   예상 경로 ≥ ★3 해 비행 + 0.5초, 의도 사건(`StageDefinition.intents`), 별 조건 해의 폭, 하드에 시도 횟수 조건 금지.
   규칙의 근거는 `GAME_DESIGN.md`의 기획 규칙 절과 Docs 「GRAVITO 스테이지 기획 규칙」.
   힌트·브리핑 문장은 의도 사건으로 확인된 내용만 쓴다. 성공률은 `run.sh search <id> 20000 1`로 다시 재고 `GAME_DESIGN.md` 표를 갱신한다.
5. 수동 Inspector 설정 없이 실행 가능해야 한다. 씬은 `GravitoBootstrap`(버전 상수 `Version`)이 생성하며,
   씬 구조를 바꾸면 `Version`을 올린다. 생성 씬은 git에 넣지 않는다.
6. 외부 유료 에셋 금지(원래 요구사항). 비주얼은 전부 절차적 Mesh/Shader이고, 셰이더는 `Resources/Shaders`, 소리는 `Resources/Audio`에 둔다.
   새 에셋을 넣으면 출처를 ROADMAP에 적는다.
7. 매 프레임 GC 할당 금지(UI 문자열은 값이 바뀔 때만).
8. HUD는 FUI 스타일이다. 패널·버튼·아이콘은 스프라이트 대신 `FuiShapes.cs`(FuiFrame, FuiGlyph, FuiBar, FuiRuler)로 그린다.
   필드 값을 바꾼 뒤에는 `Set(...)`이나 `SetVerticesDirty()`로 메시를 다시 만들게 한다. 새 Unity UI API를 쓰면 `Tools/stubcheck/UnityStubs.cs`에 스텁을 더한다.
   새 `Graphic` 하위 클래스에는 반드시 `[RequireComponent(typeof(CanvasRenderer))]`를 붙인다(기본 Graphic은 요구하지 않고,
   에디터에서는 빠진 CanvasRenderer를 자동으로 붙이지 못해 GraphicRaycaster가 매 프레임 예외를 낸다 — stubcheck로는 못 잡는다).

## 폴더

```
Assets/GRAVITO/
  Scripts/Sim        FlightSim, SimWorld, SimTypes (BodyDef, BodyMotion, FlightPlan, FlightState …)
  Scripts/Data       StageDefinition, StageLibrary, MissionRules
  Scripts/Core       MissionManager, Progress, GravitoSceneBuilder, DevPlayCommands
  Scripts/Input      MissionInput
  Scripts/Visual     SpaceView, SpaceVisuals, TrajectoryPreview, GravityFieldSurface/Renderer, BloomEffect,
                     BackgroundRenderer, VisualLibrary, VisualSettings, DebugTools
  Scripts/UI         MissionHUD, FuiShapes, UIFactory, SafeAreaFitter
  Scripts/Audio      MissionAudio (씬 로드 후 MissionManager에 스스로 부착)
  Scripts/CameraRig  CameraRig (스테이지 내용 범위 프레이밍, 화면 → Z=0 평면 Raycast)
  Resources/Shaders  커스텀 Unlit 셰이더 (Built-in RP)
  Resources/Audio    배경음악·효과음 wav
  Editor             GravitoBootstrap, DevHarness/ (별도 asmdef — 게임 코드가 깨져도 로그를 남김)
Tools/simtest        헤드리스 테스트·스테이지 검증·기획 규칙 검사·탐색 (run.sh tests | verify | rules | search | path)
Tools/stubcheck      Unity API 스텁 타입 검사 (새 Unity API를 쓰면 UnityStubs.cs에 추가)
Tools/bench          격자 변형 마이크로 벤치
Recordings/          Unity Recorder 출력 (git 제외)
```

## Unity에서 자동 검증하기 (에디터가 열려 있을 때)

1. 파일을 바꾼 뒤 `Temp/gravito_cmd.txt`에 `refresh` → `Logs/gravito_compile.log`에서 에러 확인.
2. `play` → `tick 900`(에디터가 포커스가 없어도 프레임을 진행) → `Temp/gravito_play.txt`에 플레이 명령
   (`stage 3` / `start` / `window 5.784` / `aim 335.76 0.877` / `launch`) → `Logs/gravito_play.log`의 RESULT 확인.
3. `shot Temp/shots/x.png [w h]`로 카메라+UI 캡처(포커스 불필요). 런타임 오류는 `Logs/gravito_console.log`.
4. 끝나면 `tick 0`, `stop`.
5. **별 기록(PlayerPrefs)은 사람이 플레이한 기록일 수 있다.** 자동 플레이는 별을 채우고, `GRAVITO/Reset Progress`는 전부 지운다.
   `Logs/gravito_play.log`에 사람이 플레이한 RESULT가 있으면 자동 플레이·초기화 전에 사용자에게 확인한다.

## 작업 방식

- 커밋은 기능 단위로 나누고 메시지는 한국어 요약.
- 구현·검증하지 않은 것을 완료로 쓰지 않는다. Unity에서 확인한 것과 헤드리스로만 확인한 것을 구분해 기록한다(ROADMAP).
- 다른 사람이나 도구가 바꾼 파일을 덮어쓰지 않는다. 동기화 전에 PC 쪽 변경(시각·내용)을 먼저 확인한다.

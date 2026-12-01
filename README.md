# GRAVITO — 중력 탐사선 퍼즐 (PoC v2)

탐사선을 발사해 행성과 별의 중력으로 경로를 휘게 만들어 정거장에 도킹시키는 Unity 모바일 물리 퍼즐.
각 챕터의 첫 스테이지가 물리 개념 하나(관성 → 중력 → 궤도 → 스윙바이 → 오베르트 효과)를 가르치고,
챕터 5에서 조합된 하드 스테이지로 끝난다. 화면은 원근 카메라로 내려다본 **휘어진 시공간 격자** 위에서 진행되고,
HUD는 패널·버튼·아이콘을 모두 코드로 그린 FUI 스타일이다.

설계 의도·기획 규칙·스테이지별 수치는 `GAME_DESIGN.md`, 진행 상황과 미검증 항목은 `ROADMAP.md`, 작업 규칙은 `AGENTS.md`.

## 요구 환경

- Unity **6000.3.11f1**(Unity 6.3)에서 컴파일·플레이 확인. Built-in Render Pipeline.
  게임 코드는 uGUI와 내장 모듈만 쓴다(manifest의 Unity Recorder는 플레이 영상 녹화용).
- 입력: 기존 Input Manager. Active Input Handling이 New 전용이면 부트스트랩이 Both로 바꾸고 재시작을 요청한다.
- 모든 비주얼은 절차적 Mesh/Shader(행성, 소행성, 별, 웜홀, 정거장, 블룸, 배경). 소리는 `Resources/Audio`의 wav 10개.

## 실행

1. Unity Hub에서 이 폴더를 연다. 첫 컴파일 후 **부트스트랩 v2**가 자동으로
   `Assets/GRAVITO/Scenes/Game.unity`(캠페인)와 `SandboxScene.unity`(실험실)를 만들고 Game을 연다.
   수동 실행: 메뉴 **GRAVITO > Bootstrap (Create All Scenes)**.
2. Game 뷰를 세로(예: 1080x1920)로 두고 ▶ Play. 가로 창에서도 UI는 가운데 열로 정리된다.
3. 별 기록 초기화: **GRAVITO > Reset Progress (stars)**.

## 조작

| 동작 | 방법 |
|---|---|
| 조준 | 화면을 눌러 끌기 — 발사대에서 가리키는 방향, 멀수록 세게 (점선 원 = 최대 세기) |
| 미세 조정 | `<` `>` 각도 0.5°, `-` `+` 세기 1%. **FINE**을 켜면 0.1° / 0.2% (PC: 방향키, Shift = FINE과 같은 단위) |
| WINDOW | (4장 이후) 발사 시점 슬라이더와 `<` `>` 0.1초(FINE 0.02초) — 공전 중인 천체 위치를 고른다 (PC: `,` `.`, Shift) |
| ANCHOR | (2장) 빈 곳을 눌러 질량을 놓고 끌어 옮긴다 |
| BURN | (3장) 예상 경로 위를 눌러 분사 노드를 놓고, 노드를 경로를 따라 끌어 분사 시점을 바꾼다 |
| LAUNCH / RESET / REMOVE | 발사 / 조준·도구 초기화 / 선택한 앵커 또는 분사 노드 제거 |
| 비행 중 | `x1/x2.5` 빨리 감기, `ABORT` 중단 (PC: `F`, `Esc`) |
| 메뉴 | 왼쪽 위 ≡ : 미션 선택, `?` : 브리핑 다시 보기 |

예상 경로 색: 청록 = 관성 비행, 주황 = 분사 이후, 흐린 선 = 분사가 없었다면 갔을 길, 흰 선 = 직전 비행.
끝 표시: 초록 고리 = 도킹 예상, 금색 고리 = 과속 예상, 빨간 X = 충돌 예상. 비콘이 맥동하면 이번 경로로 수집 예정.

## 스테이지

| 스테이지 | 개념 | 도구 | 예상 경로 |
|---|---|---|---|
| 1-1 FIRST LIGHT | 관성 | 발사 | 12s |
| 2-1 GRAVITY ANCHOR | 중력(역제곱) | 앵커 1 | 13s |
| 3-1 FIRST ORBIT | 궤도와 탈출 | 분사 +1.1 | 14s |
| 4-1 SLINGSHOT | 스윙바이 | WINDOW | 8s |
| 5-1 DEEP BURN | 오베르트 효과 | 분사 +0.35 | 14.5s (비행 제한 14s) |
| 5-H1 GRAND TOUR (하드) | 스윙바이 + 분사 | WINDOW, 분사 +0.7 | 4.5s |
| 5-H2 BINARY (하드) | 쌍성 + 웜홀, 도킹 ≤ 1.6 | WINDOW, 앵커 1 | 12.5s (비행 제한 12s) |
| LAB SANDBOX | 자유 실험 | PULL/PUSH 질량 8개, 세기 | 15s |

예상 경로는 모든 스테이지에서 ★3 정답 비행과 그 결과까지 보인다(기획 규칙 2).

## 구조

```
Scripts/Sim    순수 C# 결정론 시뮬레이터 (FlightSim, SimWorld) — 예상 경로와 실제 비행이 같은 코드
Scripts/Data   StageDefinition, StageLibrary, MissionRules(별) — 헤드리스로도 컴파일됨
Scripts/Core   MissionManager(상태·도구·비행), Progress, GravitoSceneBuilder, DevPlayCommands
Scripts/Input  MissionInput (조준·앵커·분사 노드, 화면 → Z=0 평면 Raycast)
Scripts/Visual SpaceView(보간된 시각 상태), SpaceVisuals(천체·비콘·정거장·웜홀·발사대·탐사선),
               TrajectoryPreview, GravityFieldSurface/Renderer(휘는 격자), Bloom, Background
Scripts/UI     MissionHUD(FUI HUD), FuiShapes(코드로 그리는 패널·아이콘·눈금), UIFactory, SafeAreaFitter
Scripts/Audio  MissionAudio (배경음악·효과음 — 씬 로드 후 MissionManager에 스스로 붙어 미션 이벤트만 듣는다)
Editor         GravitoBootstrap(씬 생성), DevHarness(검증용 원격 명령·로그, 별도 어셈블리)
```

물리(Sim/Core)는 시각화·오디오를 참조하지 않는다. `V` 키로 시각화를 꺼도 비행 결과는 같다.

## Unity 밖 / 자동 검증 도구

| 도구 | 용도 |
|---|---|
| `Tools/simtest/run.sh tests` | 시뮬레이터 단위 테스트 16개 (궤도 유지, 에너지 보존, 스윙바이 가감속, 결정론, 분사, 웜홀, 도킹) |
| `Tools/simtest/run.sh verify` | 전 스테이지: 학습 스테이지가 그 장의 도구 없이 풀리지 않는지, 기준 해답이 도킹하는지(별 수 포함), 기획 규칙 검사 |
| `Tools/simtest/run.sh rules [id\|all] [n]` | 기획 규칙만 검사: 정답 폭(1a 조작 단위, 1b 좁은 입력 수), 예상 경로 ≥ 정답 비행 + 0.5초, 의도 사건, 별 조건 해의 폭 |
| `Tools/simtest/run.sh search <id> [n] [seed]` | 모든 조작값 무작위 탐색 → 성공률과 정답 목록 (기본 20000개, seed 1) |
| `Tools/stubcheck/check.sh` | Unity API 스텁으로 전체 C# 타입 검사 |
| `Editor/DevHarness` | `Temp/gravito_cmd.txt`(refresh/play/stop/shot/tick/bootstrap…)로 에디터 원격 조작, 컴파일·콘솔 로그를 `Logs/gravito_*.log`로 기록. 끄려면 `Temp/gravito_harness_off` 생성 |
| `DevPlayCommands` | 플레이 중 `Temp/gravito_play.txt`(stage/aim/window/anchor/burn/launch…)로 스크립트 플레이, 결과를 `Logs/gravito_play.log`에 기록 (에디터 전용) |

Windows PowerShell 5.1 이상에서는 Unity에 포함된 Mono를 사용해 같은 시뮬레이터를 실행할 수 있다.
별도의 Mono 설치는 필요하지 않으며, Unity Hub의 기본 설치 경로에서 프로젝트 버전의 에디터를 찾는다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/simtest/run.ps1 tests
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/simtest/run.ps1 verify
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/simtest/run.ps1 rules
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/simtest/run.ps1 search 1-1 20000 1
```

Unity를 다른 위치에 설치했다면 실행 전에 `$env:GRAVITO_UNITY_EDITOR`에 해당 버전의 `Editor` 폴더 경로를 지정한다.

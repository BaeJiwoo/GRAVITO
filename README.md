# GRAVITO — 중력장 3D 모바일 퍼즐 (PoC)

공을 떨어뜨리고 중력원(끌어당김)·반중력원(밀어냄)을 배치해 공의 경로를 휘게 만드는 Unity 물리 퍼즐 PoC.
물리는 XY 평면의 2D(Rigidbody2D)로 계산하고, 화면에는 원근 카메라로 내려다본 **3D로 휘어지는 격자 중력장**을 그린다.

## 요구 환경

- Unity **6 (6000.0 LTS)** 기준으로 작성. 2022.3 LTS에서도 동작하도록 API 분기(`UNITY_6000_0_OR_NEWER`)를 넣었다.
- Built-in Render Pipeline (추가 패키지 없음). Bloom은 자체 구현(`BloomEffect`, `OnRenderImage`).
- 입력: 기존 Input Manager(`UnityEngine.Input`). Input System 패키지는 사용하지 않는다.
  Player Settings → Active Input Handling이 "Input System Package (New)"이면 부트스트랩이 "Both"로 바꾸고
  에디터 재시작을 요청한다.
- 외부 에셋 없음. 모든 비주얼은 절차적 Mesh/Shader.

## 실행 방법

1. Unity Hub → **Add project from disk** → 이 폴더(`GRAVITO`) 선택 → Unity 6000.0.x로 연다.
   (다른 버전이 설치돼 있으면 Hub가 버전 선택을 묻는다. 6000.0 이상을 권장.)
2. 첫 컴파일이 끝나면 `GravitoBootstrap`이 자동으로 씬 4개를 만들고 `SandboxScene`을 연다.
   자동 실행이 안 되면 메뉴 **GRAVITO > Bootstrap (Create All Scenes)** 를 누른다.
3. ▶ Play. Game 뷰 해상도를 **1080x1920 (Portrait)** 등 세로 비율로 맞춘다.

씬 위치: `Assets/GRAVITO/Scenes/` — `SandboxScene`, `Stage01`, `Stage02`, `Stage03` (Build Settings에 자동 등록).

## 조작

| 모드 | 터치 / 클릭 | 드래그 |
|---|---|---|
| DROP | 공 생성 (스테이지에서는 상단 Drop Zone 안으로 보정) | – |
| GRAVITY | 빈 곳: 중력원 생성 | 중력원 이동 |
| ANTI | 빈 곳: 반중력원 생성 | 반중력원 이동 |

- 어떤 모드든 기존 중력원/반중력원을 누르면 **선택 + 드래그**가 된다. 선택된 중력원은 점선 영향 반경과 라벨이 표시된다.
- 하단 슬라이더: 선택된 중력원의 세기 (선택이 없으면 다음에 만들 중력원의 기본 세기).
- START: 시뮬레이션 시작/재개 · ❚❚ (상단): 일시정지 · RESET: 공·점수 초기화 (배치한 중력원은 유지) · REMOVE: 선택한 중력원 제거.
- PC 단축키: `1/2/3` 모드, `Space` 시작/일시정지, `R` 초기화, `Delete` 제거, `V` 시각화 On/Off (물리 결과 불변 확인용).
- 검증용: `F` 성능 오버레이(FPS·격자 변형 ms·정점 수), `B` 공 20개 동시 투하, `[` `]` 격자 해상도 변경.
- 상단 스테이지 이름을 누르면 다음 씬으로 넘어간다(Build Settings 순서, 테스트용).
- 잠긴(스테이지 기본) 중력원은 이동·삭제·세기 변경 불가.

## 구조 요약

```
입력(InputController) ──► GameManager / StageManager ──► 물리(GravityManager, BallController …)
                                                        │ (읽기 전용)
                                                        ▼
                                    GravityFieldSurface.SampleHeight(xy)
                                                        │
          격자 Mesh · 공 시각/그림자 · 궤적 · 예상 경로 · 중력원 구체 · 장애물 받침 · 포털
```

- 중력 가속도: `a = g_base + Σ sign·S·dir / (d² + ε²)^(p/2) · edgeFade(d/range)` (FixedUpdate, 최대 가속도/속도 제한)
- 표면 높이: `h(p) = −Σ sign·A·k / (1 + d²/σ²)^n`, `k = √(S/S_ref)`, `σ = σ_base·k` (+ 공 아래 작은 오목, 성능을 위한 원거리 부드러운 컷오프)

## 스테이지

| 씬 | 목표 | 공 | 배치 가능 | 특징 |
|---|---|---|---|---|
| SandboxScene | – | 무제한 | 무제한 | 어디든 드롭, 중력원·반중력원 1개씩 미리 배치 |
| Stage01 SINGLE WELL | 3 | 5 | 중력원 1 | 벽 끝을 돌아 우하단 포털로 |
| Stage02 TWIN WELLS | 3 | 6 | 중력원 2 | 두 벽 사이 슬라럼 |
| Stage03 PUSH & PULL | 3 | 6 | 중력/반중력 2 | 포털 앞을 막는 잠긴 반중력 언덕 |

## Unity 밖 검증 도구

- `Tools/stubcheck/check.sh` — Unity API 시그니처 스텁에 대해 모든 C#을 Mono `mcs`로 타입 검사.
- `Tools/stagesim/` — 볼 물리의 파이썬 포트. 스테이지가 중력원 없이 실패하고 배치로 풀리는지 확인.
- `Tools/bench/GridDeformBench.cs` — 격자 변형 루프 마이크로 벤치(`mcs -optimize+ GridDeformBench.cs && mono GridDeformBench.exe`).

자세한 규칙은 `AGENTS.md`, 진행 상황과 **미검증 항목**은 `ROADMAP.md` 참고.

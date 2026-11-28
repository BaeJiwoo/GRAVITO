# ROADMAP

상태 표기: `[x]` 코드 작성 완료 · `[ ]` 미구현 · **(미검증)** = Unity Editor/실기기에서 실행 확인 전

> 이 코드는 Unity를 실행할 수 없는 환경에서 작성되었다. 컴파일은 Unity API 시그니처 스텁에 대한
> Mono `mcs` 타입 검사(`Tools/stubcheck/check.sh`)로만 확인했다. **Unity에서 열어 컴파일·실행한 적은 없다.**
> 셰이더(HLSL/CG)는 컴파일 검사를 하지 못했다.

## Phase 0. 문서
- [x] AGENTS.md / README.md / ROADMAP.md

## Phase 1. 기본 물리 시스템 — (미검증)
- [x] 프로젝트 구조: `Packages/manifest.json`(uGUI, 모듈), `ProjectVersion.txt`(6000.0.23f1), `Assets/GRAVITO/*`
- [x] `CameraRig`: 원근, 기울기/FOV/주시점 Inspector, HUD 영역과 화면 비율에 맞춘 자동 거리·주시점 보정
- [x] 화면 → Z=0 평면 Raycast (`CameraRig.ScreenToPlane`, ScreenToWorldPoint 미사용)
- [x] 공 생성·낙하: Rigidbody2D gravityScale 0, FixedUpdate 커스텀 중력, 최대 속도, 수명, 영역 이탈 제거
- [x] 중력원 / 반중력원(동일 컴포넌트, 부호만 다름), 다중 중력원 벡터 합산, 역제곱 + softening, 최대 가속도
- [x] 장애물(PolygonCollider2D), 목표 트리거, 점수·공 예산·클리어/실패

## Phase 2. 3D 중력장 시각화 — (미검증)
- [x] `GravityFieldSurface.SampleHeight` (요구 수식, 계수 Inspector) + `ToSurface` / `Normal` / `SurfaceRotation`
- [x] 플레이 영역보다 넓은 절차적 격자 Mesh, CPU 실시간 변형
- [x] 다중 변형 합성, 공 아래 국소 오목
- [x] 공 시각 구체·그림자 표면 추종 (물리 Transform은 Z=0 유지)
- [x] 격자 셰이더: 평면 좌표 기반 AA 격자선, 거리 페이드, 메시 가장자리 페이드, 변형부 밝기 증가, 언덕은 보라색

## Phase 3. 플레이어 조작 — (미검증)
- [x] 마우스·터치 통합, UI 위 입력 차단
- [x] Drop / Gravity / Anti 모드, 기존 중력원 선택·드래그 이동
- [x] 세기 슬라이더(선택 대상 또는 신규 기본값), 시작·일시정지·초기화·제거, PC 단축키

## Phase 4. 비주얼 개선 — (미검증)
- [x] Emission(HDR 셰이더) + 자체 Bloom(Built-in `OnRenderImage`)
- [x] 표면을 따라가는 궤적(TrailRenderer, 꼬리 페이드)
- [x] 표면을 따라가는 예상 경로(동일 물리 수식, 장애물/목표에서 종료, 스크롤 점선)
- [x] 중력원 구체(깔때기 바닥/언덕 꼭대기), 표면 Glow, 후광, 선택 시 영향 반경 점선 + 라벨(이름·세기·반경)
- [x] 장애물 반투명 다각형 기둥 + 윗면 테두리 발광
- [x] 목표 포털(동심원 링 + 빛기둥, 득점 플래시)
- [x] 모바일 HUD(Safe Area, 터치 대상 ≥ 120 ref px ≈ 44dp 이상), 결과/일시정지 오버레이
- [x] 배경(짙은 남색 그라데이션 + 성운 + 별)

## Phase 5. 콘텐츠 PoC — (미검증)
- [x] SandboxScene: 제한 없음, 어디든 드롭, 시작 시 중력원·반중력원 1개씩
- [x] Stage01 SINGLE WELL: 중력원 1개로 벽 끝을 돌아가게
- [x] Stage02 TWIN WELLS: 중력원 2개로 슬라럼
- [x] Stage03 PUSH & PULL: 잠긴 반중력원 + 중력/반중력 2개
- [x] Editor Bootstrap: 최초 로드 시 씬 자동 생성·Build Settings 등록·세로 화면, `GRAVITO` 메뉴
- [x] 스테이지 풀이 가능성: `Tools/stagesim`(파이썬 물리 포트)로 확인 — 중력원 없이는 전부 실패,
      Stage01 단일 배치의 약 14%, Stage02 2개 배치의 약 21%(1개로도 약 9%), Stage03 수 % 에서 성공.
      Box2D와 충돌 처리가 달라 실제 난이도는 Unity에서 재조정 필요.

## Phase 6. 최적화 및 검증
- [x] 격자 전용 창(window) 샘플러 + 높이 LUT: `SampleHeight`와 같은 표 사용(결과 일치)
- [x] 변형 루프 벤치(서버 CPU, Mono JIT, 정점 20,165·항 26개): 2.6 ms → 0.93 ms (`Tools/bench`)
- [x] DebugTools: 성능 오버레이(F), 공 20개 스트레스(B), 격자 해상도 전환([ ]), 시각화 토글(V)
- [x] 프레임 루프 GC 점검(코드 검토): 물리·변형·비주얼 갱신은 할당 없음, UI 문자열은 값 변경 시에만
- [ ] **모바일 실기기 60fps 측정** — 미실시 (Android 빌드 필요)
- [ ] **해상도별 Mesh 변형 실측** — 도구만 준비(DebugTools), 측정 미실시
- [ ] **Unity Profiler GC Alloc 확인** — 미실시
- [ ] **화면 비율(9:16 / 9:19.5 / 9:20) 카메라 보정 육안 검증** — 미실시
- [ ] Vertex Shader 변형 방식 — 미구현 (CPU 방식이 목표 성능을 못 맞출 때 진행)

## 알려진 제약 / 다음 작업
- 예상 경로는 공끼리 충돌과 장애물 반사를 예측하지 않는다(첫 접촉에서 끝).
- 중력원 영향 반경은 UI로 바꿀 수 없다(Inspector의 GravityManager.defaultRange 또는 GravitySource.range).
- 컨셉 이미지는 이 작업에 첨부되지 않아 md의 아트 설명만으로 비주얼을 구성했다.
- URP를 쓰려면 BloomEffect 대신 URP Volume Bloom을 써야 한다(셰이더는 태그 없는 Unlit 패스라 URP에서도 그려진다).

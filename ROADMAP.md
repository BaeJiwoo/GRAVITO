# ROADMAP

상태 표기: `[x]` 코드 작성 완료 · `[ ]` 미구현 · **(미검증)** Unity Editor에서 실행 확인 전

## Phase 0. 문서
- [ ] AGENTS.md / README.md / ROADMAP.md

## Phase 1. 기본 물리 시스템
- [ ] Unity 프로젝트 구조 (Packages/manifest.json, ProjectVersion)
- [ ] 원근 카메라 리그 + 화면 → 평면 Raycast
- [ ] 공 생성 및 낙하 (커스텀 중력, Rigidbody2D gravityScale 0)
- [ ] 중력원 / 반중력원 / 다중 중력원 벡터 합산
- [ ] 장애물(PolygonCollider2D), 목표 지점 판정

## Phase 2. 3D 중력장 시각화
- [ ] GravityFieldSurface.SampleHeight
- [ ] 절차적 격자 Mesh (플레이 영역보다 넓게), CPU 실시간 변형
- [ ] 다중 변형 합성, 공 국소 변형
- [ ] 공 시각 위치/그림자 표면 추종
- [ ] 격자 셰이더 (거리 페이드, 변형부 강조)

## Phase 3. 플레이어 조작
- [ ] Drop / Gravity / Anti 모드, 드래그 이동, 세기 슬라이더, 초기화

## Phase 4. 비주얼 개선
- [ ] Emission / Bloom, 궤적, 예상 경로, 중력원 Glow + 선택 반경/라벨, 장애물 기둥, 포털, HUD

## Phase 5. 콘텐츠 PoC
- [ ] SandboxScene, Stage01, Stage02, Stage03

## Phase 6. 최적화 및 검증
- [ ] (진행 후 갱신)

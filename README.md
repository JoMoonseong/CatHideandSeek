# 🐈 고양이 숨바꼭질 (CatHideAndSeek)

> 낮에는 고양이 '보리'와 숨바꼭질하는 힐링 일상, 밤에는 같은 집이 낯설어지는 1인칭 3D 심리공포 게임

| 항목 | 내용 |
|---|---|
| 개발 기간 | 2026.11 ~ 2026.12 |
| 개발 환경 | Unity 6 (6000.6) URP · C# · Visual Studio |
| 플랫폼 | Android 모바일 · 1인칭 3D |
| 개발 인원 | 1명 (기획 · 스토리 · 개발 100%) |

## 🎬 플레이 영상

- 하이라이트 (1분 13초): https://youtu.be/2SAE2ZaR8yM
- 전체 플레이 (3분 55초): https://youtu.be/cOr3LRr8z2M

## 🎮 게임 흐름

1. **☀️ 낮** — 퀘스트 UI(우유 마시기 등)를 따라 진행하고, 숨어 있는 보리를 3번 찾기
2. **🧺 저녁** — 베란다 빨래 걷기(복선) → 피곤해진 주인공이 잠듦
3. **🌙 밤** — 보리 울음에 깨어나는 컷신 → 낮과 같은 규칙의 숨바꼭질, 그러나 집이 조금씩 이상해짐
4. **🔚 엔딩** — 함께 놀던 것이 사실 보리가 아니었다는 반전

## 🧩 핵심 코드

| 기능 | 스크립트 |
|---|---|
| 숨바꼭질 진행 (숨는 장소 선택, 찾은 횟수, 밤 숨바꼭질) | [CatHideandSeek.cs](Assets/Scripts/CatHideandSeek.cs) |
| 고양이 이동 · 숨기 · 도망 (NavMeshAgent) | [CatMovement.cs](Assets/Scripts/CatMovement.cs), [HideSpotPoints.cs](Assets/Scripts/HideSpotPoints.cs) |
| 낮 → 밤 전환 | [DayTonightManager.cs](Assets/Scripts/DayTonightManager.cs), [SleepSequence.cs](Assets/Scripts/SleepSequence.cs) |
| 퀘스트(목표) UI | [QuestManager.cs](Assets/Scripts/QuestManager.cs) |
| 상황에 따라 문구가 바뀌는 단일 상호작용 버튼 | [InteractionManager.cs](Assets/Scripts/InteractionManager.cs) |
| 밤 이벤트 연출 (조명, 고양이 반응) | [NightSequence.cs](Assets/Scripts/NightSequence.cs), [NightAnomaly.cs](Assets/Scripts/NightAnomaly.cs) |
| 창밖을 스치는 형체 (시야 · 가림 판정) | [WindowPasser.cs](Assets/Scripts/WindowPasser.cs) |
| 엔딩 점프스케어 | [NightEnding.cs](Assets/Scripts/NightEnding.cs) |

## 🛠 문제 해결 — 엔딩 점프스케어가 실행되지 않는 문제

- **문제**: 엔딩에서 뒤를 돌아봐도 점프스케어가 실행되지 않음
- **분석**: 로그로 좌표를 확인해 보니 고양이는 의도대로 플레이어 1.2m 뒤 바닥에 있었음. 하지만 눈높이 1.6m에서 1.2m 앞 바닥은 시선보다 약 53° 아래라, 세로 시야각 60° 카메라의 화면 밖이었음 → 화면 안(Viewport) 판정이 항상 실패
- **해결**: 카메라 정면과 고양이 방향 벡터에서 y축을 뺀 뒤, 두 수평 벡터의 각도(`Vector3.Angle`)로 "몸을 돌렸는지"를 판정 → [`NightEnding.IsFacing()`](Assets/Scripts/NightEnding.cs)

## 🤖 AI 활용

ChatGPT · Claude를 개발 파트너로 활용해 1인 개발을 완성했습니다.
기존에 동작하는 코드는 지키면서 **원인 분석 → 최소 변경 → Inspector 연결 → 테스트** 순서로 수정했습니다.

## 📦 사용 에셋

유료 에셋은 라이선스상 저장소에 포함하지 않았습니다. 프로젝트를 열려면 아래 에셋이 필요합니다.

- 고양이 모델: Stylized Cat 1 (HODAART, Unity Asset Store)
- 집 · 가구: Clean & Cozy Modular Home Pack (maryssoul24, Unity Asset Store)
- 베란다 모델링: ChatGPT로 제작 / 유령 얼굴: Claude로 제작

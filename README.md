# Merge Defence

> **주사위를 합쳐 ★스킬을 터뜨리고, 명당(★) 재배치로 판을 뒤집는 2D 캐주얼 머지 디펜스**

[![Unity](https://img.shields.io/badge/Unity-6000.7.0f1_(URP_2D)-000000?logo=unity)](https://unity.com/)
[![Language](https://img.shields.io/badge/Localization-KR_%7C_EN-2989C4)](#주요-기능)
[![Tests](https://img.shields.io/badge/EditMode_QA-700_Matches_%7C_9%2F9_KPI_PASS-23A455)](#자동화-밸런스-qa--설계-하이라이트)
[![Release](https://img.shields.io/badge/Release-v1.0.0_(WebGL_%2B_APK)-E5A938)](https://github.com/WackyGameStudio/MergeDefence/releases/tag/v1.0.0)
[![itch.io](https://img.shields.io/badge/Play_on-itch.io-FA5C5C?logo=itch.io&logoColor=white)](https://parkgeunyeong.itch.io/merge-defence)

| 바로 실행 & 다운로드 | 링크 |
|---|---|
| 🎮 **itch.io에서 바로 플레이 (HTML5 + APK)** | **[https://parkgeunyeong.itch.io/merge-defence](https://parkgeunyeong.itch.io/merge-defence)** |
| 🌐 **GitHub Pages 웹 플레이 (WebGL)** | **[https://wackygamestudio.github.io/MergeDefence/](https://wackygamestudio.github.io/MergeDefence/)** |
| 📱 **Android APK · WebGL ZIP 다운로드 (v1.0.0)** | **[GitHub Releases v1.0.0](https://github.com/WackyGameStudio/MergeDefence/releases/tag/v1.0.0)** |
| 🎬 **게임플레이 하이라이트 영상 (`1280×720` MP4)** | **[MergeDefence-v1.0.0-Gameplay.mp4](https://github.com/WackyGameStudio/MergeDefence/releases/download/v1.0.0/MergeDefence-v1.0.0-Gameplay.mp4)** |

---

## 게임플레이 하이라이트 (GIF)

<table>
  <tr>
    <td align="center" width="50%">
      <strong>1초 꾹 누르기 연속 소환 + 최대 3쌍 자석 병렬 자동 합성</strong><br/>
      <img src="docs/media/gif_summon_automerge.gif" alt="1초 홀드 연속 소환 및 자석 병렬 자동 합성" width="100%"/>
    </td>
    <td align="center" width="50%">
      <strong>ZOMG / BFB 보스전 · ★3/★5/★7 액티브 스킬 & 취약 디버프</strong><br/>
      <img src="docs/media/gif_combat_skills.gif" alt="ZOMG 보스전 및 스킬 전투" width="100%"/>
    </td>
  </tr>
</table>

---

## 스크린샷 갤러리

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/media/01_lobby_leaderboard.png" alt="로비 및 실시간 리더보드" width="100%"/><br/>
      <sub><strong>로비 · 실시간 Google Sheets 리더보드</strong> (Top 3 고정 & 요약 뷰)</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/media/02_help_guide.png" alt="Merge Defence 도움말" width="100%"/><br/>
      <sub><strong>통합 게임 가이드</strong> (한/영 실시간 전환 & 주사위 5종 스킬 일람)</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/media/03_tooltip_inspector.png" alt="타워 툴팁과 인스펙터" width="100%"/><br/>
      <sub><strong>★7 타워 인스펙터 & 툴팁</strong> (공격 대상 선두·최강·근접 & ★3/★5/★7 쿨다운)</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/media/04_combat_boss.png" alt="ZOMG 타이탄 보스 전투" width="100%"/><br/>
      <sub><strong>ZOMG 타이탄 보스전</strong> (빙결·취약·명당 버프·10단계 강화 카드)</sub>
    </td>
  </tr>
</table>

---

## 핵심 게임플레이 & 시스템

**Merge Defence**는 **블룬즈 TD 스타일의 S자 스위치백 그리드 디펜스**와 **랜덤 다이스의 확률 소환·드래그 합성·조커 복제**, 그리고 **웨이브 간 전략적 재배치(정비 페이즈)**를 결합한 2D 캐주얼 머지 타워 디펜스입니다.

### 1. 2-페이즈 코어 루프
- **전투 페이즈 (`GamePhase.Combat`)**: 보드 배치가 잠기며 소환된 주사위 타워들이 자동으로 공격과 `★3 / ★5 / ★7` 스킬을 발동합니다. 전투 중에도 `SP`로 타워 소환·강화·3성 미만 자동 합성을 수행할 수 있습니다.
- **정비 페이즈 (`GamePhase.Prep`)**: 웨이브를 클리어하면 **무료 자리 이동 `2`회**가 충전됩니다.
  - **황금 ★명당 (`PrimeSlot`)**: 시작 시 1칸이 주어지며 매 10웨이브마다 무작위 위치에 1칸씩 추가됩니다. 명당 위 타워는 **공격력 +15%, 공격속도 +15%, 사거리 +10%** 버프를 받습니다.
  - **명당 셔플 (`PRIME ROLL`)**: `SP`를 사용해 명당 슬롯 위치를 재추첨할 수 있습니다(웨이브 2부터 해금).

### 2. 쾌적한 조작 & 머지 UX
- **1초 꾹 누르기 연속 소환**: `타워 소환` 버튼을 `1.0초` 동안 누르고 있으면 좌→우 회색 게이지가 차오른 뒤 **`0.1초` 간격으로 연속 소환**됩니다(단발 탭은 1회 소환).
- **최대 3쌍 병렬 자석 자동 합성 (`★1–2`)**: `자동 합성` 버튼을 누르면 `★3` 미만 동일 타워 쌍이 가장 가까운 짝부터 **최대 `3`쌍씩 병렬로 자석처럼 빨려 들어가며 합쳐진 뒤**, 방금 생긴 `★2→★3` 연쇄 쌍까지 다음 배치로 이어집니다.
- **조커 복제 & 타겟팅 전환**: 조커 주사위는 **같은 별 개수(`Pip`)**의 다른 타워에 드래그해 해당 타워로 복제할 수 있으며(`★7` 포함), 보드 타워 클릭 시 **`선두(First)` / `최강(Strong)` / `근접(Close)`** 우선순위를 즉시 바꿀 수 있습니다.

### 3. 주사위 5종 & ★3 · ★5 · ★7 액티브 스킬 (15종)

| 타워 | 역할 | ★3 기본 스킬 | ★5 핵심 시그니처 | ★7 전설 궁극기 |
|---|---|---|---|---|
| **다트 (`Dart`)** | 단일 암살 · 처형 | `삼중 연사` (4발 `1.45×`) | `관통 저격` (방어 무시 빔 `6.0×`, **HP 35%↓ +40% 처형**) | `팬텀 일제사격` (**방어 무시 12발 `1.95×` + 공속 +30%**) |
| **폭탄 (`Bomb`)** | 광역 폭격 · 장갑 파쇄 | `집속 폭격` (`2.0×` + **자탄 3발 `0.85×`**) | `장갑 파쇄` (`5.6×` + **피해증가 취약 +25%, 5초**) | `오메가 핵폭발` (반경 `3.6` `5.6×` + **취약 +25%, 5초**) |
| **얼음 (`Ice`)** | 광역 빙결 · 취성 증폭 | `서리 파동` (`1.7×` + `58%` 감속 `3.2초`) | `절대 영도` (`92%` 동결 `2.9×` + **취성 피해증가 +20%, 4초**) | `빙하기 종말` (맵 전체 `2.6×`, `65%` 감속 + **취성 +15%**) |
| **번개 (`Lightning`)** | 연쇄 전격 · 팀 과충전 | `갈래 전격` (`2.0×` + 추가 `+3`연쇄) | `과충전 쇄도` (자신 `+70%` · **주변 `+25%` 가속 + `1.6×` 충격파**) | `천벌 낙뢰` (전장 최강 6기 **낙뢰 `5.2×` + 스플래시 `0.35×`**) |
| **조커 (`Joker`)** | SP 엔진 · 전설 오라 | `행운 코인` (`+16 SP` + 레벨당 `+5`) | `와일드 룰렛` (`2.6×` 폭탄 / `75%` 동결 / `6`연쇄 번개) | `그랜드 잭팟` (주변 `+55%` 가속 + **`+55 SP(+8/Lv)` + `2.6×` 파동**) |

### 4. 10단계 타워 강화 & 50+10+무한 웨이브
- **10단계 업그레이드**: `100 → 180 → 280 → 420 → 600 → 850 → 1,150 → 1,550 → 2,100 SP` (타워당 총 `7,230 SP`), `LV.10` 최대 합산 DPS 배율 **`6.09×`**(`공격 4.20×` × `공속 1.45×`)로 설계되어 소환과 강화 사이의 전략적 `SP` 배분이 중요합니다.
- **적 13종 & 캠페인 구성**: 기본 5종(Red~Pink), 특수 4종(Lead 물리저항, Regrow 재생, Ceramic 중갑, Shielded 전기약점, Turbo 고속), 보스 3티어(MOAB, BFB, ZOMG)가 **W1–50 캠페인 → W51–60 에이펙스 극한 챌린지 → W61+ 무한 모드**로 이어집니다.

---

## 시스템 아키텍처 & 설계

### 어셈블리 분리 및 모듈 구조 (`Assets/_Project`)

핵심 게임 규칙과 수치 공식(`MergeDefence.Core`)을 UnityEngine 참조가 없는 **순수 C# 어셈블리(`noEngineReferences: true`)**로 완전히 격리했습니다. 덕분에 Unity 씬을 띄우지 않고도 EditMode에서 `700`판 전체 시뮬레이션을 ~45초 만에 결정론적(Paired-Seed)으로 검증할 수 있습니다.

```mermaid
flowchart TD
    Core["MergeDefence.Core (순수 C#, noEngineReferences)"]
    Gameplay["MergeDefence.Gameplay (MonoBehaviour 런타임)"]
    EditorTools["MergeDefence.Editor (씬·에셋·폰트 빌더)"]
    Tests["MergeDefence.Tests.EditMode (단위 + 700판 QA)"]
    GAS["Google Apps Script + Google Sheets (실시간 리더보드)"]

    Core -->|"BoardState, EconomyState, WaveDatabase, TowerSkillDatabase"| Gameplay
    Core -->|"동일 규칙·공식 공유"| Tests
    Gameplay -->|"UnityWebRequest JSON POST/GET"| GAS
    EditorTools -->|"씬·카탈로그·TMP 폰트 구성"| Gameplay
```

### 2-페이즈 상태 흐름도

```mermaid
stateDiagram-v2
    [*] --> Title: 로비 & 리더보드 조회
    Title --> Prep: 게임 시작 (StartNewGame)
    Prep --> Combat: 웨이브 시작 (W1은 소환 전용)
    Combat --> Prep: 웨이브 클리어 (자리 이동 2회 충전)
    Combat --> Victory: W50 캠페인 클리어
    Victory --> Prep: 극한 도전 +10W (W51-60) 또는 무한 모드
    Combat --> Defeat: 라이프 0 도달
    Victory --> Title: 닉네임 순위 등록 / 재시작
    Defeat --> Title: 닉네임 순위 등록 / 재시작
```

### 디렉토리 구성

```text
MergeDefence/
├── Assets/_Project/
│   ├── Scripts/
│   │   ├── Core/           # 순수 C# 규칙·경제·맵·스킬·웨이브·로컬라이징 (MergeDefence.Core)
│   │   ├── Gameplay/       # GameManager, TowerEntityView, BalloonManager, Projectile/VFX, DragInput
│   │   │   ├── UI/         # GameHudController (코드 기반 9-slice HUD/팝업/툴팁), CasualButtonJuice, SafeAreaFitter
│   │   │   └── Leaderboard/# LeaderboardService, LeaderboardConfig (Google Sheets 연동 + 로컬 캐시)
│   │   └── Editor/         # MainSceneBuilder, Sprite/Audio/Font 임포트 자동화
│   ├── Tests/EditMode/     # CoreRulesTests (14개 단위 테스트), BalanceSimulator & BalanceQaTests (700판 QA)
│   ├── Audio/ & Art/       # BGM / SFX 및 2D 스프라이트 에셋
│   └── Scenes/MainGame.unity
├── Builds/Release/         # Android APK, WebGL ZIP, Gameplay MP4 릴리즈 산출물
├── Logs/                   # BalanceQaTests 자동 생성 리포트 (balance_report.md, balance_waves.csv)
└── docs/                   # GDD.md, WAVE50_AND_QA_DESIGN.md, LEADERBOARD_SETUP.md, media/
```

---

## 자동화 밸런스 QA & 설계 하이라이트

1. **Paired-Seed 700판 자동화 밸런스 QA** (`Assets/_Project/Tests/EditMode/BalanceQaTests.cs`)
   - 동일 시드 `1001..1100` (`100`개 시드 × `7`종 봇 페르소나 = **`700`판** `W1..W60` 전체 시뮬레이션)로 운(RNG)이 아닌 **실력(자리 재배치·타겟팅·강화 집중·스킬)**의 기여도를 정량 검증합니다.
   - 최신 측정 결과 (**9 / 9 KPI ALL PASS**, [balance_report.md](Logs/balance_report.md)):

| 지표 | 관측 결과 | 목표 게이트 | 판정 |
|---|---:|---:|---|
| `Optimal` W50 클리어율 / 평균 소환수 | **`51.0%`** / **`198.4`** | `50~72%` / `>=160` | **PASS** |
| `Optimal` W60 에이펙스 클리어율 | **`21.0%`** | `5.0% ~ 22.0%` | **PASS** |
| `Standard` W50 클리어율 | **`53.0%`** | `30.0% ~ 55.0%` | **PASS** |
| `Casual` W50 클리어율 | **`0.0%`** | `< 15.0%` | **PASS** |
| 실력 격차 (`Optimal - Casual` W50) | **`+51.0%p`** | `>= +35.0%p` | **PASS** |
| `Optimal` W50 ★7 달성률 / 스킬 딜 비중 | **`75.0%`** / **`31.3%`** | `>=65%` / `15~42%` | **PASS** |
| Ablation 축 양수 (`NoRelocate`·`AllFirst`·`NoSkills` 등) | **`3 / 4`** | `>= 3 / 4` | **PASS** |

2. **프리팹 의존성 최소화 & 절차적 반응형 UI** (`GameHudController.cs`)
   - 안티앨리어싱된 9-slice 라운드/캡슐 스프라이트를 런타임에 생성해 `1920×1080` 기준 레퍼런스 캔버스 + `SafeAreaFitter`로 PC WebGL(`16:9`)과 모바일 가로 화면 노치를 모두 깔끔하게 대응합니다.
3. **서버리스 실시간 리더보드** (`LeaderboardService.cs`)
   - 별도 백엔드 서버 없이 Google Apps Script Web App을 통해 점수를 등록·조회하며, `text/plain` POST 헤더로 WebGL CORS 프리플라이트를 회피하고 오프라인/실패 시 로컬 JSON 캐시로 안전하게 폴백합니다.

---

## 로컬 실행 · 테스트 · 빌드 방법

- **요구 환경**: `Unity 6000.7.0f1` (URP 2D, Android Build Support, WebGL Build Support)
- **에디터 실행**: `Assets/_Project/Scenes/MainGame.unity`를 열고 Play 버튼 실행
- **EditMode 테스트**: Unity Test Runner (`Window > General > Test Runner > EditMode`)에서 `CoreRulesTests` (`14/14`), `BalanceQaTests` (`2/2`) 실행
- **릴리즈 빌드 설정**:
  - **WebGL**: `Gzip` 압축 + `Decompression Fallback` 활성화(GitHub Pages / itch.io 정적 호스팅 호환)
  - **Android**: `IL2CPP`, `ARM64`, Landscape 전용 (`com.wackygamestudio.mergedefence`)

---

## 상세 문서
- [게임 디자인 문서 (GDD)](docs/GDD.md)
- [웨이브 50 캠페인 · 적 다양화 · 자동화 QA 설계서](docs/WAVE50_AND_QA_DESIGN.md)
- [Google Sheets 실시간 리더보드 연동 가이드](docs/LEADERBOARD_SETUP.md)

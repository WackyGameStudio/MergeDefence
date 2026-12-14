# Dice Pop Defense — Google Sheets Leaderboard Setup (30초 연동 가이드)

- **생성된 관리자 전용 Google Sheet**:
  - https://docs.google.com/spreadsheets/d/1gvDUGvPX_Nlnn_mAl5S68HdXxjryNRiu3PF1EZKY9j0/edit
  - 시트 자체는 **비공개(본인만 보기/편집)** 상태를 그대로 유지하세요.

---

## Apps Script 웹 앱 배포 방법 (1회만 수행)

1. 위 Google Sheet 링크를 엽니다.
2. 상단 메뉴 **`확장 프로그램` → `Apps Script`** 를 클릭합니다.
3. 기존 `Code.gs` 내용을 모두 지우고 [GoogleSheetsLeaderboard.gs](file:///d:/GameDev/MergeDefence/docs/GoogleSheetsLeaderboard.gs) 내용을 그대로 붙여넣고 **저장(Ctrl+S)** 합니다.
4. 우측 상단 **`배포` → `새 배포`** 클릭:
   - 유형 선택(톱니바퀴): **`웹 앱`**
   - 실행 주체(**Execute as**): **`나 (young413385@gmail.com)`**
   - 액세스 권한이 있는 사용자(**Who has access**): **`모든 사용자 (Anyone)`**
   - **`배포`** 클릭 → Google 권한 승인 화면에서 **`고급` → `...로 이동(안전하지 않음)` → `허용`** 클릭
5. 발급된 **웹 앱 URL** (`https://script.google.com/macros/s/.../exec`) 을 복사해 Unity 프로젝트의 `Assets/_Project/Resources/LeaderboardConfig.asset` → `Web App Url` 필드에 붙여넣으면 Android/PC/에디터 모두 실시간 온라인 리더보드로 동작합니다.
   - *(URL이 비어 있으면 자동으로 로컬 JSON 캐시 + 5개 기본 시드 모드로 동작합니다.)*

# 카치건 (좀비 키우기) — 세로 방치형 분대 슈팅, Unity 6000.0.84f1 · 2D URP

## ▶ 재개 메모 (2026-12-01 — **4차 업데이트(생존의 던전 · 빨간 점 · 던전 좀비 · 대사 30컨셉) 코드 적용 + 24번(1.0.24) AAB 구움** · 사용자 차례: 내부 테스트 → 프로덕션 · push 는 사용자 몫)
- **24번 AAB** `Kachi_Gun/Builds/kachizombie-1.0.24-24.aab` 76.1MB · aab_check 통과 · 23번과 매니페스트 차이 = 버전 번호뿐 · 시험 597줄 오류 0 · 출시 노트 = `4차_업데이트_적용.html` [복사] · 업데이트 내용 도구 `tools/notes_1024.py`
- **24번에 사용자가 바꾼 생존 로비 전체 모험 맵이 들어감** (SurvivalPopups.cs · map_z01~10.png · tools/survival_map_art.py) — 사용자 확인 뒤 커밋함 · AAB 안 맵 그림 10장이 프로젝트와 픽셀까지 같음 확인 · 이 맵엔 예전 로비의 "내 전투력 / 권장 · 여유 · 위험" 표시가 없음
- 근거: `업데이트/4차 업데이트/생존의_던전_기획서.md` + HTML 의견 7개(키 kachigun-survival-1201). 보고 = `4차_업데이트_적용.html` (키 **kachigun-update4-1201**, 도구 tools/update4_report.py) — 결정 u4-play · u4-stat · u4-aoe · u4-aab
- 사용자 결정: 6버튼 · 하루 무료 2 + 광고 1 · 레벨업 즉시 멈춤 3택1 · 광고 공격 x2 미적용 · 1-1 Ch.30 ~ 10-5 Ch.200 · 영구 능력치 합 = 보급품 25종의 70%
- 코드: Game/SurvivalRun.cs(한 판 버프 · 기믹) · Game/GameManagerSurvival.cs(입장 · 웨이브 · 보상) · UI/SurvivalPopups.cs · Core/TablesSurvival.cs · Core/Dots.cs(빨간 점: 창을 열면 꺼지고 새 까닭이면 다시 · PlayerPrefs) · Zombie.KeepIn(던전 좀비 화면 안) · Bullet/Capy/BaseWall 훅 (SurvivalRun.Cur 가 null 이면 예전과 같음) · **세이브 판 7**
- 표 = `tools/survival_1201.py`(--force-config 로 Surv_* 값도) → Table/Survival.xlsx · Unlock · Config / 대사 = `tools/speech_1201.py`(옛 speech_add_1111.py 는 돌리지 말 것) / 영어 = 그 도구들 + survival_en.py → strings_collect.py / 그림 = `tools/survival_icons.py`(PowerShell)
- 시험 595줄 오류 0 · 영어 0 (Editor/PlayTestSurvival.cs, 스크래치 복사본) · 자동 플레이 밸런스 = `SurvSim.Run` (환경 변수 SURV_STAGES · SURV_RATIOS · SURV_LOADS · SURV_REPS, [SURV] 줄)
- 기획에 없던 것: 범위로 같이 맞는 두 번째부터 피해 x0.22 (Surv_Aoe_Mul, 생존만) · 남은 밸런스: 범위 조합은 45% 로도 이김 · 단발 조합은 120% 로도 짐 · 10구역은 마지막 값으로 안 잼
- 성장 기간(tools/survival_balance.py): 150챕터 광고 다 봄 94 → 69일 · 안 봄 399 → 287일
- 주의: MonoBehaviour 창에 `void Start()` 를 만들면 Unity 가 저절로 부름(로비가 열리자마자 입장되던 결함)
- 다음 = 24번 내부 테스트 결과를 묻고 → 문서 체크 · 의견 반영(굽기 전 체크 0 · 의견 0 이었음) → 밸런스

## 지난 재개 메모 (2026-11-30 — **전투력 + 차원 균열 소탕 + 23번(1.0.23) AAB 구움** · 사용자 차례: 내부 테스트 → 프로덕션 · push 는 사용자 몫)
- **23번 AAB** `Kachi_Gun/Builds/kachizombie-1.0.23-23.aab` 67.9MB · aab_check 통과 · 22번과 매니페스트 차이 = 버전 번호뿐 · 출시 노트 = `전투력_균열소탕_적용.html` [복사] · 업데이트 내용 도구 `tools/notes_1023.py`
- 요청(지구 방위대 세션에서, 카치건에 적용으로 확인받음): 전투력 = 지금 스탯 + 장착 총알 DPS 를 다이아 아래 표시 · 차원 균열도 소탕. 보고 = `전투력_균열소탕_적용.html` (키 kachigun-power-1130, 캡처 `전투력_균열소탕_그림/`) — 확인 pw-look · pw-formula · pw-sweep
- 코드: Stats.CombatPower · HUD PowerPill(RightY = 오른쪽 버튼 높이) · GameManagerSweep.SweepRift · RiftPopup [소탕] · Config Power_On · Power_Mul · Power_Boss_W · Power_Base_W · 표 도구 `tools/power_1130.py` → strings_collect.py
- 해석: 광고 공격 버프 · 골드 · 관통/범위는 전투력에 안 넣음 · 소탕은 다른 던전과 같은 규칙(noAds · 광고 배율 x2 · 가장 높이 깬 단계 · 변이 보상 포함 · 첫 돌파 보너스 없음)
- 전투력 표기 = 4자리(Num.F4, 9999 까지 그대로 — 사용자 요청) · 시험 537줄 실패 0 · 영어는 캡처 확인 (스크래치 복사본 프로젝트, companyName 을 VerifyCopy 로 바꿔 에디터 세이브와 안 섞이게). 처음에 버튼 줄을 80 내렸더니 [이벤트]가 좀비 머리를 가려 "화면 색조" 검사가 실패 → 간격을 좁혀 40 만 내림
- 다음 = 23번 내부 테스트 결과를 묻고 → 문서 의견 반영

## 지난 재개 메모 (2026-11-24 밤 마무리 — **크리스마스 이벤트 1차 + 22번(1.0.22) AAB 구움** · 사용자 차례: 내부 테스트 → 프로덕션 · push 는 사용자 몫)
- **22번 AAB** `Kachi_Gun/Builds/kachizombie-1.0.22-22.aab` 67.9MB · aab_check 통과 · versionCode 22 · 권한 21번과 같음 · 출시 노트 = `이벤트/이벤트_1차_결함검증.html` [복사] (한·영 3줄 = 게임 [업데이트 내용] 1.0.22) · 같은 번호로 한 번 다시 구움(의견 반영) — 먼저 구운 판은 스크래치 aab_backup · **이미 먼저 판을 올렸으면 23번으로 다시 구울 것**
- **이벤트 기간 11-25 00:00 ~ 12-16 00:00 KST (21일)** — 사용자 "11월 25일 시작" = 끝도 하루 당김으로 해석 · 22번은 시작 뒤에 나가므로 첫날은 모두 놓침(일차는 표 날짜로 셈) · 표 = `tools/event_1st_tables.py` → Table/Event.xlsx + csv (Supply.xlsx 는 다시 저장만 되니 git checkout)
- 이벤트 규칙: 미션 14일차(매일 한 일차 열림) · 접속 = 접속한 날 수 · 처치 2,000 x 열린 일차 · **던전 3종 일차당 2번(14일차 28번, 11-24 밤 의견)** · 코인 = 뽑기 1번 · 광고 하루 1 · 다이아 100 = 코인 1(한도 300) · 누적 30/70/150/250/300 · 끝나면 코인 1 = 다이아 30 + 안 받은 미션·누적 자동 지급 · 폰 시계 기준(시계를 앞으로 돌려 정산되면 다시 안 열림 — 사용자 "문제 없음") · 세이브 판 6
- 코드: Game/GameManagerEvent.cs · UI/EventPopup.cs(결과 창은 사용자가 직접 다듬은 판) · HUD 이벤트 아이콘(자동강화 아래) · 990원 → 폭탄 → **SSS 랜덤 총알 2,900원** 아이콘(상점 sss_random_bullet 바로 구매 · 3번 사면 숨김) · 미션 아래 산타/상자 칸은 뺌 · 보상 그림 9장 `tools/event_rewards_art.py`(사용자 판) · 에디터 미리 보기 = 카치건 > 치트 창 · 시험 Editor/PlayTestEvent.cs
- **결함 검증(11-24 밤)**: 안 열린 유물·친구 상품의 다이아 그림 · 표에서 Enabled 0 이어도 정산 · **도전 던전 좀비가 화면 밖으로 밀려남(사용자 제보) → 제자리 좀비는 화면 끝 0.8칸 안(Zombie.StandEdge)** · 확률 정보에 랜덤 총알 종류별 · 친구 카드 친구별 + 상점 SSS [확률] 창(Tables.TypeRates) · 시험 512줄 실패 0 · 영어 실패 0
- 문서: `이벤트/이벤트_1차_결함검증.html` (키 **kachigun-event1qa-1124b**, 의견 5개 반영 · 칸 비움) · 이전 `이벤트/이벤트_1차_적용.html`(키 1124b, 기간 11-26 이라 옛 판 — 결함검증 문서가 최신)
- 주의: 다음 이벤트 때 Event_Config 줄을 통째로 바꾸면 이번 이벤트를 정산 못 한 사람은 코인만 다이아로 받음 → 12-16 뒤 한동안 줄 유지 · 업데이트 내용 = `tools/notes_1022.py`(다음 판은 새 도구 또는 이 도구 고쳐서)
- 시험 환경: 복사본 프로젝트(스크래치 verify/Kachi_Gun)가 11-24 21:13 쯤 패키지 목록이 기본값으로 바뀌어 컴파일 실패 → 원본 Packages · ProjectSettings · Library/PackageCache 를 복사해 고침 · 그 뒤 매번 Unity 시작 메시지 2줄("AssetDatabase cannot load now", 셰이더)이 errors 로 잡힘 = 시험과 무관
- 커밋 안 한 것(내 변경 아님): CLAUDE.md · PixelFantasy 스크립트 2개(Unity API 자동 갱신) · Main.unity(다시 저장) · csv 5개(줄바꿈만)
- 다음 = 사용자: 22번 내부 테스트 → 폰 확인(이벤트 창 · 뽑기 · SSS 아이콘 시험 결제 · 도전 던전) → 프로덕션 · 출시 노트 붙여 넣기

## 지난 재개 메모 (2026-11-20 밤 — **본진 시스템 + 밸런스 의견 반영** · **시험 402줄 errors=0** · 사용자 결정 대기 · push 는 사용자 몫)
- **11-20 밤 21번(1.0.21) AAB 구움** `Kachi_Gun/Builds/kachizombie-1.0.21-21.aab` 66.7MB · 20번 + 결함_01 고침 · aab_check 20번과 같음(portrait 선택 선언 포함) · versionCode 21 · 사용자 차례: 내부 테스트 → 프로덕션 (20번은 안 씀)
- **11-20 밤 결함_01.docx**: ① 보스가 울타리에 막혀(3차 "좀비는 울타리를 못 넘음"이 보스까지 막음) 사정거리 짧은 분대는 영영 "만나지" 못해 계속 걸음 · 보스 시간 안 감 → Engaged 에 "울타리 앞까지 온 좀비 · 멈출 자리(Boss_Stop_Dist)에 선 보스" 추가 + 보스가 화면 안이면 걸어도 시간 감 ② 반복 사냥 중 또 무너져 계속 뒤로 밀림 → BaseWall.FarmSafe(스테이지 반복 사냥 중 무적, 보스 실패 반복 사냥도 같이) · PlayTest 2줄 · 멈춰 서면 화난 얼굴도(GM.engagedNow) · **배치 시험 429줄 errors=0** (캡처 26c_boss_hold) · 이 고침은 20번 AAB 에 없음
- 근거: `업데이트/2차 업데이트/본진 시스템.docx` · `밸런스_검증.html`(사용자 체크 12 · 의견 12, 키 kachigun-balance-1120) · `밸런스_적용_수치표.html`(체크 0 = 숫자 참고) → 결과 `본진_밸런스_적용.html` (키 **kachigun-base-1120**, 결정 r-pace · r-base · r-iap)
- 해석: 수치표 ↔ 의견 다르면 의견 · 체크 안 한 #13~16 안 함 · "50스테이지" = 50챕터 · 시너지 SSS 3칸 · 연구 무료 1칸 그대로
- 본진: Game/BaseWall.cs(울타리 Art/Gen/barrier.png · 체력 막대) · Game/GameManagerBase.cs(무너지면 바로 앞 스테이지 반복 사냥 · [다음 스테이지 도전] = FarmRetryNext · 던전 = "본진 붕괴!") · Zombie.AttackTick · Config Base_*(Base_On 0 = 예전) · 시험 중 BaseWall.Invincible
- 업데이트 내용: UI/NotesPopup.cs · 설정 [업데이트 내용] · 톱니 빨간 점 · 표 Table/Notes.xlsx Patch_Notes · 본 기록 iapOnce "notes:판"
- 밸런스: 표 도구 `tools/update2_1120.py`(시너지·연구·유물 새 효과 · Config) + **`tools/balance_1120.py`**(무기 0.6 · 강화 B4/B5 · 50챕터~ 체력 x1.5 · 도전, 원본 Table/_backup_1120, 환경 변수 OTHER_RATIO · B4 · B5 · HP_EXTRA) · 측정 150챕터 광고 다 봄 243 → 150일 · 안 봄 790 → 558일 (다른 안 B/C/D 는 문서 표)
- 유물 rel_boots → rel_shield(단단한 방패) · rel_mag → rel_phantom(무한의 카피바라) · 그림 tools/update2_icons.py(PowerShell)
- **11-20 밤 4차(마지막)**: 스테이지 흐름 = 좀비를 만나면 "좀비다! 잠시 멈춰!"(Speech Halt 3줄) 하고 그 스테이지 끝까지 고정(GM.stageHold · Config Stage_Hold) → 깨면 1.8초 전진(Stage_Walk_Time) 뒤 다음 좀비 · 보유 12.7% 확정 · 남은 결정 = r2-iap(Play Console 일회성 제품 5개) → 19번 AAB · 시험 427줄 errors=0
- **11-20 밤 3차**: 차원 균열도 35-1(Unlock rift 170 · Rift_Ch_Base 33 · Rift_Hp_Mul 0.32 = 35-1 도착 화력비 광고 1.04) · Base_Gap 2.9 · 좀비는 울타리를 못 넘음(Zombie.Update 에서 BaseWall.FrontX 로 막음) · 같이 열린 해금 알림 두 줄 · 150챕터 광고 94일 · 무광고 399일 · 시험 423줄 errors=0
- **11-20 밤 2차 의견(본진_밸런스_적용.html, 새 키 kachigun-base-1120b)**: A안 · 화약통/뿔 Lv10 100% · 왕관 50/10/200 · 무한의 카피바라 600% · 보유 Relic_Own_Atk 12.7(보급품 70%) · Base_Gap 4.2 · Base_Wheel 1.3 가운데 · 걸어갈 때 덜컹 · 울타리는 스테이지·도전만 · 해금 안내 창 UI/UnlockIntroPopup.cs(화면 멈춤 · Unlock Intro_Text · 시험은 AutoSkip) · 소탕 결과 팝업 · 상자 여백 · 총알 정보/코스튬·보급품/카피친구 상자(ConfirmPopup.AskBox) · 150챕터 광고 103일 · 무광고 429일 · 문서에 일회성 제품 5개 입력값 · 결정 r2-own · r2-base · r2-iap · 시험 421줄 errors=0
- **11-20 밤 수정_01.docx 반영**: 울타리 Base_Gap 2.1 + 위·아래 바퀴(Art/Gen/wheel.png · Base_Wheel) · 시너지 SSS 문구 + 켜지면 금색 테두리 · 소탕(Game/GameManagerSweep.cs — 비밀던전·보스·친구, noAds 만, 티켓 씀) · 유물 35-1(Unlock relic · GM.RelicOpen) · 연구소 [도감|연구소] 탭 · 합계 상자 · ResearchInfoPopup · 유물 정보 상자(U2.InfoBox) · Research_Tree Short 칸 · 질문 r-sweep-ui(다른 창도 상자로?) · 시험 416줄 errors=0
- (본진 첫 판) 시험 402줄 errors=0 · 캡처 = 본진_밸런스_적용_그림/ · 다음 = 사용자 결정(r-pace 추천 A · r-base · r-iap sss 2,900원) → 19번(1.0.19) AAB

## 지난 재개 메모 (2026-11-20 저녁 — **2차 업데이트 + 2차 수정 반영**(수정.docx · 기획서 의견) · 사용자 확인 대기 · 빌드 전 · push 는 사용자 몫)
- 기획: `업데이트/2차 업데이트/2차_업데이트_기획서.md` + 사용자 수정 `수정.docx` + 기획서 HTML 의견 칸 → 결과 문서 `2차_업데이트_적용.html` (키 **kachigun-update2-1120b** — 기획서 HTML 이 1120 을 써서 바꿈, `python tools/todo_checks.py 2차_업데이트_적용.html`)
- 지금 규칙: 해금 15-1 · 25-1 · 45-1 / 시너지 = SSS 이상 3칸 · 값 낮춤 · [총알|시너지|유물] 탭 / 연구 = 장착 칸 5(처음 1 · 상점 연구 슬롯 2,900~5,900원) · 연구 전부 ≈ 300일 / 유물 80·19·1% · 천장 100 / 무료 파편 40 x 3 / 균열 광고 3 · Lv.1 = 45챕터 / 판타지 45~100 / 보스 체력 = 화면 아래 막대 / SSS 랜덤 총알 1,900원 x3
- 표 = `tools/update2_1120.py` → `tools/strings_collect.py` · 그림 = `tools/update2_icons.py`(PowerShell) · 밸런스 `tools/update2_balance.py`(--tune-res)
- 코드 = Core/Tactics.cs · Game/GameManager2.cs · UI/Update2Popups.cs · 시험 Editor/PlayTestUpdate2.cs (전체 380줄 errors=0) · **세이브 판 5**(안 나감 · 지문만 갱신)
- 밸런스(재기만): 150챕터 광고 다 봄 401 → 243일 · 안 봄 1,142 → 790일 — 결정 r-balance(추천 400일 유지) 대기
- 대기: 패키지 제안 5개 체크 · Play Console 새 상품 5개(research_slot_2~5 영구 · sss_random_bullet 소모성) · 다음 = 의견 반영 → 밸런스 → 19번(1.0.19) AAB

## 지난 재개 메모 (2026-11-18 — **18번(1.0.18) 올림**(사용자 "18번까지 올렸어") · 1차 업데이트 = 컬렉션 · 던전 · 카피친구 · 무료 총알 · push 는 사용자 몫)
- **11-18 1차 업데이트** (`업데이트/1차 업데이트/261118.pptx` + `완료 문서/1차_업데이트_적용.html` 의견 1~3차 — 다 끝나 11-18 완료 문서로, 키 kachigun-update1-1118c): 아래 [컬렉션](코스튬 → 카피친구 → 보급품 탭) · [던전](친구 던전: 보스 3마리 차례로 60초 · 던전 N = 챕터 2N 첫 스테이지 · 하루 무료 2 + 광고 3 · 실패 시 입장 안 돌아옴 · 이전 단계 고르기 · 2-1 오픈) · 카피친구 15마리(Friend.xlsx · Card_Mul · 카드 5단계마다 +1) · 상점 무료 총알(광고 1번 = D 1개 · 꽉 차면 광고 전 알림 AdBullets_FullBlock) · 세이브 판 4
- 밸런스 = `tools/friend_balance.py`(--tune2): 광고 다 봄 150챕터 401일 · 카피친구 만렙 408일 (카피친구 없을 때 531일) · 광고 안 봄 1,142 / 1,116일
- 그림 = `tools/friend_icons.py`(얼굴 15 + friend_card 세로 카드) · 표 = `tools/friend_1118.py` (표를 직접 고쳤으면 도구 먼저 고칠 것)
- 다음 후보: 18번 검토 통과 확인 · 스토어 설명·스크린샷에 던전/카피친구 넣을지 결정(그 빌드가 나간 날)

## 지난 재개 메모 (2026-11-17 — **17번(1.0.17) AAB 구움** · 사용자 차례: 폭탄 상품 3개 활성 확인 + 다이아 상품 이름 550·2,000·4,600 으로 고치기 → 내부 테스트 → 폰 시험 결제 → 프로덕션 · push 는 사용자 몫)
- **11-17 다이아 폭탄 · 상점 탭**: 다이아_폭탄_추천.html 체크·의견대로 폭탄 3단(gem_bomb_s/m/l · 4,900/9,900/29,900원 · 3,500/8,000/27,000 · 상품마다 월 3회 · 매월 1일 KST · Config Gem_Bomb_Limit · 기록 iapOnce "bomb:yyyyMM:id") · 기존 다이아 +10%(550/2,000/4,600) · 상점 탭 다이아/패키지/무료(Shop.xlsx Tab·Tab_Name, tools/shop_tabs_1117.py) · 990원 미사일 · 폭탄 아이콘 = 상점 버튼 오른쪽 한 줄 0.85배(HUD SideX0/SideStep) · 고른 탭만 원래 나무색(ColorBtn 은 주황·갈색·베이지가 다 같은 plank 그림) · 시험 errors=0
- `Kachi_Gun/Builds/kachizombie-1.0.17-17.aab` 65.5MB + `-debug.apk` · aab_check 통과 · versionCode 17 · 권한 16번과 같음 · 순서·출시 노트 = 남은_작업 #build17 · 상품 표 9개로
- 사용자 질문 "크롬으로 Play Console 직접 작업?" → 의견만 답함(입력·확인은 내가, [저장 및 출시]·[출시 시작]·상품 [활성화] 는 사용자) — 진행 여부 답 대기

## 지난 재개 메모 (2026-11-15 — **16번(1.0.16) 스토어에 나감**(사용자 알림) · 다음 후보 = 스토어 스크린샷·광고 영상을 새 연출로 다시 찍기 · push 는 사용자 몫)
- **11-15 스토어·광고 새 판 (16번 연출)**: 스크린샷 8장(1 우르르 · 2 용 보스 + 말풍선 · 8 판타지 좀비 떼(도전 던전 대신) · 문구 보스 9종/좀비 59종) + 그래픽 이미지 · 광고 영상 4개(보스 장면 = 용 대화 → 쓰러짐 → 달려서 다음 맵 · 새 배경음 햇살 · 게임 음량 비율) + 광고 이미지 12장 · 스토어 설명 글 한국어·영어 16번 기준(장착 칸 강화 뺌 · 방치 보상 · 출석) · **사용자 올리기 대기 = `스토어_광고_새판_1115.html`** (키 kachigun-store-1115) · 예전 판 = 스크래치 before_store_1115 · 용 죽기 칸 = 위아래 뒤집힘(doodle_art FLIPS — 90도 돌리면 꼬리로 선 모양) · 플레이어블은 그대로
- `Kachi_Gun/Builds/kachizombie-1.0.16-16.aab` 65.5MB + `-debug.apk` · 들어간 것 = 15번 + 연출(전진 · 우르르 · 보스만 + 말풍선 · 다음 맵 이동) · 새 좀비 15종(보스 순환 9) · 스테이지 변주 배경음 4곡 · 음량 맞춤 · 다이아 부족 창 능력치 · 보스 대사 고침 · aab_check 통과 · versionCode 16 · 권한 목록 15번과 같음 · 시험 257줄 errors=0 · 출시 노트 = 남은_작업 #build16 [복사] · **15번을 안 냈으면 16번만** · 폰에서 좀비 45마리 성능 꼭 확인(느리면 Horde_Screen_Mul) · 스토어 스크린샷·광고 영상은 예전 연출 — 16번이 나간 뒤 다시 찍을지 결정
- 이번 세션(11-15) 확인 대기 문서: `좀비_추가_1115.html`(체크 아직) · `배경음_후보.html`(사용자 "배경음 모두 맘에 듦")
## ▶ 재개 메모 (2026-11-15 저녁 — 연출 의견·용·눈알 좀비·새 배경음 반영 · **사용자 확인 대기 = `배경음_후보.html` · `좀비_추가_1115.html`** · 빌드 안 함)
- **연출_비교.html 체크·의견 반영 → 완료 문서/ 로 옮김**: 무리 더 떼로(Horde_Pack_Min/Max 8/14 · Horde_Clump_Radius 0.38 · 무리 안 간격 0.5칸) · 보스 대사(re_bin3a "아니 저기까지 왔는데?" · bdi_2 "이따 또 만나!" · 지움 btn_3~6 · re_btn6a · bht_3 · bdi_1 · bwn_2) · **해석: "크하하! 더 강해져서 와라! → ㅇㅋ 기달!" = 보스 말은 그대로, 카피바라 답(re_bwn1a)을 "ㅇㅋ 기달!" 로** (주아 글꼴에 ㅇ·ㅋ 있음) · 시간 늘어난 것 사용자 "괜찮음, 더 몰두"
- **11-15 음량 맞춤 + 다이아 부족 창에 능력치**: 사용자 "배경음 모두 맘에 듦 · 효과음에 비해 작다" → Config `Bgm_Volume` 0.44 (0.22, +6dB) · `Bgm_Boss_Mul` 0.63 (보스·던전 곡은 +2dB 만) · `Sfx_Volume` 0.43 (0.48, -1dB) — 폰 스피커 기준 평소 곡 -38dB · 초반 전투 효과음 -36.2dB · 보스 곡 -36.2dB (tools/sound_review.py 의 BGM_VOL 0.22 는 곡 배율을 잰 기준이라 그대로) · 코스튬(+보급품) 다이아 부족 창 = 이름 · 보유 효과 · 빨간 "다이아가 부족합니다" · 필요/보유 (ShopPopup.GemShort head) · **Unity 열려 있어 시험 대기 (닫히면 자동 시작 걸어 둠)**
- **11-15 좀비 "우르르 · 한 무리씩 말고 넓게 퍼져 꽉 찬 느낌"** → Config `Horde_Form` 1 (0 = 뭉친 무리): GameManager.SpawnWide = 흙 띠 위아래 전체 칸마다 한 마리 · 앞 줄과 겹치게(Horde_Wide_Gap -0.8 · Depth 2.4 · 화면 밖 Ahead 3칸까지) · 화면 최대 28 → 45(`Horde_Screen_Mul` 1.6, 처치 목표·한 마리 체력 그대로) · 다가오기 0.4 → 0.7 · 1-3 깨는 시간 예전 19.6초 → 13.3초 · 성능(PC, 평소 전투) 게임 코드 0.87 → 1.02ms · 프레임 3.4 → 3.65ms (Logs/PlayTest/perf/form0_1115 · form1_1115.json) · 시험 errors=0 (해금 알림·방치 보상 검사는 그동안 사격 멈춤 — 스테이지가 빨리 넘어가 값이 바뀌어서)
- **11-15 배경음 = 스테이지마다 변주 (`Bgm_Stage_Style` 4)** — 사용자 "스테이지마다 조금씩 다르게 · 더 활발하고 경쾌하게 · 지금 멜로디는 맘에 듦": C 멜로디·화음 그대로 편곡만 다른 4곡(햇살 F138 · 통통 G144 · 산들 D132 · 신나 A150) 이 스테이지 번호 % 4 로 · AudioManager.LivelyData/StageClip(지금·다음 변주만 들고 다음은 일꾼이 미리) · tools/bgm_lively.py · 듣기 문서 새 키 kachigun-bgm-1115c · 시험 errors=0 (무리 퍼짐 허용 +0.6 · 화난 얼굴은 0.5초 기다려 봄)
- **11-15 배경음 고름: B 낮잠 + "조금 더 경쾌하게 · 속도 1.5배"** → C "낮잠 경쾌"(F장조 126 BPM · 통통 베이스 · 1·3 킥 2·4 틱 엇박 쉐이커 · 20마디 38.1초 · 폰 57%) = `Bgm_Stage_Style` 3 로 게임에 넣음 · 듣기 문서 새 키 kachigun-bgm-1115b · (그 뒤 스타일 4 로 바뀜, 시험 통과)
- **배경음 "더 힐링되고 귀엽게"**: AudioManager.SoftSongData (오르골·패드·통통 베이스·마림바·약한 쉐이커) · Config `Bgm_Stage_Style` 1 = A 봄 산책(C장조 92 BPM 41.7초, 게임에 넣음) · 2 = B 낮잠(F장조 84 BPM) · 0 = 예전 · 일꾼 스레드로 미리 계산(PrepareStageBgm) · 예전보다 체감 2dB 작게 · 폰 스피커 비율 29% → 43% · 보스·던전 곡 그대로 · 듣기 문서 `배경음_후보.html`(키 kachigun-bgm-1115, 소리 = 사운드_검토_wav/bgm_*.m4a, tools/bgm_cute.py)
- **용 = 티라노처럼 두 발**(날개 없음, crawl 뼈대: 두 다리 = 팔 상자 · 꼬리 = legs) · **비홀더 → 눈알 좀비**(id beholder → eyeball, 그림·뼈대 파일 이름도)
## ▶ 재개 메모 (2026-11-15 오후 — 판타지 몬스터 좀비 15종 추가 · **사용자 확인 대기 = `좀비_추가_1115.html` + `연출_비교.html`** · 빌드 안 함)
- **11-15 사용자 요청 "해골·개·뱀파이어·늑대인간·미노타우르스(보스)·켄타우로스·골렘·미믹·크라켄·거대 거미·비홀더·사이클롭스·설인·와이번(보스)·용(보스) 좀비 추가해서 배치"** → 그림 · 뼈대 · 표 · 시험 errors=0 · 확인 문서 `좀비_추가_1115.html`(+ `좀비_추가_1115_그림/`, 키 kachigun-zombie-1115)
  - 그림 tools/doodle_zombies3.py (PowerShell `python tools/doodle_art.py znew3`) · 뼈대 rig_gen.py: 걷기 7(skeleton·vampire·werewolf·golem·cyclops·yetiz·minotaur) · 네발 crawl 2(dog·centaur) · robe 4(mimic=Hop·kraken·beholder·spider — 거미는 crawl 이면 다리가 찢어져 robe) · robe+날개 2(wyvern·dragon, anim W = 퍼덕임°, Rig.cs Wings())
  - 표 tools/zombie_add_1115.py: 일반 12종 MinChapter 60~148 (8챕터마다, 11-11 "1~150 고르게" 규칙 이음 — 지금 플레이어는 당분간 못 봄, 문서에 "앞으로" 선택지) · 보스 순환 6 → 9 (챕터 7 minotaur · 8 wyvern · 9 dragon, Tables.BossCycle = 9 — 표 끝 너머·보스 던전도) · 기존 보스 yeti 이름 "거대 설인" ↔ 새 일반 yetiz "설인 좀비" · 숫자는 임시값
  - ⚠ "비홀더"는 D&D 고유 몬스터 이름 → 모양은 "몸 자체가 눈알 + 초록 눈꺼풀 + 촉수"로 따로 그림(처음 그린 초록 외눈 둥근 몸은 유명 애니 캐릭터와 닮아 바꿈), 표 이름은 사용자 말대로 두고 "눈알 좀비" 같은 이름으로 바꾸길 추천 — 답 대기
  - csv: xlsx2csv 반올림 잡음 → Stage_Table · Boss_Dungeon 은 Boss_Id 칸만 바꿔 다시 씀 (Challenge·Chapter_Summary·Gold_Upgrade 되돌림)
## ▶ 재개 메모 (2026-11-15 — 연출 바꾸기: 카피바라 전진 · 보스만 + 보스 말풍선 · 보스 처치 뒤 다음 맵 이동 · **사용자 확인 대기 = `연출_비교.html`** · 빌드 안 함)
- **11-15 사용자 요청 "지금과 반대로 카피바라가 전진 · 좀비떼는 뭉쳐 있게 · 보스전엔 보스만 + 보스 말풍선 · 보스를 잡으면 다음 맵으로 이동"** → 구현 · 시험 252줄 errors=0 · 고치기 전·뒤 영상 `연출_비교.html`(+ `연출_비교_그림/`, 체크·의견 키 kachigun-flow-1115 → `python tools/todo_checks.py 연출_비교.html`)
  - 전진(Config `Advance_On` 1): 카메라 그대로 · 카피바라는 제자리 걷기 · 맵 판 4장(짝수는 좌우 뒤집음, 양 끝 테두리 5px 잘라 냄)이 `Advance_Speed` 1.6 으로 흐름 (Field.Scroll — 좀비도 같이 밀림) · 어느 카피바라든 사정거리 x `Advance_Engage` 0.5(= 화난 얼굴 거리) 안에 좀비 → 멈춰 쏨
  - 뭉친 무리: Horde_Pack_Min~Max 마리 · 반지름 `Horde_Clump_Radius` 0.5 x √n · 무리 사이 `Horde_Pack_Gap` 3.5 · 높이는 위·가운데·아래 돌아가며 · 다 같이 `Horde_Approach_Speed` 0.4 로 다가옴 (GameManager.SpawnClump)
  - 보스(`Boss_Only` 1): 졸개는 도망(Retreat, 보상 없음) · 졸개 안 나옴 · 보스는 맨 앞 카피바라에서 `Boss_Stop_Dist` 4 · 다가가는 동안 보스 시간 안 감 · 보스 말풍선 Speech_Lines Who Boss · Trigger BossIntro/BossTaunt(`Boss_Speech_Min~Max` 6~9초)/BossHurt(절반)/BossDie/BossWin + 카피바라 받아치기 (tools/speech_add_1111.py 에 추가, 영어 포함)
  - 이동(`Travel_On` 1, `Travel_Time` 3.2 · `Travel_Speed` 7): 보스 처치 → 1.1초 서서 보스 마지막 말 → 리더 클리어 말 + 달리기 → 땅 어두워짐(Field.SetFade, 위 UI 는 보임) → 쓰러진 것 치우고 새 맵·스테이지 알림 → 밝아짐. 보통 스테이지는 그냥 걸어감 · 던전은 예전 그대로
  - **스테이지 시간**: 1-3(분대가 센 초반) 19.5초 → 30.9초(약 1.6배, 걷는 시간) · 좀비가 센 구간은 못 잼(시험 분대가 약해 둘 다 8분 초과) — 밸런스는 아직 안 건드림, 사용자에게 알림
  - 도구: tools/flow_config_1115.py (Config 13줄) · PlayTest.RunFlow(`KACHI_FLOW_LABEL=before|after`, 장면 3개 + 스테이지 시간 측정) → tools/flow_compare.py (mp4)
## ▶ 재개 메모 (2026-11-14 오후 — **15번(1.0.15) 스토어에 올라감**(사용자 알림) · push 는 사용자 몫)
- **11-14 19:40 구글 애즈 필리핀 캠페인 Chrome 확인**(칸은 안 바꿈): `Install_East_Asia` · 11-14 19:34 생성(확인 때 6분 지남) · 필리핀 · 영어+한국어 · ₩12,000/일 · 설치 수량(모든 사용자) · **타겟 설치당비용 ₩104 체크됨**(한국 실제 ₩708 → 너무 낮아 노출 거의 안 될 수 있음, 체크 풀기 추천) · 진단 = 계정·애셋·목표·신호 정상, "새 입찰 전략 학습 중" · 노출 0(생성 직후라 정상) · **소재 글에 "Pixel · Classic retro pixel graphics"**(지금 그림은 낙서풍 → 고치기 추천) · 영상 4개 = 한국 캠페인과 같은 유튜브 · 스토어 제목은 영어 페이지에서도 한글("카피바라vs좀비: 방치형 슈팅"), 설명은 영어·필리핀어 있음 · 알림 "본인 확인 진행 중(며칠)" · 한국 캠페인 11-13~14 설치 132 · ₩708 · ₩93,509 · 노출 2.3만 · 클릭 622
- **11-14 사용자 결정: 필리핀 타겟 설치당비용 ₩104 그대로**(구글이 추천한 값) → 2~3일 지켜보기 · 다시 볼 기준 = 3일째에도 노출이 거의 없으면(하루 수백 미만) 체크 풀기 또는 값 올리기 · 노출은 있는데 설치 0 이면 소재(Pixel 글 · 한글 영상) 먼저
- **11-14 Play Console 확인**: 기본 스토어 등록정보 언어가 **한국어(ko-KR) 하나뿐** — 10-24 에 만든 영어판(스토어 등록/스토어_등록정보.html 2절)은 넣은 적 없음, 영어·필리핀어 페이지 설명은 구글 자동 번역 · 한국어 칸은 문서 1절과 같음 · 영어 제목 30자 제한(처음 말한 "Capybara vs Zombie: Idle Shooter" 는 32자라 안 됨) · 대시보드 빨간 알림 "결제 계정에 주의가 필요한 긴급한 문제" + "2027-02-01 까지 판매자 상태 선언" — 아직 안 열어 봄
- **11-14 밤 "모두 다 봐줘" Chrome 확인**: ① 영어(en-US) 등록정보 사용자가 넣음 — 게시 개요 "검토 중" · 제목 "Capybara vs Zombies: Shooter" · 간단·자세한 설명 = 문서 2절 그대로 ② 결제 프로필 알림 3개: **"결제 계정에 지급 보류 — 현재 지급 못 받음"([문의하기])** · 싱가포르 세금 정보 제출(선택에 가까움, 구글 문서: 지금은 지급·원천징수에 영향 없음, 거주자 증명서 필요) · 본인 확인 진행 중(며칠) — 이름 11-13 인증 · 주소 10-28 인증 · 미국 W-8BEN 10-30 · ~~대한민국 세금 정보 칸 비어 있음~~ → **틀림(11-14 다시 확인)**: 설정 화면엔 빈칸처럼 보이지만 [세금 정보 관리](pay.google.com › 설정 › 세금 정보 관리)에 "대한민국 세금 정보 · 수락됨 · 10-29 제출 · 사업자 유형 개인" 이 있음 · 이 칸 설명 = "이 국가에서 Google 서비스 구매"용(애즈 등 구매 쪽) · Play 판매용 사업자번호·통신판매업 번호는 Play Console › 계정 세부정보(공개 정보)에 이미 있음 → 할 일 없음 · 내 수입 ₩842(지급 기준 ₩1,000 전) ③ 판매자 상태 = 이미 "판매자" · 한국 추가 정보(사업자번호 · 통신판매업 번호 · 신고 기관) 다 채워짐 → 대시보드 알림은 옛 알림
- **11-14 오후 요청_05 (추가 요청/요청_05.docx) 3개 → 15번 AAB** `Kachi_Gun/Builds/kachizombie-1.0.15-15.aab` 63.8MB + `-debug.apk` · ① 설정 4번째 줄 **[화면 진동]** = `Fx.ShakeOn`(PlayerPrefs "Kachi.Shake" — 기기 설정이라 세이브 판 3 그대로 · 사용자가 말한 "진동" = 미사일 폭발의 CamShake, 폰 진동 코드는 없음) · 설정 창 +150 ② **스테이지·보스 알림(HUD.Banner)** = 맨 위 카피바라 그림 위 끝 + Config `Banner_Capy_Gap` 40 (보통 Toast 는 가운데 y 180 그대로) ③ **미사일 폭발 그림** Config `Missile_Fx_Scale` 0.55 (등급 폭발만 · 좀비 자폭 폭발은 그대로 · 피해 범위 그대로) · PlayTest 4줄 + 옛 보스 대사 검사를 "보스 대사 5줄 중 하나"로 → 237줄 errors=0 · aab_check 통과 · versionCode 15 · 권한·화면 목록 14번과 같음 · 출시 노트 = 남은_작업 #build15 [복사] · strings_collect 가 Speech_Lines 를 앎(말풍선 영어가 "안 씀"으로 밀리지 않게). **14번을 안 냈으면 15번만**
## ▶ 재개 메모 (2026-11-14 마무리 — 14번 AAB 구움 · 다음 = 사용자: 내부 테스트 14번 → 폰 확인 → 프로덕션 · push 는 사용자 몫(ahead 6, 자동 push 가 막힘))
- **11-14 14번 AAB 구움** `Kachi_Gun/Builds/kachizombie-1.0.14-14.aab` 63.8MB + `-debug.apk` · 들어간 것 = 출석 7일 · 같은 등급 합성 · 뽑기 D 등급 안내 · 다이아 첫 구매 2배(구매 확인 창 포함) · 말풍선 19개 · aab_check 통과 · versionCode 14 · 권한·화면 목록 13번과 같음 · 시험 233줄 errors=0 · 출시 노트 = 남은_작업 #build14 [복사]. 13번을 아직 안 냈으면 건너뛰고 14번만. **다음 = 사용자: 내부 테스트 14번 → 폰 확인(출석 7칸 · 합성 · 첫 구매 2배 시험 결제) → 프로덕션**
- **11-14 말풍선 대사 19개 추가** (완료 문서/말풍선_대사_추천.html 체크 · 의견 6개 반영): 가끔 11 · 보스 3 · 클리어 2 · 지금 대사에 받아치기 3 → 표 84줄 · 영어 · 주아 글꼴에 '…' 없음 → '...' (PlayTest 에 글꼴 글자 검사 줄) · 도구 tools/speech_add_1111.py (config() 는 --config 줄 때만) · 11-14 Unity 닫고 시험 233줄 errors=0 (클리어 말풍선 검사를 "클리어 대사 3줄 중 하나"로 고침 · 구매 확인 창 캡처 17a1·17a3 · 말풍선 캡처 20a 눈으로 확인)
- **11-14 요청 4개 반영(빌드 전)**: ① 출석 7일 100·200·300·500·700·1,000·1,500 (Config Attend_Days 7 · Attend_Gems_4~7, 창 두 줄 · 7일차 넓은 칸) ② 같은 등급이면 종류가 달라도 합성(Config Merge_Same_Grade 1 · 0 = 예전) ③ 총알 관리 창 "※ 뽑기는 무조건 D 등급 총알만 나옵니다" ④ 다이아 상품 3개 상품마다 첫 구매 1번 2배(Config Gem_First_Mul 2 · 기록 = iapOnce "first2x:ID" → 세이브 판 3 그대로) + 상점 줄 리본 "첫 구매 2배"·별 "x2"·설명 "500 → 1,000" · 시험 230줄 errors=0. 사용자 추가: 구매 확인 창도 첫 구매면 2배 글 → 산 뒤 기존 글(Iap.Desc · ConfirmText, 폰은 확인 창 없이 바로 구글 결제창) — 11-14 시험 통과. **다음 = 14번 AAB 굽기(사용자 결정)**
- **11-13 밤 13번 AAB 구움** `Kachi_Gun/Builds/kachizombie-1.0.13-13.aab` 63.8MB + `-debug.apk` · **12번은 프로덕션 통과**(사용자) · 13번 = 분대 3마리 화면 높이 5% 아래로(사용자 "신규 상품 아이콘이 위 카피바라 머리를 가림" → 0.025 → "조금만 더" 0.025) · Player_Base Leader/Sub1/Sub2_Screen_Pos y 0.562/0.435/0.690 · aab_check 통과 · versionCode 13 · 권한·화면 목록 12번과 같음 · 시험 errors=0 · 출시 노트 = 남은_작업 #build13 [복사]. **다음 = 사용자: 내부 테스트 13번 → 폰에서 겹침 확인 → 프로덕션**
- **11-13 저녁 12번 AAB 구움** `Kachi_Gun/Builds/kachizombie-1.0.12-12.aab` 63.8MB + `-debug.apk` · aab_check 통과 · versionCode 12 · 권한·화면 목록 11번과 같음 · 출시 노트(한 95 · 영 167) = 남은_작업 #build12 [복사]. 굽기 전 고침(사용자 "강조 5초 정도만 · 72시간 뒤 상점 탭에만"): `HUD.TickStarter` 강조는 나타난 뒤 Config `Starter_Fx_Time` 5초(끝 0.5초 잦아듦 → 멈춤, 다시 나타나면 또 5초) · `SaveData.starterSeenAt`(홈에 처음 보인 시각) + `Starter_Home_Hours` 72 지나면 홈 아이콘 숨김(켜 둔 채로도) · 상점 줄은 그대로 · 세이브 판 3 그대로(아직 안 나감) FieldSig 861651913 · 시험 215줄 errors=0(캡처 17e0b 멈춤 · 17e0c 72시간 뒤 상점). **다음 = 사용자: 상품 starter_ss_missile 활성 확인 → 내부 테스트 12번 → 폰 시험 결제 → 프로덕션**
- **11-13 밤 Chrome 확인**: 12 (1.0.12) 프로덕션 "전체 출시 시작" 검토 중(빠른 검사 중 · 관리형 게시 꺼짐) · 상품 starter_ss_missile 활성(174개국) · **대한민국 가격이 KRW 1,000(표·출시 노트는 990원)** → 폰엔 스토어 가격 ₩1,000 이 보임. → 사용자 "990원으로 맞춰" → 다시 열어 보니 **이미 KRW 990 · 사용 가능**(저장할 변경 없음) — 표 · 출시 노트와 같아짐
- **11-13 밤 구글 애즈 "계정 일시중지됨"** (Chrome): 사유 = **광고주 인증 미완료**("광고를 다시 게재하려면 광고주 인증을 완료하세요") · 저녁부터 노출 0 = 광고 안 나감 · 캠페인은 켜진 채 · 30일 합계 클릭 162 · 노출 4.61천 · ₩1.83만 · 할 일(관리 › 정책 › 계정 › 광고주 확인) = ① 조직에 관한 질문(5분) → ② 문서 제출(5분) · 검토 1~10일 · EU 정치 광고 질문(아니요) · 광고 자금 출처 질문(선택) — 사용자가 직접(신분증 · 사업자 서류). 정책 내역 = 신청 기록 없음
- **11-13 밤 다시 확인 → 광고주 인증 끝(같은 날)**: 계정 › 광고주 확인 "완료된 작업" 5개(조직 질문 · 대행사의 서류 · 고객의 문서 · EU 정치 광고 없음 · 비용 지불 주체 — 모두 11-13) · 빨간 "계정 일시중지" 줄 사라짐 · 캠페인 상태 **"운영 가능(학습 중) · 입찰 전략 학습 중"** · 클릭 162 → 163(다시 나가는 중) · 30일 합계 전환(설치) 26 · 전환당 ₩703 · 비용 ₩18,281
- **11-13 저녁 새 상품 SS급 미사일탄 990원(1회 한정)** — 사용자 "초반에 빠르게 정착할 상품" → Shop 표 Index 3 `starter_ss_missile` · KRW 990 · Reward **`Bullet:55`**(새 규칙: Bullet:총알 코드) · 구글엔 영구 상품(NonConsumable) · `SaveData.iapOnce`(산 1회 한정 ID) · `pendingBullets`(넣을 칸 없으면 기다림 → `GameManager.Notify` 가 빈 칸에 넣음) → **세이브 판 3 · FieldSig 3210282614** · 지급 = 빈 장착 칸(동료 +1) → 인벤토리 → 기다림 · weaponUnlocked 켬 · 되살리기도 총알 줌(보너스 다이아 없음) · 상점 "구매 완료" · 시험 210줄 errors=0(새 6줄 · 캡처 17e · 17f) · 시뮬(4h 무광고): 챕터 15 58일 → 4.5일 · 150챕터 1440 → 1412일 — 조정은 마지막. **다음 = 사용자: Play Console 인앱 상품 만들기(남은_작업 #starter) → "12번 구워줘" → 1.0.12 · 코드 12** · **같은 날 홈 화면 아이콘**(사용자 "상점 열리면서 아이콘 노출 · 터치하면 구매"): `HUD.starterBtn`(이름 Starter) 미션 아래 y -512 · 그림 = 표의 총알 종류 아이콘 + 등급 글자 · 아래 가격 · `RefreshStarter`(스테이지 · 상점 열림 · 안 삼 · CanSell) · 누르면 `Iap.Buy` · 시험 212줄 errors=0 · 캡처 17e0_starter_icon → **같은 날 다시**(사용자 "단 1번 · 1회 구매 · SS 총알 지급 · 노출될 때 강조 강하게" — 그림 파일은 없어 글자 요청으로 봄): `HUD.BuildStarter`(묶음 이름 Starter · 따로 Canvas + GraphicRaycaster · 누르는 판 StarterBtn) · 새 그림 Kit/ribbon_red · burst_red · tile_gold · tile_flash(`doodle_ui.py`) · 글자는 얹음(영어 Only once! · One time · Get {0} Ammo) · `TickStarter` 강조(나타날 때 튀어나옴 · 금빛 · 고리 · 통통 · 1.6초 번쩍 · 리본 · 별) · 시험 213줄 errors=0 · 캡처 17e0a(나타나는 순간) · 17e0
- **11-13 구글 애즈 Chrome 확인 — 광고 나가는 중**: 어제(11-12) 노출 1 · 비용 0 → **오늘(11-13 오후까지) 노출 1,075 · 클릭 43(CTR 4.00%) · 비용 ₩4,351 · 전환(설치) 4 · 전환당 ₩1,088** · 상태 "운영 가능(학습 중) · 입찰 전략 학습 중" · 목표 "다운로드" 운영 중 · 알림 = 프로모션 코드 적용(₩60만 지출 → ₩60만 크레딧) · 전화번호 공유(영업 안내, 빨간 ! 이지만 문제 아님) · 채널 우선순위 팁 → **광고주 인증 요청 아직 없음** · 숫자는 실시간 아님(몇 시간 늦음) · 학습 기간 1~2주는 값 흔들림, 예산·소재 손대지 않기
- 사용자 "10번 출시 완료" → 확인: 비로그인 스토어 페이지 1.0.10 · "인앱 구매" · "광고 포함" · Cachisi · 업데이트 11-12 / Chrome: Play 게시 개요 검토 중인 변경 없음 · 최근 게시일 11-12 / 구글 애즈 캠페인 "일시중지됨 · ₩30,000/일 · 모든 광고그룹 검토 중 · 입찰 전략 학습 중" · 알림 없음(광고주 인증 요청 아직 없음)
- **11-12 20:25 11번 AAB 구움** `Kachi_Gun/Builds/kachizombie-1.0.11-11.aab` 63.7MB(5.8분) + `-debug.apk` · aab_check 통과 · bundletool versionCode 11 · 권한 10번과 같음 · 새 activity = PlayCoreDialogWrapperActivity(업데이트 라이브러리) · dex 에 AppUpdateManager · 쿠폰 표 들어감 · 출시 노트(한 147 · 영 268) = 남은_작업 #build11 [복사]. **다음 = 사용자: 내부 테스트에 11번 → 폰에서 쿠폰 · 다이아 부족 확인 → 프로덕션** (옛 판 스크래치 남은_작업_정리_before_1112f.html)
- **11번에 들어간 것**: ① 경고 줄(e8ae44a) ② **새 버전 알림** — 구글 앱 내 업데이트 라이브러리 `com.google.play.appupdate` 1.8.5(OpenUPM, scope com.google.play · gradle app-update 2.1.0 + core-common 2.0.4) · `Core/AppUpdateCheck.cs`: 켤 때 한 번 Play 에 물어 업데이트가 있으면 다른 창이 다 닫힌 뒤 [업데이트] 창 → `market://details?id=…` · Play 에서 설치한 앱에서만 답 옴(내부 테스트 트랙 · 개발용 APK 는 안 뜸) · 폰 로그 `[Update]` ③ **다이아 부족 창** — 코스튬 · 보급품을 살 때 모자라면 구매 확인 대신 "다이아 부족 · 필요/보유 · [상점으로]" → 상점(다이아 줄이 보임). 뽑기 · 총알 강화 · 골드 상자는 그대로 토스트. ④ **쿠폰** — 설정 [쿠폰] 줄 → 쿠폰 창(번호 칸 · [사용]) · 표 `Table/Coupon.xlsx`(Coupon_List: Code · Reward_Type Gems/Gold · Reward_Value · Start/End_Date) · **KACHI2000 = 다이아 2,000**(기간 없음) · 대소문자·띄어쓰기 무시 · 같은 쿠폰은 세이브(클라우드)마다 한 번(SaveData.coupons → **세이브 판 2** · FieldSig 2593409011) · 서버 없음 = 새 쿠폰은 업데이트에 실어야 함 BuildAab.ResolveBatch(라이브러리 정리만) · 빌드 전 점검에 app-update 줄 · 시험 197줄 errors=0 · 안드로이드 컴파일 두 판 성공
- **진행 복구 방식 = 사용자 "나중에 생각해 보고 결정"** (안: ① 클라우드 예비 칸(하루 돌림 + 덮기 직전 판) · 서버 없음 ② Cloudflare 운영 서버 + 운영툴 페이지(고객 번호 · 날짜별 세이브 · 복구 · 보상 우편 · 시험 계정 초기화) — 방침 · 데이터 보안 답 바뀜). 지금은 서버 없음 · 클라우드 칸 하나 → 덮인 진행은 못 되살림. 우선 경고 줄만 넣음(e8ae44a · 고르기 확인 · [불러오기] 확인 창 · 11번부터 폰에)
- **11-12 11번(1.0.11) 스토어 공개 확인**(비로그인 curl: 버전 1.0.11 · 업데이트 2026-11-12 · 인앱 구매 · 광고 포함 · Cachisi · 새로운 기능에 쿠폰 줄 + "KACHI2000" — 사용자가 노트에 번호를 넣음) → **캠페인 켜짐 확인(Chrome)**: 카피바라vs좀비_한국_설치 녹색 점 · "운영 가능(학습 중) · 입찰 전략 학습 중" · Ad group 1 "운영 가능"(검토 끝) · ₩30,000/일 · 결제 잔액 ₩600,000 · 노출·비용 아직 0 · 알림은 채널 우선순위 팁 하나뿐(광고주 인증 요청 없음) · **같은 밤 다시 점검(Chrome)**: Play 프로덕션 "11 (1.0.11) Google Play에 제공됨 · 11-12 오후 8:54"(단계 출시 % 없음 = 전체) · 게시 개요 검토 중인 변경 없음 · 권장 조치 R8 하나(출시 안 막음) · 버전 안정성 데이터 아직 없음 · Play 알림 "Google Ads ₩60만 크레딧"(10-29) = 가입 혜택과 같은 것(₩60만 지출 시 ₩60만) · 구글 애즈 그대로 운영 가능(학습 중) · 노출 0 → **다음 = 다음 날 노출 > 0 확인 · g-link · g-conv · 2주 지켜보기(g-learn) → 12-01 쯤 w-report**
- **11-12 사용자 결정: 구글 애즈 캠페인은 11번(1.0.11) 프로덕션 공개 뒤 [사용 설정]** — 그때까지 일시중지 그대로. 순서 = 11번 내부 테스트 → 폰 확인 → 프로덕션 → 스토어 1.0.11 확인 → 캠페인 켜기 (가입 혜택 ₩60만 지출 기한 2027-01-11 · 하루 ₩3만이면 20일 → 11월 안에 켜면 넉넉)
- **재개하면**: ① 사용자가 테스터 아닌 폰에서 원화 5줄 · 조용한 로그인 확인(go-check ② ③) → ② 캠페인 **[사용 설정]**(g-camp, 사용자가 누름 · 시작일 11-12 라 바로 나감) → ③ g-link · g-conv(이번 주) → ④ 2주 지켜보기 → 12-01 쯤 w-report. 남은_작업 "지금 할 일" 맨 위 표 · 옛 판 스크래치 남은_작업_정리_before_1112e.html

## ▶ 재개 메모 (2026-11-12 마무리 — 10번 프로덕션 검토 중 · 캠페인 일시중지)
- **오늘 끝난 것**: 앱 이전(Cachisi) · 라이선스 키 · Play 게임즈(App ID 667458878000 · 동의 화면 · 인증 정보 · 저장된 게임 · 게시) · 처음 켤 때 자동 로그인 · 개인정보처리방침 새 판 배포(0f381a0a) · 앱 콘텐츠(광고 예 · 데이터 보안 9유형 · 콘텐츠 등급 새 설문 → 게시됨) · 스토어 그림 · 설명 44종 · **모든 광고 제거 + 다이아 1000**(10번) · 9번 → 10번 내부 테스트 · 상품 5개 활성 · **폰 시험 결제 성공**(상품은 만든 뒤 약 2시간 뒤에 내려옴 · 지급 +500/+1000/+500 · 다시 설치 → 영구 상품 되살림 +0 · 클라우드 고르기 창 → 클라우드 = 진행 그대로) · 구글 애즈 가입 · 수동 결제 ₩600,000(혜택 2027-01-11 까지 ₩60만 지출) · **캠페인이 시작일 11-12 로 켜져 있던 것을 일시중지** · **10번 프로덕션 제출(검토 중 · 전체 출시)**
- **재개하면 먼저**: ① 10번 통과 확인(비로그인 스토어 페이지 1.0.10 · "인앱 구매") → ② 사용자에게 구글 애즈 캠페인 **[사용 설정]**(g-camp) → ③ 광고주 인증 요청 왔는지(요청 전엔 광고 나감 · 요청 뒤 기한 안에 안 하면 계정 일시중지) → ④ 2주 지켜보기(w-vitals · w-orders · g-learn) → 12-01 쯤 결과 보고(w-report)
- **나중**: d-cloud-fresh(다시 설치한 폰은 되살린 상품 때문에 고르기 창이 뜸 → 스테이지 처음이면 묻지 않고 클라우드) · 프로덕션 권장 조치 3개(넓은 화면 · R8) · 코드_점검 남은 8개 · 옛 계정 판매자 선언(r-trader-do "나중에")
- 폰 로그 보는 법: adb = `C:\Program Files\Unity Hub\6000.0.84f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe` (S23 · USB 디버깅 허용됨) → `logcat -s Unity` 의 `[Iap]` 줄
- 남은_작업_정리 키 그대로 kachigun-todo-1110 (CONFIRMED 로 오늘 끝난 것 아래로) · 앱 콘텐츠 답안 = `스토어 등록/앱_콘텐츠_답안.html`

## ▶ 재개 메모 (2026-11-12 낮 — 앱 이전 끝 · 9번 재료 대기)
- **11-12 밤 구글 애즈 Chrome 확인**(칸은 안 바꿈): 만들던 앱 캠페인 App-1 이 "캠페인 설정" 단계에 저장됨 · 결제 세부정보는 검토 다음 **맨 마지막**(결제 = 게시) · 위치 기본값 "모든 국가" → 대한민국 · **[설정 더보기] › 시작일** 있음(기본 오늘 → 11-17) · **타겟 설치당비용 체크가 기본으로 켜져 있음 → 풀기** · 설치 전환 이미 있음(11-11 생성) · HTML5 칸 보임 · Play 연결 = 계정 관리 › Play 앱 설정 › 연결된 서비스(아직 없음). 남은_작업에 "구글 애즈 화면이 문서와 다른 곳" 표(#ads-diff) + g-onboard/g-pay/g-camp-draft/g-link/g-conv/참고 표 고침 · g-yt3(새 주소 4개) · s-desc(공개 페이지 44종) CONFIRMED · 옛 판 = 스크래치 남은_작업_정리_before_1112d.html · 커밋 f4dbc26
- 사용자 "이전 끝났어" → **Chrome 확인**: kachigoogoo(Cachisi · /console/u/1/developers/8145464765433681010) 앱 목록에 카피바라vs좀비(앱 번호 4973745386467551429 그대로) + 불도깨비 · 대시보드 열림 · 스토어 개발자 이름 Cachisi(비로그인 curl: FIBE 0번) · 프로덕션 "활성 · 8 (1.0.8) · 설치 18" · [새 버전 만들기] 눌림 · 권장 조치 3개(더 넓은 화면 2 · R8 — 출시 안 막음, 9번 뒤) · **AdMob 카치건 "준비됨" · Google Play 연결됨**(r-admob 끝)
- **13:30 라이선스 키 받음**(사용자 파일 이름 오타 googel_ → google_ 로 바꿈 · 392자 RSA 공개 키) → `SetKeyFromFileBatch` → GooglePlayTangle 커밋 · 결제·광고 점검 [OK] 3줄
- **13:45 Play 게임즈 App ID `667458878000`** (사용자 · 클라우드 프로젝트 Kachizombie) → 새 도구 `Editor/GpgsTools.cs` (`SetupBatch` = 플러그인 PerformSetup 배치 · 메뉴 카치건 > Play 게임즈 점검) → PlayGamesSettings mAppId · 매니페스트 APP_ID `667458878000`(6 = "6") · GooglePlayGameSettings.txt · Gvh 설정 2줄 · 점검 [OK] 5줄 · GPGSIds.cs 는 안 생김(쓰는 곳 없음)
- **9번을 막고 있는 것 (사용자)**: ① ~~라이선스 키~~ 끝 ② ~~App ID~~ 끝 → **남은 것 = ③ p-scope9 결정 하나**
- **11-12 17:40 결제 상품이 게임에서 안 보임 — 구글 쪽 지연 대기 중**: 10번 내부 테스트(16:50) · 상품 5개 활성(Chrome) · 폰 S23(USB 디버깅, adb = Unity SDK platform-tools) 로그: 1.0.10 Play 설치 · "[Iap] 스토어 연결됨" → "상품 정보 실패 5개: could not retrieve any products"(17:10~17:37 9번 · Play 스토어 캐시 지운 뒤도). 같은 폰 · 같은 설치 계정 불도깨비는 "상품 3개" 정상 · IAP 5.4.4 / Billing 9.0.0 같음 · 대한민국 KRW 9,900 사용 가능 → 새 상품 전파 지연으로 봄(공식 시간 없음). 사용자 "2시간 후 다시" → **재개하면: adb 로 게임 켜고 `logcat -s Unity` 의 [Iap] 줄 확인 → 상품 N개면 p-test(모든 광고 제거 시험 결제 · 다이아 +1000 · 클라우드)**. 오래(하루) 안 풀리면 다른 원인 찾기
- **11-12 16:40 10번 AAB (1.0.10)** — 사용자 "모든 광고 제거 구매 시 다이아 1000" → Shop.xlsx remove_all_ads Bonus_Gems 0→1000 · 설명 "광고 없이 바로 보상 + 다이아 1000" · String 영어 "Rewards without ads + 1,000 gems"(표 백업 스크래치 table_before_1112) · 코드는 그대로(Iap.Grant 가 영구 상품에도 보너스 · restore 땐 0) · PlayTest 2줄 → 190줄 errors=0 · 9번은 이미 내부 테스트(16:16)라 **ProjectSettings 버전 10 / 1.0.10** 으로 올려 구움 · aab_check 통과 · 권한 9번과 같음 · Unity 배치가 csv 5개 반올림 차이 → git checkout. 남은_작업: 상품 표 설명 "다이아 1,000개" · 출시 노트 1.0.10(한 300 · 영 481) · p-internal "10번 올리기". **프로덕션 = 10번**
- **11-12 16시 9번 AAB 끝**: `Kachi_Gun/Builds/kachizombie-1.0.9-9.aab` 63.6MB(5.5분) + `kachizombie-1.0.9-9-debug.apk`(테스트 광고 · 개발용 키) · 시험 188줄 errors=0 · 영어 화면(설정 Cloud Save 줄 · 상점 KRW 5줄) · aab_check 에 **Play 게임즈 APP_ID 줄 추가**(GAMES_APP_ID) → 통과 · bundletool: versionCode 9 · 1.0.9 · BILLING · games.APP_ID "667458878000"(불도깨비와 같은 꼴) · 권한 10개 8번과 같음 · 서명 CN=FIBE(업로드 키) · 8번 AAB 백업 = 스크래치 aab_before_9/ · 출시 노트(한 287자 · 영 466자)는 남은_작업 p-release [복사]. **다음 = 사용자: 내부 테스트에 9번 → 상품 5개 → 폰 시험 결제 · 클라우드**
- **11-12 저녁 사용자 체크 11개 Chrome 확인 → 남은_작업 다시**: PGS 게시 끝(4/5 · 저장된 게임 사용 · 출시됨) · 앱 콘텐츠 주의 필요 0 · 광고 예 · 데이터 보안 9유형(요약 "6가지" = 묶음 수) · 콘텐츠 등급 새 설문(한국 전체이용가) · 게시 개요 검토 중 6줄(스토어 그림 3 + 앱 콘텐츠 3) · **p-scope9 = "1번 같이 넣기"(9번 = 지금 코드 그대로)** · s-icon 은 그림만 → 설명 글 "12종"이 남아 새 항목 **s-desc**(9번 프로덕션 날) · r-trader-do "나중에". CONFIRMED += p-pgs · p-forms · p-scope9 · 옛 판 스크래치 남은_작업_정리_before_1112c.html. **다음 = 9번 AAB**
- **11-12 개인정보처리방침 배포 끝**(사용자 "배포해도 돼") — wrangler 4.156.0 (npx 캐시 32026684e21afda6) `D:\00 Survival\server` 에서 deploy · 버전 0f381a0a · /kachigun-privacy 200(Cachisi 3 · FIBE 0 · 11월 12일 · 클라우드 절) · /privacy · /admin 200. **D:\00 Survival 저장소는 다른 커밋 안 된 변경이 있어 server/src/kachigun-privacy.html 은 커밋 안 함**(원본은 Final_Game 쪽 커밋됨)
- **11-12 오후 앱 콘텐츠 답안 새로** `스토어 등록/앱_콘텐츠_답안.html`(키 kachigun-appcontent-1112): Chrome 으로 카치건 앱 콘텐츠(주의 필요 = 콘텐츠 등급 새 설문 · 조치됨 10개) + 불도깨비 데이터 보안(9유형 · 이름 창 = 수집·선택·앱 기능+계정 관리) · 불도깨비 등급 요약(사람 이외 대상 폭력 세부 7 · 디지털 구매 · 무작위 → 한국 전체이용가) 읽고 씀. **발견: 광고 선언이 "광고 없음"(이전 때 초기화로 보임) → 오늘 "예"로** · 판매자 상태는 11-09 에 이미 "적용됨"(m-trader 끝) · 데이터 보안 계정 답 = "계정 만들기 허용 안 함 + 외부 계정 로그인 예"(삭제 URL 필수로 뜨면 확인 — 확인 못 함). 옛 게임설정_답안.html 맨 위 "옛 판" 안내
- **11-12 15시 Play 게임즈 Chrome 확인**: Cloud 프로젝트 `kachizombie-514504` · OAuth 동의 화면(브랜딩 /kachigun-privacy · 범위 games·games_lite·drive.appdata · 프로덕션 단계 · 외부) ✔ · Android 클라이언트(SHA-1 AB:9A… = 앱 서명 키 · 업로드 키는 C1:61…) ✔ · 인증 정보 1줄 "임시" · 속성 다 채움 · **✘ 저장된 게임 "사용 안함" → 사용자에게 "사용"으로 바꾸라 함** · **✘ PGS 게시 [출시] 안 누름** · 테스터 kachigoogoo 만(zkfpf1 추천) · 게시 개요 보낸 변경 없음 = p-forms · m-trader 아직. 남은_작업 "지금 할 일" 다시 · 끝난 것 맨 아래 · 옛 판 스크래치 남은_작업_정리_before_1112b.html ② Play 게임즈 서비스 만들기 → App ID 숫자 ③ **결정 p-scope9 = 새 좀비 44종·말풍선을 9번에 같이 넣을지** — 내 추천을 **"같이 넣기"로 바꿈**(코드 점검의 클라우드 고침이 새 좀비 코드 위에 올라가 "결제만"은 골라 옮겨야 함 → 더 위험 · 하루 더). 답 오기 전엔 굽지 않음
- **미리 한 것**: (1) 9번용 **처음 켤 때 자동 로그인** — `CloudSync.AutoStart` 가 연결한 적 없는 기기도 한 실행에 한 번 조용히 로그인 → 되면 `SetLinked` + 맞추기 · 안 되면 그대로(`autoTried` · `CloudAuth.AutoLoginAllowed` — 에디터는 `SimulateAutoLogin` 꺼 둠: 가짜 로그인이 늘 성공해 다른 시험에 끼어들어서) · PlayTest 새 6줄(안 됨 → 조용히 · 한 번만 · 됨 → 연결·올림 · 새 폰 → 클라우드 진행 받음, `ResetCloudKeepData`) → **188줄 errors=0** · 안드로이드 컴파일 (2) **개인정보처리방침 새 판 파일**(`스토어 등록/개인정보처리방침.html` + `D:\00 Survival\server\src\kachigun-privacy.html` 사본 — 그 저장소는 커밋 안 함): 개발자 카치(Cachisi) · 클라우드 저장(켤 때 자동 연결 · 끄는 법) · 구매 기록 · 삭제 · 국외 이전 표 · 영어 · 시행일 11-12 → **배포는 "배포해도 돼" 뒤**(시행일이 배포 날과 다르면 고칠 것). 옛 판 = 스크래치 개인정보처리방침_before_1112.html
- `남은_작업_정리.html` 키 그대로(kachigun-todo-1110, 46항목): "지금 할 일"·"지금 상태" 를 11-12 기준 · m-check 확인 3가지 끝(키만 남음) · 새 결정 항목 **p-scope9** · `CONFIRMED=['g-yt2','r-admob','m-wait','m-privacy-prep']`(안 건드린 칸은 체크된 것으로) · 옛 판 = 스크래치 남은_작업_정리_before_1112.html
- GPGS v2 는 켤 때 SDK 가 저절로 로그인을 해 봄(우리 코드는 결과만 읽음) → **프로필 없는 폰·처음 설치에서 창이 뜨는지는 확인 못 함 → 내부 테스트 9번으로 폰에서 볼 것** · 데이터 보안의 Play 게임즈 줄 "필수·선택"도 화면에서 같이 봄
- **재개하면**: "키 넣었어" → 파일 길이·모양만 확인(내용 찍지 않음) → `IapTools.SetKeyFromFileBatch` / App ID → PlayGamesSettings · 매니페스트 / p-scope9 답 → p-build9 순서대로(8번 AAB 백업 → 1.0.9-9 → aab_check + BILLING · APP_ID · 8번과 권한 비교 → 출시 노트 → 커밋·push)

## ▶ 재개 메모 (2026-11-12 아침 — 코드 점검 11개 고침, 9번 대기)
- 11-11 밤 "코드 전체 점검" → **`코드_점검.html`**(키 `kachigun-code-1111`) 19항목 → 추천 순서 1·2번 묶음 **11개 고침**(11-11 밤에 고치다 사용량 한도로 끊김 → 11-12 아침에 시험 다시·문서·커밋). 시험 **182줄 errors=0**(새 17줄) · 안드로이드 컴파일(실제·테스트 광고) 통과 · **폰 반영은 9번**
- 고친 것: **클라우드 비교**(`CloudSync.Compare` — savedAt 이 아니라 켤 때 세이브 시각 `loadedSavedAt` + 마지막으로 맞춘 클라우드 시각 `Cloud.Base`(PlayerPrefs) · 양쪽 다 했으면(SlackSec 150초) 고르기 창) · **세이브 판 번호**(`SaveData.Version` 1 · `ver` 칸 · 클라우드가 더 높은 판이면 `TooNew` 받지도 올리지도 않음 + 업데이트 안내) · 클라우드 응답 없음 20초 시간 초과(`TimeoutSec` · 통신 번호 op) · 세이브 값 정리(`Fix`: 음수·NaN → 0 · 없는 총알 번호·코스튬) · 되살리기 때 보너스 다이아 안 줌(`Iap.Grant(restore)`) · 광고 시작 전이면 버튼 누를 때 동의 확인 다시 · 다이아 쓴 뒤 2초 안 저장소(`SaveSoon`) · 방치 창 못 받은 시간 `offlinePendingSec` · 언어 바꿀 때 돈 · 끌던 그림 정리 · 숫자 InvariantCulture
- **세이브 칸을 더하거나 바꾸면**: `SaveData.Version` +1 · `FieldSig` 를 시험이 알려 주는 값으로 (안 하면 PlayTest "세이브 칸 지문" 줄이 실패)
- 남은 8개 = 9번이 나간 뒤(표 점검 · 옛 세이브 시험 · 오류 기록[고르기] · 화면 크기[폰에서 먼저 보고 고르기] · 올리기 간격) / 나중(파일 나누기 · 표 끝 계산 · 유럽 동의). 고친 11개는 문서 맨 아래 "끝난 것" · 옛 판 = 스크래치 코드_점검_before_1112.html
- 폰에서 확인할 것(9번 개발용 APK·내부 테스트): 비행기 모드로 처음 켬 → 인터넷 켜고 [광고] · 지우고 다시 설치했을 때 자동 백업이 세이브를 되살리는지 · 두 기기 번갈아 클라우드
- **재개하면**: 이전 완료 메일(11-12 예정) 왔는지 → "키 넣었어" → 9번. **9번 굽기 전에 꼭 물을 것 = 새 좀비 44종·말풍선을 9번에 같이 넣을지**(지금 main 엔 다 들어 있음). 남은_작업_정리(키 kachigun-todo-1110) 확인 대기 체크 = g-yt2 · r-admob

## ▶ 재개 메모 (2026-11-11 밤 — 말풍선 받아치기)
- 사용자 "랜덤 대화가 가끔은 대답도 하는 형식(배고프당 → 밥이라도 먹고 할까?) · 모든 대화엔 필요 없음 · 동료 없으면 답 없음" → Speech_Lines 에 **Reply_To 칸** + `Trigger=Reply` 줄 20개 (Who **Other** = 방금 말한 동료 말고 · **Back** = 처음 말한 동료가 다시 받아침 → 3마디: 껄껄껄! → 뭐가 그렇게 웃겨? → 그냥~) · 답 달린 대사 12개(가끔 9 · 보스 2 · 클리어 1), rand_2·4·5·7·9 는 혼잣말
- `Speech.SayLine/QueueReply/UpdateReply` · Config **Speech_Reply_Delay 1초**(두 풍선이 같이 보임) · **Speech_Reply_Chance 0.8**(답 달린 대사도 가끔은 혼잣말 — 1 이면 항상) — **사용자 확정 "80% 좋음, 유지"** · 동료 1마리면 답 없음 · 대화 중엔 가끔 대사 쉼
- 사용자가 표에 넣은 3줄(고되다. 고돼! · 우닫다다다닫 · 배고프당!)도 `speech_add_1111.py` 에 옮김(영어 포함) — 대사·답 원본은 이 도구, 표에 직접 넣으면 도구에도 옮길 것
- 시험 165줄 errors=0 (새 4줄) · 캡처 20d_speech_reply · 20e_speech_reply2 · 표 백업 = 스크래치 speech_before_1112/
- 폰 반영은 위 메모의 "9번에 같이 넣을지" 결정에 따라감

## ▶ 재개 메모 (2026-11-11 마무리)
- 오늘 한 것(아래 두 메모 + 이것): 새 좀비 32종·색 변형·배경 판·보스 6 순환(452ac28) → 한 스테이지 3~5종(9e6d822) → 요청_04 8개(59e607c) → 스토어 그림 다시(af7e3ea). 모두 push 끝, 시험 161줄 errors=0
- **스토어 그림** `스토어 등록/`: 스크린샷 8(`PlayTest.StoreTour` — 장마다 코스튬 새싹/해적/원시인 · 1번 11챕터 세모 나무 + 말풍선 · 2번 닻 선장 보스가 화면 안에 오면 찍음 · 4번 14-1 황폐 · 붉은 좀비) · 그래픽 이미지(`store_graphics.py` 해적 앞 + 원시인·새싹 뒤 + 좀비 기본·카우보이·요리사) · 설명 "좀비 44종 · 보스 6종". 옛 판 = 스크래치 `store_before/`
- 사용자가 Speech.xlsx 에 대사 3줄 직접 추가(조금 더 힘을 내! · 껄껄껄! · 카피바라는 귀엽다!!) → speech_add_1111.py LINES 에도 옮김(다시 돌려도 안 지워지게) · 영어 넣음
- 사용자가 Unity 에서 버전을 **1.0.9 / 코드 9** 로 올려 둠(마무리 커밋에 같이 넣음)
- **정할 것 (다음에 첫 질문)**: 지금 main 에 새 좀비 44종 · 3~5종 · 요청_04 · 말풍선이 다 들어 있음 → 9번(결제·클라우드)에 같이 넣을지, 9번은 결제만(이 변경 전 커밋에서 따로) 낼지. 내 추천은 "9번 뒤 업데이트"였음 — 같이 넣으면 9번 시험 범위가 커짐. 9번 빌드 전에 꼭 물을 것
- **사용자 몫**(남은_작업_정리 키 kachigun-todo-1110): g-yt3 유튜브 4개 다시(코스튬 섞은 판) · s-icon 스토어 그림·글 바꾸기 = 새 좀비 든 빌드가 나가는 날 같이(지금 8번엔 없음)
- 아직 안 한 것: 폰에서 ASTC 그림·색 셰이더·말풍선 확인(개발용 APK) · 방패 경찰 깨지는 규칙 · 산타(12월) · 밸런스(새 좀비 체력 x0.98·골드 x0.98 측정만)

## ▶ 재개 메모 (2026-11-11 저녁 — 요청_04 8개)
- `추가 요청/요청_04.docx` 8개 반영 (시험 161줄 errors=0):
  1. **앱 아이콘** 햇살 줄무늬(욱일기처럼 보임) 뺌 → 하늘 + 해 + 구름 2 + 반짝 점 (`doodle_art.py _icon_bg` → `python tools/doodle_art.py icon`, PowerShell) · `스토어 등록/앱아이콘_512.png` 도 복사 · 플레이어블 다시 · 옛 아이콘 백업 = 스크래치 `icon_before/`
  2. **스테이지 마디 네온**: 지금 마디 뒤 노란 빛(보스 = 빨강) + 네온 고리(`Art.Ring`) 숨 쉬듯 · 따로 Canvas
  3. **광고 영상** 장면마다 코스튬 새싹(3) → 원시인(6) → 해적 선장(17) (`PlayTest.AdTour` Dress) + 첫 장면 말풍선 → `RunAd` → `ad_video.py` 4개 다시. 11-10 에 올린 유튜브 4개는 옛 판 → 남은_작업 **g-yt3** · 스토어 아이콘 올리기 **s-icon** 추가
  4. **눌러서 강화!** 38 금색 → 54 빨강 · 외곽선 5
  5. **해금 알림** 1.8 → 3.5초(Config Unlock_Toast_Time) + 열린 버튼 뒤 빛 + 앞 네온 고리 + 통통(Unlock_Glow_Time 6초) — `HUD.CheckUnlockFx` 가 잠김→열림 순간을 봄(다이아로 여는 총알도), GameManager.CheckUnlocks 는 지움 · 버튼 PressFx 는 그동안 끔
  6~8. **말풍선** `UI/Speech.cs` + 표 `Table/Speech.xlsx`(Speech_Lines: Trigger Clear/Boss/Random · Who Leader/Any · Weight, 영어는 String 표, `tools/speech_add_1111.py`) · 그림 Kit/bubble(9분할 7) · bubble_tail (흰 바탕 + #1c110a 선, `doodle_ui.py bubble`) · 스테이지 클리어 = 리더 "스테이지 클리어!" · 보스 등장 = 리더 · 싸우는 중 15~30초마다 아무나(다른 풍선 있으면 쉼) · 머리 오른쪽에 띄움(위 동료를 안 가리게) · Config Speech_Random_Min/Max · Speech_Show 2.2
- 캡처: `Logs/PlayTest/20a_speech_clear · 20b_speech_random · 20c_unlock.png`

## ▶ 재개 메모 (2026-11-11 — 새 좀비 32종 · 색 변형 · 배경 판 · 보스 6마리)
- 사용자 의견(완료 문서/좀비_추가_시안.html 키 kachigun-zombie-1111 · 좀비_추가_제안.html 키 kachigun-zombie-idea-1111) 대로 게임에 넣음:
  - **그림**: 요청_03 12종(doodle_art.py zombies_new) + 제안 체크 20종(`tools/doodle_zombies2.py`, `doodle_art.py znew2`) · 뼈대 rig_gen.py ZOMBIE_RIG · 스키·강시 = robe(다리 붙음, 흔들림 `robeK`→ anim R)
  - **표**: `tools/zombie_add_1111.py`(다시 돌려도 같음) → Zombie(Biome·Move·Effect 칸, 일반 38 · 보스 6) · Stage Boss_Id 6챕터 순환(ogre→jason 하키 좀비→pharaoh→yeti→captain→gasgiant) · Boss_Dungeon 레벨마다 같은 순환 · Chapter_Summary Zombie_Tint(초록→붉은→푸르딩딩→보라)·Map_Sprite · Config 7개(Zombie_Biome_Mul 1.5 · Zombie_New_Mul 3 · Zombie_New_Chapters 5 · Zombie_New_From 6 · Tint_Chance 0.8 · Drum_Blast_Mul 3 · Drum_Blast_Radius 1.8) · String 영어 이름. 새 좀비 처음 나오는 챕터 6~60(2챕터마다, 배경 좀비는 그 배경 챕터)
  - **코드**: 색 변형 = SpriteFlash 셰이더(색 번호를 SpriteRenderer.color.g 에 숨김 `Art.TintColor`, **Linear 색 공간이라 감마로 되돌려 읽음** — 첫 판은 붉은→푸른 버그) · `GameManager.ZombieWeight/PickTint` · 드럼통 `Zombie.Blast` · 강시 `HopPose` · 스키 숙임 · `Field.SetMap` · 표 끝 너머 보스 순환 · HUD 보스 아이콘 = 그 보스 · 안드로이드만 좀비·맵 그림 ASTC 4x4(`ArtImport` 버전 2 — 44종 x 4.2MB 메모리 → 1/4)
  - **배경 판**: `doodle_art.py maps` → side_map(기본, 그대로) · _waste(황폐, 붉은) · _pine(세모 나무, 푸르딩딩) · _dead(죽은 나무, 보라)
  - 시험 154줄 errors=0 (새 11줄: 그림·뼈대 32 · 보스 순환 · 비중 · 색 번호 · **화면 픽셀 색조** · 드럼통 · 강시/스키 · 배경 판) · 캡처 19e~19h
  - 방패 경찰 = 그림만(깨지는 규칙은 나중, 결정 ②) · 산타 = 12월 업데이트로 · 밸런스 영향(1~150 평균) 좀비 체력 x0.99 · 골드 x1.02 → 조정은 마지막에
  - `좀비_정리.html` 44종으로 다시(tools/zombie_sheet.py) · 시안·제안 문서는 완료 문서/
  - **11-11 추가 (사용자: "마지막 스테이지에 모든 좀비가 나오면 정신없다 → 최소 3 ~ 최대 5종")**: `GameManager.StageKinds(chapter, 스테이지 번호)` 가 스테이지마다 3~5종을 비중대로 골라 둠(다시 와도 같음 · 그 챕터 첫 등장 좀비는 꼭) → `PickZombie(chapter, key)` 는 그 안에서만 · 도전 모드는 key 100000+챕터 · 돈가방은 종류 수에 안 세고 원래 확률(Config Treasure_Outside_Kinds 1, 0 이면 3~5종 안에 들어야) · Config Stage_Kinds_Min 3 / Max 5 · 시험 1줄 바꿈(750 스테이지 모두 3~5종 · 37종 다 나옴) · 체력 x0.98 · 골드 x0.98 (센 좀비가 덜 섞임)
- **폰 반영 = 9번(결제) 뒤 업데이트 추천**(9번은 이전·결제만 담아 문제 원인 찾기 쉽게) — 사용자가 같이 넣자고 하면 9번에
- 다시 그리기: PowerShell `python tools/doodle_art.py znew2 [이름]` → `python tools/rig_gen.py <이름>` → 배치 시험 · 표 = zombie_add_1111.py → xlsx2csv → Challenge·Gold_Upgrade·Stage_Table 반올림 차이 되돌리기(Stage 는 Boss_Id 칸만 남김)

## ▶ 재개 메모 (2026-11-10 — 스토어 공개 · 앱 이전 신청 · 문서 정리)
- **11-10 스토어 공개 확인**(비로그인으로 페이지 열림 · 개발자 FIBE) → 사용자가 **앱 이전 신청 · Cachisi 수락 끝**(Chrome 확인: 대기 중 · 새 개발자 계정 8145464765433681010 · 앱 com.zkfpf.kachizombie 하나 · 이유 "결제 프로필에 문제가 있음" · 관계 "동일한 모회사에서 소유함") → 구글 처리 영업일 2일(~11-12)
- 다음: 이전 완료 메일 → 라이선스 키를 키 보관\google_play_license_key.txt → "키 넣었어" → ④ 9번. 그 사이 AdMob 스토어 연결 · 구글 애즈 앱 추가(결제 전까지)
- **9번에 같이 넣을 것(11-10 사용자 "이전 끝난 후 한번에")**: 클라우드 저장 = 처음 켤 때 구글 계정 조용히 자동 로그인 → 성공하면 저절로 연결·자동 저장(지금은 설정에서 직접 연결해야만 저장 — 안 하고 폰 바꾸면 진행 잃음). 실패하면 지금처럼 설정에서 연결. 코드는 지금 안 고침
- **11-10 밤 남은_작업_정리 다시 짬(새 키 `kachigun-todo-1110`, 43항목)** — 사용자 "이전 완료 예정 11-12 기준": ① 11-10~11 이전 기다리는 동안(유튜브 4개 · AdMob 연결 11-11 · 애즈 앱 추가 · 8번 플레이 · 개인정보처리방침 새 판 미리) ② 11-12 이전 끝(라이선스 키 · Play 게임즈 App ID · 앱 콘텐츠 · 판매자 상태 · 방침 배포) ③ 11-13 9번 → 내부 테스트 · 상품 · 시험 결제 + 애즈 결제(혜택 60일 ~2027-01-12) · 11-14 9번 프로덕션 ④ ~11-17 서비스 시작 = 캠페인 ⑤ 2주 → 12-01 결과 보고. 결정 7개(g-text "모두 다 씀" · p-cloud9 추가) · 8번·이전 신청까지는 "끝난 것" · 옛 판 = 스크래치 남은_작업_정리_before_1110.html
- **11-10 21:50 남은_작업_정리 상세 판**(사용자 "상세하게 정리") — 키·항목 43개 그대로(`kachigun-todo-1110`), 항목마다 준비물 → 순서 → 끝난 표시 → 막히면 · 새 절: 지금 할 일 5개 · 흐름(무엇이 무엇을 기다리나) · "저에게 이렇게 말씀해 주세요"(방침 준비해줘 / 키 넣었어 / App ID / 배포해도 돼) · 밀릴 수 있는 곳 · 계정·번호 모음. Play Console 순서는 불도깨비 `스토어 등록/인앱결제_붙이기.html`(11-06 실제 화면) 기준. 상품 5개 설명을 Play Console 용으로 길게 다시 씀(게임 표는 그대로). p-forms 를 9번보다 먼저(11-12) 보내라고 추천(불도깨비는 같이 보내 검토 하루 넘음). 데이터 보안의 "계정 생성·삭제 요청" 답은 확인 못 함 → 그 화면에서 같이 봄. 옛 판 = 스크래치 남은_작업_정리_before_1110b.html · todo_checks.py 는 `<li data-id="…">` 뒤에 다른 속성이 있으면 못 읽음(항목 id 는 안쪽 `<b id>` 에)
- **문서 정리 규칙(사용자 요청)**: 다 끝난 문서 → `완료 문서/` · 일부만 끝나면 끝난 절을 맨 아래 "끝난 것" 접기 — 루트 CLAUDE.md "문서 정리 규칙". 이번에 14개 옮김 + 게임설정_답안(옛 광고·데이터 보안 답·테스트 트랙)·스토어_등록정보(첫 출시 노트) 아래로. 옛 판 = 스크래치 docs_before_1110

## ▶ 재개 메모 (2026-11-09 오전 — 프로덕션 승인 · 8번 AAB)
- **11-09 프로덕션 신청 승인**(사용자 "승인완료 되었어 8번 구워줘") → **`Kachi_Gun/Builds/kachizombie-1.0.8-8.aab`** (버전 코드 8 · 1.0.8 · 59.8MB · 4.9분) · aab_check 8항목 통과 · uses-permission 7번과 같음 · 시험 143줄 errors=0 · 개발용 APK `kachizombie-1.0.8-8-debug.apk`
- 8번 준비: 설정 [클라우드 저장] 줄은 `CloudAuth.Configured`(Play 게임즈 App ID) 있을 때만 · 없으면 [게임 종료] 한 칸 위 · 창 920 (`MenuPopups.SettingsPopup`) · Unity 가 11-08 만든 GPGS 파일(PlayGamesSettings.asset 빈 AppId · GooglePlayGamesManifest.androidlib · games-v2·nearby) 커밋해 넣음
- **빈 APP_ID 로 켜질 때 멈춤?** games-v2 22.0.0 은 `PlayGamesInitProvider` 로 켤 때 저절로 초기화 → javap 로 보니 APP_ID 를 `Long.parseLong` 하는 곳(appshortcuts.zzt)이 NumberFormatException 을 잡음 → 멈추지 않을 것으로 봄. APK 안 값 = "" . **폰 확인은 비공개 트랙 업데이트로**(개발용 APK 는 서명이 달라 7번을 지워야 함)
- 출시 노트 8번 = 남은_작업_정리 r-up8 [복사] 상자(한국어 197자 · 영어 320자) · 체크 흐름 바뀜: 체크 = 취소선 "확인 대기" → 내가 확인 → `CONFIRMED=[...]` 에 넣어 아래로
- **사용자 차례**: r-up8 비공개 트랙에 8번 → 폰에서 켜짐·광고·세이브 → r-release 프로덕션 8 ([프로덕션 트랙으로 출시 시작] · "8 (1.0.8) 전체 출시" 줄 확인)

## ▶ 재개 메모 (2026-11-08 밤 — 문서 하나로 합침 · 구글 애즈 · 광고 소재 다시)
- **`남은_작업_정리.html` 새 키 `kachigun-todo-1109`(49항목)** = 남은 작업 + 출시_일정 + 구글애즈_준비 를 날짜 순서 하나로: 최적 일정표(① 11-09~13 승인 대기 · ② ~11-14 8번 → 비공개 → 프로덕션 · ③ 스토어에 보인 날 AdMob 연결·이전 신청·애즈 앱 추가 · ④ ~11-19 이전 끝 → 9번·상품·시험 결제 + 애즈 결제·광고주 인증·Play 연결(캠페인은 꺼 둠) · ⑤ ~11-27(금) 서비스 시작 = 캠페인 켜기 · ⑥ 2주 지켜보기 → 12-11 결과 보고) · 결정 5개(r-prep8 · m-admob · p-budget · p-fb · r-trader) · 참고 표(애즈 설정 · 문구 · 상품 5 · 소재). `구글애즈_준비.html` 은 지움, `출시_일정.html` 은 맨 위에 "옛 판" 안내. 옛 판 백업 = 스크래치 *_before_1109.html
- 구글 애즈(Chrome 확인): kachigoogoo@gmail.com · 고객 ID 342-871-2272 · 가입 첫 화면에서 멈춤(앱 공개 전이라 검색 안 됨) · "전문가 모드로 전환" 링크는 새 가입 화면에 없음 · 가입 혜택 3단계(60만 쓰면 60만 / 180만→200만 / 360만→450만, 60일은 **결제 설정 날부터**) → 결제는 ④(~11-19)
- 광고 소재 다시 만듦: "확률형 아이템 포함"(게임 안 [총알 뽑기] = 보석 무작위 · 게임산업법 2024-03 · 연매출 1억 이하 예외 보도) — `ad_video.py prob_badge`(모든 프레임) · `ad_images.py prob` · `playable_template.html probBadge` · AI 요청서 규칙 + 좀비 죽는 모습 고친 뒤 `PlayTest.RunAd` 다시 촬영(errors=0). 옛 소재·프레임 백업 = 스크래치 ad_before_1108
- **사용자가 유튜브에 올린 영상 4개는 옛 판 → 새 판으로 바꿔 올려야 함(g-yt2)** · 문구 의견("카피바라 분대 출동" + 첫 설명)은 대표로 맨 앞에 올림(해석 — 다르면 의견)
- 화풍: 전역 스킬 `~/.claude/skills/doodle-art-style/`(SKILL.md · doodle_kit.py · reference/) + `화풍_가이드.html` — 앞으로 새 게임은 이 화풍
- **11-09 결정 5개 답**: 8번 준비 = 승인 뒤에 한 번에(승인 날 2~3시간) · AdMob 그대로 · 광고 예산 ₩600,000 단계 · Firebase 첫 2주 안 넣음(12-11 다시) · 옛 계정 판매자 선언 = 이전 끝난 뒤 → 문서에 반영, 정해진 결정·끝난 작업은 맨 아래 "끝난 것" 접는 목록(체크하면 JS 가 저절로 아래로 옮김, 키 그대로 kachigun-todo-1109) · 옛 판 = 스크래치 남은_작업_정리_before_1109b.html
- 재개하면: `PYTHONUTF8=1 python tools/todo_checks.py` → 승인 메일 기다리는 중(~11-14) · 사용자 몫 = 유튜브 영상 새 판으로 바꾸기(g-yt2) · 7번 한 바퀴 · 영어 화면

## ▶ 재개 메모 (2026-11-08 16:45 — 성능 최적화)
- 사용자 "오래 돌리면서 컨텐츠를 왔다갔다하면 화면이 밀림" → 측정 모드 `PlayTest.RunPerf`(Editor/PlayTestPerf.cs · 이름표 `KACHI_PERF_LABEL` · 3바퀴: 스테이지→창 4개→도전→스테이지→비밀던전→스테이지→보스) → `Logs/PlayTest/perf/before·after.json` → `tools/perf_report.py` → **`성능_점검.html`**
- 누수 없음(물체 수·메모리 바퀴마다 그대로). 원인 = 처음 던전 136ms(보스 배경음 그 자리 계산) · 처음 창 103ms(창 만들기+한글 글자) · 사냥 중 무리 한 프레임에 6~10마리(코드 7~12ms)
- 고침: 보스 배경음 켤 때 스레드로 미리(`AudioManager.PrepareBossBgm`) · 창 8개 로딩 안에서 미리 만들고 글자까지(`HUD.Prewarm`) · 무리 한 프레임 2마리(`GameManager.spawnQueue`) · 자동 저장 저장소 쓰기 30초마다(`Save(false)`, 나갈 때·보상은 바로) · 그림 캐시 열쇠 글자 없앰 · 효과 물체 다시 쓰기 · 레이저/폭발 목록 복사 없앰 · 스킨·보급품 합 캐시(목록 지문) · 화면 글자 바뀔 때만 · 피해 숫자 흐려지기 = 투명도만 · 효과 층 따로 Canvas · 같은 크기 다시 넣지 않기 · 쓰러진 좀비 뼈대 끔 → 첫 창 20ms · 첫 던전 22ms · 사냥 코드 최악 2~2.5ms · 시험 143줄 errors=0 · 폰 반영은 8번
- 더 할 것(안 함): 좀비 풀(폰에서도 무리 때 끊기면) · 폰 프로파일러

## ▶ 재개 메모 (2026-11-08 16:20 — 좀비 죽는 모습 고침)
- 사용자 "좀비가 물구나무 서서 죽거나 이상한 방향으로 죽음" → 원인 = `doodle_art.py` 가 죽기 칸을 걷기 그림 시계 방향 90도로 만듦(기는 좀비 2종은 물구나무 · 나머지는 엎드려 팔이 땅에 박힘) → 서 있는 10종 = 뒤로 벌러덩(얼굴·팔 하늘) · crawler·bucket = 돌리지 않고 납작, 죽을 때 돌아서지 않음(`Zombie.IsCrawler`) · `doodle_art.py zdie`(Edge 없이 죽기 칸만) · PlayTest 2줄 + `19d_zombie_die` · errors=0 · 커밋 239bd38 · 옛 그림 = 스크래치 zombie_before_1108 · 폰 반영은 8번
- **8번 굽기 전 확인할 것**: Unity 가 11-08 15:58 에 GPGS 플러그인 파일을 저절로 만듦(`Assets/GooglePlayGames/Resources/PlayGamesSettings.asset` · `Plugins/Android/GooglePlayGamesManifest.androidlib`(APP_ID 빈 값 "\u003") · ProjectSettings/GooglePlayGameSettings.txt · settingsTemplate/AndroidResolverDependencies 의 games-v2·nearby 줄 · bundleVersion 1.0.7) — **커밋 안 함**. 11-07 엔 "App ID 설정 파일은 뺌" 이었으니, 8번 때 빈 APP_ID 매니페스트가 AAB 에 들어가도 폰이 켜지는지 개발용 APK 로 확인하고 뺄지 정할 것

## ▶ 재개 메모 (2026-11-08 오후 — 남은 작업 다시 짬)
- 사용자 "현재 모든 상황 체크해서 남은 작업 정리" → Chrome 확인: 프로덕션 신청 **아직 검토 중** · 게시 개요 변경 없음(최근 게시 11-06) = **새 스토어 그림 아직 안 올림** · Unity 닫혀 있음
- **`남은_작업_정리.html` 새 키 `kachigun-todo-1108`**(34항목, 옛 판 백업 = 스크래치 남은_작업_정리_before_1108.html): ① 지금(결과 대기 · s-store-up · 광고 확인 · 7번 한 바퀴 · 영어 · **r-prep8 결정 = 8번 준비(클라우드 줄 숨김·시험·개발용 APK)를 승인 전에 미리 할지, 추천 미리**) ② 승인 뒤 8번 ③ 이전 ④ 9번 결제·클라우드 ⑤ 8번 보기 ⑥ 출시 뒤 — 지난 판 체크 7개(신청·질문 4개)는 "끝난 것"으로 접음
- 재개하면: `PYTHONUTF8=1 python tools/todo_checks.py` → r-prep8 답부터

## ▶ 재개 메모 (2026-11-08 마무리 — 사용자 "확인했어 작업 마무리해줘", push 끝)
- **11-07~08 끝난 것**: 구글 답변(출시 뒤 이전) 반영 · 방치 시간 표시 8시간 · 버그 점검 17 → 13개 고침(클라우드 저장 [초안] · 날짜·시간 악용 · 예비 세이브 · 진동·[장착] 삭제 · x2 · 버전 이름 1.0.N) · Play Console 확인 → 남은 작업 다시 짬 · **프로덕션 액세스 신청 11-07 23:29 접수(검토 중)** · 신청 답안 실제 버전 2·3·6·7 · 게임 질문 4개(리더 1.12배 · 아래 총알 칸 동료1|리더|동료2) · **스토어 스크린샷·그래픽 이미지 낙서풍으로 다시**(올리기는 사용자) · **광고 소재**(영상 4 · 이미지 12 · AI 요청서·자료 · 플레이어블 HTML5)
- **사용자 차례**: ① 새 스토어 그림 Play Console 에 올리기(`s-store-up`, 출시 전) ② 프로덕션 승인 메일 기다리기(~11-14) → 오면 "**승인됐어, 8번 구워줘**" + Unity 닫기
- **승인 뒤 내 차례(8번)**: 설정 [클라우드 저장] 줄 숨김(App ID 없을 때) → 자동 시험 → 개발용 APK(GPGS 라이브러리 첫 빌드라 폰 켜짐 확인) → AAB 1.0.8 → aab_check + 7번과 권한 목록 비교 → 비공개 트랙 먼저 → 프로덕션 8 → 스토어에 보이면 이전 → kachigoogoo Play 게임즈 App ID · 저장된 게임 → **9번**(라이선스 키 + App ID) · 상품 5개
- **재개하면**: `git status -sb` → `PYTHONUTF8=1 python tools/todo_checks.py`(키 kachigun-todo-1107, 체크 8 · 의견 0 — a-adtest 폰 광고 확인은 아직) → 승인 여부 묻기 · 다시 만들 때: 광고 = `광고 소재/읽어보기.txt` 명령 · 스토어 그림 = RunStore → store_graphics.py · tools/xlsx2csv·Unity 가 Boss_Dungeon·Challenge·Chapter_Summary·Gold_Upgrade·Stage_Table csv 를 반올림으로 건드리면 git checkout
- 설치한 것: imageio-ffmpeg · fonttools · brotli (파이썬) · git 에 안 올린 것: 광고 mp4 · `광고 소재/AI 제작 요청/자료/`

## ▶ 재개 메모 (2026-11-07 23:40 — 프로덕션 신청 접수 · 출시 = 8번)
- **11-08 플레이어블(HTML5)**: `tools/playable_template.html`(캔버스 게임 · 좀비 떼 → 공격력 카드 4탭 → 총알 끌어 합성 → 레이저 → 보스 연타 → 끝 화면, 가만히 두면 손가락이 대신 · 숨겨진 탭에선 멈춤 · 스토어 = mraid/FbPlayableAd/ExitApi/dapi/주소) + `tools/playable_build.py`(그림 WebP · 주아 글자만 woff2 · fonttools/brotli 설치) → **`광고 소재/플레이어블/`** 기본·MRAID html 0.67MB · 구글 zip 0.48MB. Chrome(로컬 서버)에서 실제 탭·끌기·보스·스토어 버튼 확인 · 오류 0 · 자동 23.9초. 네트워크별 검사 도구는 못 돌림
- **11-08 0시 모바일 광고 소재** (사용자 "15~30초 · 첫 3초 실제 플레이 · 이미지 · 다른 AI 요청 프롬프트·자료 별도 폴더"): `PlayTest.RunAd`(1080x1920 · 30fps · 게임 시간 고정 · 장면 7개 a_horde~g_skin, HoldFire 로 좀비가 가운데 온 뒤 쏨 · 합성은 유령 그림 끌기) → `tools/ad_video.py`(imageio-ffmpeg 설치 · 문구 띠 · 탭 물결 · 끝 화면 · 게임 소리 wav 섞기) → **`광고 소재/동영상/`** 세로 15·25초 · 정사각 15 · 가로 15 + 썸네일 · `tools/ad_images.py` → **`광고 소재/이미지/`** 3컨셉 x 4크기 · `tools/ad_ai_kit.py` + 손으로 쓴 **`광고 소재/AI 제작 요청/AI_제작_요청서.html`**(소개 · 스타일 · 스토리보드 · 영상/이미지 프롬프트 · 광고 문구 글자 수 · 정책 주의) + `자료/`(캐릭터 30 · 로고 · 색 · 화면 16 · 클립 7). mp4·자료 폴더는 .gitignore
- **23:50 스토어 그림 낙서풍으로 다시**: RunStore 촬영(사격 멈춤 `GameManager.HoldFire` — 촬영 전용, 좀비가 화면 가운데까지 온 뒤 쏨 · 도전은 쏘기 시작 0.12초 뒤) → `tools/store_graphics.py`(문구: 같은 탄알 · 코스튬 · 비밀던전 · 주아 글꼴에 "·" 없음 → 쉼표·"와") → `스토어 등록/스크린샷_01~08` · 그래픽 이미지 · 아이콘. 옛 그림 = 스크래치 store_before_1107. **사용자 차례 = Play Console 에 올리기(s-store-up)**
- **23:45 게임 질문 답**: 단발 S 그대로 · 노란 띠 안 함 · **리더 카피바라 x1.12**(Player_Base `Leader_Scale_Mul`, `Capy.ScaleOf`) · **아래 총알 칸 동료1 | 리더 | 동료2**(`HUD.SlotColumn`, 빈 칸 이름 = 역할) · 시험 139줄 errors=0 · 8번에 들어감
- Chrome 확인: 카치건 대시보드 "프로덕션 액세스 권한 신청을 접수했습니다 · **11-07 오후 11:29 신청** · 보통 7일 이내" → 결과 메일 대기(~11-14)
- 사용자 결정: **프로덕션 출시 = 8번**(오늘 고친 버그 점검 포함) · **승인되면 8번 굽기**(사용자가 "8번 구워줘") — 그때: 설정 [클라우드 저장] 줄은 App ID 없으면 숨김 · 자동 시험 · 개발용 APK 로 폰 켜짐 확인(GPGS 라이브러리 첫 빌드) · AAB 점검 + 7번과 권한 목록 비교 · 비공개 트랙 먼저(r-up8) → 프로덕션 8 · **결제 키·클라우드 App ID 빌드 = 9번**
- `남은_작업_정리.html` 키 그대로 kachigun-todo-1107 (사용자 체크 a-fill·a-apply·a-feedback 유지, 39항목) · `출시_일정.html` 맨 위 빨간 상자 + 번호 8/9 로 고침 (백업 스크래치)

## ▶ 재개 메모 (2026-11-07 밤 2 — Play Console 확인 · 남은 작업 다시 짬)
- Chrome(zkfpf1 = /console/u/0 개발자 7399498916127082054 · 카치건 앱 4973745386467551429 / kachigoogoo = /console/u/1 개발자 8145464765433681010 "Cachisi"): 카치건 비공개 Alpha = **7 (1.0) 활성 · 11-06 게시** · 검토 중 변경 없음 · 관리형 게시 꺼짐 · 프로덕션 비활성 · **[프로덕션 신청] 열림(조건 3개 체크) — 아직 신청 안 함** · App Bundle = 1·2·3·6·7 · FIBE 계정 맨 위 "2027-02 까지 판매자 상태 선언(조치 필요)" · kachigoogoo = 불도깨비만(계정 준비 끝: 사업자·결제 프로필·라이선스 테스터 "결제테스트")
- **`남은_작업_정리.html` 새 키 `kachigun-todo-1107`**(36항목, 옛 판 백업 = 스크래치 남은_작업_정리_before_1107.html): ① 신청(a-fill · a-apply) ② 7번 프로덕션 → 스토어에 보이는지 → AdMob 연결 · FIBE 판매자 선언(결정) ③ 이전(m-*, 불도깨비와 같은 순서 · 앱 수준 판매자 · 방침 FIBE→Cachisi + 클라우드 문장) ④ 8번(p-pgs Play 게임즈 App ID·저장된 게임 → p-build8 · 상품 5개 · 시험) ⑤ 답 대기 4개(단발 S · 노란 띠 · 리더 크게 · 총알 칸 순서) ⑥ 폰 보기(스토어 스크린샷 옛 도트 → 다시 찍을지 결정) ⑦ 출시 뒤
- `스토어 등록/프로덕션_신청_답안.html` 실제 올린 버전 2·3·6·7 · 출시 = 버전 7 · 이전 뒤 8번 으로 고침(백업 스크래치)

## ▶ 재개 메모 (2026-11-07 밤 — 버그 점검 의견대로 고침)
- 사용자 의견(버그_점검.html 17개)대로: **클라우드 저장**(`Core/Cloud.cs` CloudAuth·CloudSave·CloudSync·CloudRunner + `UI/CloudPopups.cs` 설정 [클라우드 저장] 창·진행 고르기 창 — 불도깨비 GPGS 2.2.1 플러그인 복사 `Assets/GooglePlayGames`(App ID 설정 파일은 뺌) · 안드로이드 정의 `KACHI_GPGS` · mainTemplate.gradle 에 games-v2·nearby 줄) — **폰에선 App ID 없으면 꺼짐[초안]**, 이전 뒤 kachigoogoo Play 게임즈 설정 → App ID(Window > Google Play Games > Setup) · "저장된 게임" 켜기 → 8번
- 날짜 비교 `SaveData.IsLaterDay`(출석·티켓·광고 다이아) · lastSeen 앞으로만 · 예비 세이브(`.bak` 1분마다 · `.broken`) · `ClampTimers`(버프 대기 12초·남은 1시간 최대) · 처치마다 StageChanged 안 부름 · 진동 삭제 · 정보 창 [장착] 삭제(끌어다 놓기만 · 카드 전체 `CardDrop`) · 코스튬 가격 쉼표 · Buff `dungeon_ad_x3`→`dungeon_ad_x2`(영구 줄 3→2) · 버전 이름 1.0.버전코드(BuildAab.VersionName)
- 그대로: 던전 중 꺼짐 · 창 열린 동안 보스 시간 · 환불 · 카드 공격력
- 시험 137줄 errors=0 (PlayTest CloudTest — 끝에서 씬 다시 불러옴) · 안드로이드 컴파일 통과 · AAB 는 안 구움 · `출시_일정.html` 이전 끝난 날에 Play 게임즈 설정 줄 · 개인정보처리방침·데이터 보안에 클라우드 저장 문장 필요(8번 때)

## ▶ 재개 메모 (2026-11-07 — 버그 점검)
- 사용자 "버그·결함·이상한 점 모두 체크해서 리스팅" → **`버그_점검.html`**(키 kachigun-bugs-1107, `python tools/todo_checks.py 버그_점검.html`) 17항목: 높음 1(클라우드 저장 없음 → 산 다이아 사라짐, 8번 전 추천 · 불도깨비 GPGS 재사용) · 보통 4(날짜 바꾸기로 출석·티켓·광고 다이아 다시 · 시간 되돌리기로 방치 8시간 반복 · 세이브 못 읽으면 조용히 새 게임) · 낮음 6 · 이상한 점 6(진동 스위치 효과 없음 등). 멈춤·꺼짐 버그는 못 찾음(시험 118줄 errors=0). **답 대기** — "추천대로"면 보통 4개부터

## ▶ 재개 메모 (2026-11-07 — 방치 보상 시간 표시 8시간에서 멈춤)
- 사용자: "오프라인 모드가 최대 8시간인데 무제한으로 늘어가는 것 같아" → 골드는 원래 `Offline_MaxHours`(8)에서 멈췄지만 창의 "오프라인 시간"이 실제 비운 시간(10:00 등)을 그대로 보여 줬음 → `OfflinePopup.Show` 가 보상에 쓴 시간(최대 8시간)을 표시. PlayTest 11d 2줄(창 시간 08:00 · 안 받고 또 비워도 시간·골드 그대로) · errors=0 · **폰 반영은 다음 AAB(8번)**

## ▶ 재개 메모 (2026-11-07 — 구글 답변: 앱 이전과 12명·14일)
- 사용자가 붙여 준 구글 답변(원문 `게시 과정/구글_답변_앱이전_1107.txt`): **프로덕션 출시 전에 kachigoogoo 로 옮기면 프로덕션 액세스가 안 넘어가 12명·14일을 다시** · 프로덕션 판이 스토어에 보인 뒤 옮기면 상태·사용자 그대로 → 지금 계획(옛 계정 승인 → 출시 → 이전 → 8번 결제) 그대로 맞음. `출시_일정.html`·`남은_작업_정리.html` 의 "확인 못 함" 을 "11-07 구글 답변으로 확인" 으로 고침 · 이전 신청 조건 "스토어에 실제로 보인 뒤" 추가

## ▶ 재개 메모 (2026-11-05 마무리 2 — 사용자 "작업 마무리해줘 오늘 끝", push 끝)
- **오늘 밤 끝난 것**: 총알 관리 창(추가 요청/UI 수정.png) → 리더 카드 가운데·크게 · 칸 꽉 차게 → +N·슬롯 강화 제거 → 총알 등급 공격력 재조정 → **7번 AAB**(결제 꺼짐). 커밋 5064163 ~ 2094699
- **사용자 차례**: 7번을 비공개 트랙에(6번 대신) → 11-07(토)~ `스토어 등록/프로덕션_신청_답안.html` 로 프로덕션 신청(7번) → 승인 → 이전 → 라이선스 키 → **8번 AAB**(결제 켬)
- **답 대기**: 단발탄 S 등급이 A 의 1.125배뿐(다른 종류 2.25배)인 옛 표를 고칠지 · 다른 창(상점·설정 등)도 노란 제목 띠로 맞출지 · 전투 화면 리더 카피바라도 크게 할지 · 아래 총알 3칸 줄 순서도 동료1 | 리더 | 동료2 로 할지
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → 체크·의견 · 위 답 대기 4개부터

## ▶ 재개 메모 (2026-11-05 23:35 — 7번 AAB)
- 사용자 "확인했어 이대로 다음 빌드" → **`Kachi_Gun/Builds/kachizombie-1.0-7.aab` (버전 코드 7)** 배치 2.1분 · aab_check 전부 통과 · versionCode 7 확인 · 6번 백업 = 스크래치 · 결제 꺼짐(라이선스 키 파일 없음) → **결제 키 빌드 = 8번** (`출시_일정.html`·`남은_작업_정리.html` 번호 고침, 프로덕션은 7번)
- 사용자 차례: 7번을 비공개 트랙에(6번 대신) → 11-07~ 프로덕션 신청

## ▶ 재개 메모 (2026-11-05 밤 — `추가 요청/UI 수정.png` 총알 관리 창)
- 그림대로: 노란 제목 띠 "총알 관리" + 빨간 X(`Popup.PillTitle`, 다른 창은 그대로) · 카드 3장(등급 · +강화(+0 도) · 공격력 · 연사 · 리더 금색 테두리) · 카드 [강화] 버튼 없음 → 카드/총알 누르면 `WeaponInfoPopup`(장착 칸 = [해제] · [강화] 바로 · 인벤토리 = [장착] · [분해 +n]) · [일괄 합성] = 같은 탄알 두 개씩 한 단계만(`GM.MergeAll`) · [분해] = 여러 개 고르기 → [분해 N] → 확인(`GM.SalvageMany`), 고르기 중 왼쪽 = [취소] · 아래 탭 무기 → **총알**, 스킨 → **코스튬**(창 제목 · Unlock 글자 · 영어 Ammo/Costumes)
- 분대 자리 "리더 가운데 · 동료1 위 · 동료2 아래" 는 10-20 부터 이미 그렇게 되어 있음(Player_Base Leader/Sub1/Sub2_Screen_Pos) → PlayTest 4b 로 확인만
- 사용자 2차 "리더 가운데 · 동료보다 조금 크게 · 총알 칸 타이트하게": 카드 순서 **동료1 | 리더 | 동료2**(리더 310x438 · 동료 276x392, 가운데 높이 맞춤) · 인벤토리 칸 172 · 사이 6 · 판 여백 10 · 창 높이 1590 — errors=0 · 영어 0
- 사용자 3차 "+0 숫자 제거 · 슬롯 강화 기능 제거": `Stats.SlotEnchantOn = false`(옛 세이브 slotLv 도 효과 0, GM.EnchantSlot 은 "없어졌습니다") · 카드 +N 없음 · 장착 칸 정보 창 = [해제]만 · Weapon_Enchant 표·코드는 남김 · `balance_sim.py` SLOT_ENCHANT=False → **150챕터 못 감(3000일에 광고 안 봄 99챕터 · 광고 최대 117챕터, 전엔 1307일·486일)** — 밸런스 단계에서 다이아 쓸 곳/곡선 다시
- 사용자 4차 "슬롯 제거한 버전으로 밸런스 다시": 총알 등급 공격력 x exp(0.02g + 0.044g²) (`tools/balance_noench_1105.py`, 원본 Table/_backup_1105/Weapon.xlsx, 늘 원본에서 계산) → 150챕터 광고 안 봄 1409일(전 1307) · 광고 최대 492일(전 486) · `밸런스_슬롯강화_제거.html` · 단발 S 가 A 의 1.125배뿐인 옛 표 그대로(사용자에게 물음)
- 새 부품 `doodle_ui.py` window_plain · title_pill · btn_red · btn_x_red · i_bolt · i_trash_w · 시험 errors=0 · 영어 errors=0 · 커밋 5064163 · 폰 반영은 다음 AAB(7번)

## ▶ 재개 메모 (2026-11-05 마무리 — 사용자 "작업 패턴 학습하고 마무리", push 끝)
- 작업 기록 md = `D:\00 WorkPatterns\inbox\2026-11-05_카치건 (카피바라vs좀비).md` · 재개하면 `PYTHONUTF8=1 python tools/todo_checks.py` → 체크·의견, 사용자가 6번을 비공개 트랙에 올렸는지 · 그림을 또 고치면 PowerShell 에서 `python tools/doodle_art.py …` / `tools/doodle_ui.py …` → `tools/rig_gen.py` → 배치 시험

## ▶ 재개 메모 (2026-11-05 저녁 — 6번 AAB)
- **`Kachi_Gun/Builds/kachizombie-1.0-6.aab` (버전 코드 6)** 배치로 구움(5분) · aab_check 전부 통과 — 사용자가 Unity 빌드 창 [버전 코드 +1] 로 6 까지 올림(4·5 는 개발용 APK, Play 엔 3번까지). 결제 키 빌드 = **7번** (`출시_일정.html`·`남은_작업_정리.html` 번호 고침, 프로덕션은 6번 추천)
- 그 뒤 반영: 비밀던전 보상 광석 다 깨면 0.8초 뒤 자동 끝 · 보급품 가격 10배(시뮬 150챕터 광고 안 봄 1147→1307일 · 광고 최대 394→486일) · 인벤토리 20칸 · 카피바라 얼굴 = 추가 요청 3번(평소) / 4번(좀비가 사정거리 x `Capy_Angry_Range` 0.5 안이면, 머리 뼈에 `face_angry_NN` 조각) · 두상 = 5번(앞쪽 윤곽을 5번에서 따옴) · 카피바라 선 #1c110a 굵기 4.4 · 모든 그림 2배로 그려 줄임(SS) · 흔들림 절반 · 앱 아이콘 A안(`앱_아이콘_비교.html`)
- 사용자 차례: 6번을 비공개 트랙에 올리기 → 11-07~ 프로덕션 신청

## ▶ 재개 메모 (2026-11-05 — 좀비 몰려오기 · 낙서풍 화풍 전체 교체)
- **3번 AAB 는 사용자가 비공개 트랙에 올림 → 다음 AAB = 4번** (ProjectSettings 버전 코드 4). 그래서 `출시_일정.html`·`남은_작업_정리.html` 의 "4번 빌드(라이선스 키)" 는 이제 **5번** — 문서 번호 아직 안 고침
- 좀비 몰려오기: Config `Horde_Mul` 3.5(처치 목표·동시 최대·나오는 속도 x, 한 마리 체력·골드 ÷ → 스테이지 전체 그대로, 처치 미션 목표 x) · `Horde_Pack_Min/Max` 6~10 · `Horde_Pack_Depth` 2 · 흙 띠를 마릿수만큼 칸으로 나눠 위아래 고르게 · 보스전 중엔 예전대로. PlayTest 1b(화면 최대 28 · 세 칸 고르게)
- **화풍 = 밝은 낙서풍** (사용자 "이 화풍대로 모두 다", `화풍_샘플.html` · 추가 요청/메인 캐릭터 이미지_02·04): 카피바라 선 자세·눈 "- -"·오른손 뒤 손잡이·왼손 앞 받침 아래 주먹
  - `tools/doodle_art.py` [capy skins zombie map icon] · `tools/doodle_ui.py` [kit gen ui bullet supply 또는 이름] — **PowerShell 에서 실행**(Bash 에선 Edge 헤드리스가 안 뜸), SVG → Edge 투명 PNG, 지금 그림과 같은 칸·크기·발/총구 위치라 코드 그대로
  - 뼈대: `tools/rig_gen.py` ZOMBIE_RIG·CRAWL_RIG·CAPY_BY_SKIN 새 값 → 그림 바꾸면 `PYTHONUTF8=1 python tools/rig_gen.py` 다시
  - 원래 도트 그림·뼈대 = `tools/_build/pixel_orig/` (.gitignore, git 기록에도 있음) · 글꼴 주아(Jua-Regular, FontScale 1.07, 전 = 갈무리·모나) · 모든 그림 Bilinear(ArtImport) · 챕터 색 `Map_Tint_Strength` 0.3
  - 시험: 자동 시험·스토어 촬영·영어 화면 errors=0. 4번 AAB 는 아직 안 구움 · 스토어 스크린샷·그래픽 이미지는 아직 옛 그림(Play Console 스토어 등록정보 바꿀 때 다시)

## ▶ 재개 메모 (2026-11-04 마무리 — 사용자 "작업 학습하고 마무리")
- **오늘 끝난 것**: 아래 11-04 메모들 전부 · 3번 AAB `Kachi_Gun/Builds/kachizombie-1.0-3.aab`(versionCode 3, 실제 광고, 결제 꺼짐, 좀비 다듬기·처음 출석까지 포함, 점검 8 통과) · 작업 기록 md = `D:\00 WorkPatterns\inbox\2026-11-04_카치건 (카피바라vs좀비).md`
- **사용자 차례** (`출시_일정.html` · `남은_작업_정리.html`): 2번 검토 끝 → `r-up3` 3번 비공개 트랙 → 11-06 까지 12명 유지 → 11-07(토)~ `스토어 등록/프로덕션_신청_답안.html` [ ] 채워 신청 → 승인 → 프로덕션 3번 → 이전 → 4번(라이선스 키)·상품 → 서비스 시작 ~11-27 · 그동안 kachigoogoo 사업자 정보 3칸·세금·계좌(`b-korea`·`b-payout`) · 거래 ID 2개(`mv-ids`)
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → 체크·의견 · 테스터 의견 메일이 오면 답안에 반영 · 좀비 걸음 의견(좀비 이름별)이면 `Zombie.Spawn` 의 swing 쪽

## ▶ 재개 메모 (2026-11-04 밤 5 — 처음 켰을 때 출석)
- 사용자: "최초 접속했을 때 출석이 뜨지 않음" → `GM.CheckAttend` 조건에서 첫 강화·메뉴 열림(1-2) 빼고 **스테이지 화면이면 처음 켠 날부터** · 처음 100 다이아로 무기 탭이 바로 열리는 것은 사용자 "그대로 둠(추천)" · PlayTest 맨 앞 "처음 켬 → 출석 창 · +100"(캡처 18h_attend_first), 촬영 모드는 시작 때 출석 창 닫음(`PlayTest.Main`) · errors=0 · 영어 0 · **3번 AAB 또 다시 구움**(1.4분, 점검 8 통과)

## ▶ 재개 메모 (2026-11-04 밤 4 — 좀비 움직임 · 그림 마감 → 3번 AAB 다시 구움)
- 사용자: "이미지 마감·거칠게 빠진 부분 다듬기 + 좀비 움직임 자연스럽게" → **`좀비_움직임_비교.html`**(전·뒤 GIF, `tools/zombie_compare.py`, 촬영 `PlayTest.RunZombie` → Logs/PlayTest/zshow · 전 = zshow_before)
  - `RigView`: 걷기 = 디딘 발 앞→뒤 곧게(Leg) · 걸음 길이 `StepLen`(다리 L x sin 걸음 폭)으로 stride → 발 안 미끄러짐 · 좀비마다 swing/lean/headTilt/armRaise/limp · 기어 오기 Arm · `ZombiePose`(걷기↔꿈틀 섞기 + HitAdd 뒤로 젖힘)
  - `Zombie`: curSpeed 출발·멈춤 부드럽게(멈출 자리 0.6칸 앞부터) · 맞으면 35% 로 비틀(정지 그림 안 씀) · 번쩍임 = **새 셰이더 `Resources/Shaders/SpriteFlash`**(`Art.UseFlash/SetFlash`, MaterialPropertyBlock) · 쿨 0.14초(보스 0.22) · 세기 92%(보스 60%) · 죽을 때 한 번 · 옛 흰 실루엣은 셰이더 없을 때만
  - `Fx.Damage(..., key)`: 같은 대상 0.3초 안이면 숫자 합침 · 스킨 창 = 칸 4 + 총(`SkinPopup.AddGun`) — 칸 0 배에 총 지운 얼룩
  - 시험용: `GameManager.Demo`(생성·사격 멈춤) · `Zombie.Treadmill/TreadmillStop` — 게임에선 늘 false
- 자동 시험 errors=0 · 영어 errors=0 · **3번 AAB 다시 구움**(1.9분, 점검 8개 통과, 22:00 판 백업 = 스크래치 kachizombie-1.0-3_2200.aab) — 사용자가 아직 안 올린 판이라 같은 버전 코드 3

## ▶ 재개 메모 (2026-11-04 22시 — 3번 AAB · 프로덕션 신청 답안)
- 사용자: "남은 작업 모두 진행해줘 — 이대로 테스트 마무리하고 비공개 테스트 끝나면 프로덕션 신청" → 자동 시험 errors=0 · 영어 errors=0 (17_shop 광고 녹색 · 18d_offline 0.8배 확인) → **`Kachi_Gun/Builds/kachizombie-1.0-3.aab`**(versionCode 3, 실제 광고, 결제 꺼짐 = 라이선스 키 없음, 6.1분) aab_check 전부 통과
- **`스토어 등록/프로덕션_신청_답안.html`** (불도깨비 답안 형식, 300자 안, [ ] = 모집 방법·인원·받은 의견·오류 여부 — 사용자가 채움)
- 사용자 차례: 2번 검토 끝 → `r-up3` 3번 비공개 트랙 → 11-07~ 신청(`r-apply`) → 승인 → 프로덕션 3번(`r-release`)

## ▶ 재개 메모 (2026-11-04 밤 3 — 결제 켠 서비스 시작 일정)
- 사용자: "인앱결제를 넣은 상태에서 서비스를 시작하고 싶은데… 사업자 계정으로 이전해야 해, 순서" → **`출시_일정.html`** 새로 (남은_작업_정리 위 초록 상자에서 링크, ② 에 `r-build3` 추가, `pay-build3` 이름 = **4번 빌드**, r-release 는 3번으로)
- 순서: **3번 AAB(게임 변경 · 결제 꺼 둠) 11-05~06 → 비공개 트랙** → 14일 끝 11-06 → 신청 11-07(토)~ → 승인 ~11-14 → 프로덕션 3번 공개 ~11-17(홍보 안 함) → 이전 신청 → ~11-20 → 설문 · **4번(라이선스 키)** · 상품 5개 · 시험 결제 → **서비스 시작 ~11-27**
- 구글 문서 answer/6230247 확인: 거래 ID 2개 · 영업일 2일 · 테스트 그룹·이전 전 주문 안 넘어감 · **인앱 상품 있는 앱은 이전 뒤 게시 취소** · 12명/14일이 이전된 앱에 적용되는지는 문서에 없음(확인 못 함) — 다른 길(바로 이전 → 새 계정 첫 출시)은 12월 중순 이후라 추천 안 함

## ▶ 재개 메모 (2026-11-04 밤 2 — 출석 · 강화 카드 녹색)
- **3일 출석** (`AttendPopup` · `GM.CheckAttend/ClaimAttend` · 세이브 attendDay/attendCount): 하루 한 번(기기 날짜) 접속 창 1·2·3일차 = 100·200·300 다이아 → 다 받으면 1일차부터 다시 · **빠진 날이 있어도 끊기지 않고 다음 칸**(내 해석) · 켤 때·백그라운드에서 돌아올 때(방치 보상 창 위) · 켜 둔 채 날이 바뀌면 창이 없을 때 · 첫 강화(튜토리얼)·메뉴 열림(1-2) 뒤 · 스테이지 화면에서만 · X/뒤로 가기도 받음. 값 = Config `Attend_Days`·`Attend_Gems_1~3`. 받은 칸 녹색 체크(`i_check_w`, tools/kit_white.py). PlayTest 11f 15줄 · 캡처 18f_attend·18g_attend_claimed · errors=0
- **강화 카드 녹색 금액 칸 채도 낮춤**: `tools/card_green.py`(밝은 녹색 채도 x0.72·밝기 x0.78, 잎은 조금) — 원본 tools/_build/card_green_orig/, 미리보기 tools/_preview/card_green.png. **coin_icon.py 를 다시 돌리면 card_green_orig 를 지우고 card_green.py 도 다시**
- strings_collect: 합성 안내문 영어 키 `\n` 고침 + 출석·"스테이지" 영어 → 영어 빈 칸 0
- push: 11-04 20:21 GitHub 장애(500)로 실패 → 장애 풀린 뒤 사용자가 push 끝
- **상점 광고 버튼(공격력·금전 x2·무료 다이아) 녹색으로 통일** · **금화 아이콘 = 둥근 동전 한 닢**(`coin_icon.py` coin_round, 아이콘·카드 3·card_gold·stat_gold) → card_green 다시 적용. Unity 열려 있어 배치 시험 못 함(csc 컴파일만) — 다음 배치 때 17_shop 캡처 확인
- **방치 보상 창 글자 0.8배**(46 → 37, 테두리 2.5, 금화 50) + 판 아래 턱만큼 위로 4 · `IconFollow` 가 글자 세로 자리를 지키고 금화-글자 사이 8 — 배치 못 함(Unity 열림), 다음 배치 때 18d_offline 확인

## ▶ 재개 메모 (2026-11-04 밤 — `추가 요청/요청_02.docx` 반영)
- **요청_02 9개 전부 반영 · 배치 시험 errors=0 (80줄) · 영어 화면 errors=0**:
  1. 방치 보상 창: 나무판 3줄 흰 글자(테두리) 가운데 — "오프라인 시간 : hh:mm" · "스테이지 : 4-3" · "보상 : (금화) 2.7m" + 작은 "최대 8시간" (`OfflinePopup`, `IconFollow`) — 캡처 18d_offline
  2. 미사일 넉백 없음: `Target.Hit(dmg, from, knock)` · `GM.Damage(..., knock)` · 미사일 폭발 = false (죽을 때도 안 밀림)
  3. 돈 → 금전 (금전 획득량 · 금전 +n%) · 4. 달러 아이콘 → 금화: `tools/coin_icon.py`(금화 더미 그림 · card_atk/spd/gold 금액 칸 · card_gold 아이콘 · stat_gold 의 지폐를 지우고 금화, 원본 = tools/_build/money_orig/)
  5. 광산 → 비밀던전 (영어 Secret Dungeon · 아래 메뉴 버튼만 "Secret" — 길어서 글자가 작아졌음)
  6. 스킨: **사용자가 18:25 Skin.xlsx 가격을 500~12,000(합 90,500)으로 바꿔 둔 것**을 기준으로 `tools/skin_balance.py --apply`(Excel COM 은 PowerShell — 파이썬에 pywin32 없음, 스크래치 skin_apply.ps1): 가격 x3.9 → 합 **352,700 다이아 = 약 100만원**(다이아 상자 4,200 = 11,900원) · 효과 x1.32(시뮬에서 스킨에 쓴 다이아 37% ≈ 총알 32%, 전엔 11% : 48%) · 해적 선장 공격 288 → 380 · 모두 산 배율 공격 x33.5 · 속도 x21.2 · 금전 x11.2. **시뮬 150챕터: 광고 안 봄 891 → 1199일 · 광고 최대 288 → 432일**(사용자 가격 변경 전 684/205) — 전체 밸런스 단계에서 다시. 백업 = 스크래치 Skin_before_1104_user1825.xlsx
  7. 관통탄 크기 0.8배 (그림만, 맞는 판정 그대로)
  8. A 등급부터 일반탄(미사일 제외) 네온 오오라 = 등급 색 빛 두 겹 + 일렁임 (`Bullet.SetAura`, `Art.Glow`)
  9. 합성: **종류·등급 모두 같은 탄알끼리만** (다르면 "같은 탄알끼리만 합성할 수 있습니다", 자리 그대로) · 결과는 그대로 한 단계 위 등급 무작위 종류(10-24 Merge_Weight) — 내 해석, 결과도 같은 종류로 원하면 한 줄
  10. 미사일 폭발 = 등급 색 (흑백 폭발 `Gen/boom_g_0~2`(icon_gen.py boom_gray) x 등급 색 + 뒤에 등급 색 빛) — 캡처 19c_boom_colors
- 버전 코드 3 은 사용자가 18:13 Unity 창 APK 빌드 때 올린 것 · 다음 AAB = 3번 (방치·종료·앱 이름·요청_02 들어감)

## ▶ 재개 메모 (2026-11-04 — 게임 종료 버튼 · 뒤로 가기)
- **진행 상황**: 2번 AAB 비공개 트랙에 올림 → 검토 중 (사용자 11-04) · 14일 끝 11-06 · 프로덕션 신청 11-07~ · 사업자는 11-03 판(개인 계정 그대로 판매 가능 · 통신판매업 신고 끝 · 전환 안 함)
- **사용자 요청 "게임 종료 버튼"**: 설정 창 7번째 줄 [게임 종료](빨강, 창 높이 +150) → `QuitPopup`(Popup.cs, "게임을 종료할까요?" [취소]·[종료] — 종료 = 돈 정리·저장 뒤 Application.Quit, 에디터는 토스트) · 폰 뒤로 가기 = `HUD.Back()`(Escape): 절전 모드면 돌아오기 → 열린 창 있으면 맨 위 창 닫기(X 와 같음, 결과 창은 기본 보상 받음) → 없으면 종료 창 · Popup.Open 이 목록 끝으로 옮겨 "맨 위 = 마지막" · String 4줄(Quit Game 등) · PlayTest 11c 7줄 · **csc 컴파일 OK, Unity 가 열려 있어 배치 시험·캡처(18_settings · 18b_quit_back · 18c_settings_quit)는 아직** → Unity 닫으면 `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.Run --play` → 로그 "[TEST] DONE errors=" · 폰 반영은 **다음 AAB(3번)**
- **→ 11-04 17:45 Unity 닫힌 뒤 배치 시험 errors=0** (11c 7줄 통과, 캡처 `Kachi_Gun/Logs/PlayTest/18_settings · 18b_quit_back · 18c_settings_quit`)
- **사용자 "APK 빌드하면 Unity 가 멈춤"(11-04, `빌드 이슈/APK 빌드 불가.png` = "Building Player · Begin")**: Editor.log 마지막 = 광고 플러그인 `AndroidBuildPreProcessor` 의 "Resolving Android Gradle dependencies." (`PlayServicesResolver.ResolveSync(true)` 강제 정리 — 열린 에디터에선 빌드 도중 끝나지 않음, 배치는 됨 → 10-30 "begin" 멈춤도 같은 원인). 고침: `GoogleMobileAdsSettings.asset` enableGradleBuildPreProcessor 0 · `GvhProjectSettings.xml` AutoResolveOnBuild False · `BuildAab.PrepareAndroidDependencies()`(빌드 때 두 설정 끔 · 배치면 빌드 전에 ResolveSync 직접 · mainTemplate.gradle 에 play-services-ads 줄 없으면 Force Resolve 안내 후 중단) · 빌드 창 버튼은 delayCall 로(OnGUI 안에서 빌드 안 함). 그 전처리의 나머지(최소 API 24 · 템플릿 · Jetifier)는 이미 되어 있음. 멈춘 Unity 는 사용자 허락 받고 강제 종료 · **배치 개발용 APK `Builds/kachizombie-1.0-2-debug.apk`(테스트 광고, 방치·종료 들어감) 2.7분 성공 · aab_check 통과 · mainTemplate 그대로** → **17:59 사용자가 Unity 창 [APK 빌드] 0.9분 성공 = 창 빌드 멈춤 해결 확인**
- **홈 화면 앱 이름 잘림(11-04, `빌드 이슈/어플 제목.jpg`)**: 삼성 런처는 띄어쓰기에서만 두 줄로 나눔("모바일 건강보험증" 은 다 보임) → `AndroidAppName` 한국어 "카피바라 vs 좀비" · 영어 "Capy vs Zombies"(사용자 고름) · productName·스토어 제목은 그대로 · aab_check 기대값도 바꿈 · **폰 확인 대기**(사용자가 Unity 창에서 APK 다시 빌드 → 설치)
- **사용자 요청 "방치 모드"(11-04)**: 게임을 끄거나 백그라운드에 둔 동안 마지막 스테이지에서 사냥한 셈 치고 골드. `SaveData.lastSeen`(저장할 때마다 시각) · `loadedLastSeen`(켤 때 값) → `GM.CheckOffline()`(켜고 1프레임 뒤 · OnApplicationPause(false), 한 번 계산하면 소진) · 초당 골드 `GM.OfflineGoldPerSec` = min(`Stats.SquadDps()`÷좀비 체력, 1÷Spawn_Interval) x 좀비 골드 x `Stats.GoldMulBase`(버프 뺌) x Offline_Rate · `OfflinePopup`(비운 시간 · 최대 N시간 · 스테이지 · 골드, [받기] · [광고 보고 x2], X·뒤로 가기 = 기본 보상, 또 다녀오면 시간 더함) · Config 4줄 **임시값** Offline_Rate 0.5 · Offline_MaxHours 8 · Offline_MinMinutes 5(광고·결제로 잠깐 나간 것 제외) · Offline_AdMul 2 · 기기 시계 뒤로 = 없음 · 옛 세이브(lastSeen 0)는 첫 실행엔 없음 · String 7줄 · PlayTest 11d 10줄 · **배치 errors=0**(캡처 18d_offline · 18e_offline_max) · `balance_sim.py` 에 `offline=True`(하루 24-H 시간 방치): 150챕터 광고 안 봄 684→**649일** · 광고 최대 205→**189일**, 방치 골드 = 전체 골드의 35~39% — 조정은 밸런스 단계에서 · 폰 반영은 3번 AAB

## ▶ 재개 메모 (2026-10-31 — kachigoogoo 사업자 전환 기준으로 남은 작업 다시 짬)
- **구글 공식 문서 확인(10-31)**: 한국 개발자가 유료 앱·인앱 결제 → Play Console 에 사업자 등록 번호 · 통신판매업 신고 번호 · 신고 기관 필수(answer/6223646 · 3255733). 개인 → 조직 전환은 Play Console 안에서 가능: 내 정보 › 웹사이트 인증 → [계정 유형 변경] → 새 사업자 결제 프로필(D-U-N-S) → 연결 · 되돌릴 수 없음 · 전환 뒤 72시간(answer/16260648 · 13634888). 12명·14일 규정은 2023-11-13 이후 개인 계정 대상(14151465). 오늘 처음엔 "사업자 필요 없다"고 잘못 답했다가 정정함 — 정책 질문은 공식 문서부터
- **사용자 상태**: 사업자 등록 끝 · kachigoogoo = 개인 계정 + 결제 프로필 "개인" · **10-31 구글 지원팀에 kachigoogoo 사업자 전환 문의** → 답 대기. 통신판매업 신고·D-U-N-S 는 아직(확인 안 됨)
- **`남은_작업_정리.html` 새 키 `kachigun-todo-1031`** (42항목, 이전 판 백업 = 스크래치 kachigun_todo_before_1031.html · 1030b 체크 n-console·n-website 는 끝난 것으로): ① n-upload2(오늘) ② 프로덕션 ③ **사업자 전환 b-support·b-duns·b-tongsin·b-website·b-convert·b-korea·b-payout·b-check** + "안 될 때"(zkfpf1 전환 = 이전 불필요 / 새 조직 계정) ④ 이전(조건: 출시 + 전환 끝 + 72시간) ⑤ 결제 ⑥ 재생 확인 ⑦ 나중. 불도깨비 문서는 ② 한 줄(biz-follow)로 이 ③ 을 따라감
- **재개하면**: 지원팀 답 메일 있으면 그 기준으로 두 문서 고침 → `PYTHONUTF8=1 python tools/todo_checks.py`

## ▶ 재개 메모 (2026-10-30 마무리 — 2번 AAB 다시 구움, 사용자가 올릴 차례)
- **지금 상태**: 2번 AAB `Kachi_Gun/Builds/kachizombie-1.0-2.aab`(15:56 배치로 다시 구움 — 사용자 Unity 빌드가 "begin" 창에서 멈춤, 내용은 09:44 판과 같음 · 그 판 백업 = 스크래치 kachizombie-1.0-2_0944.aab) · aab_check 전부 통과 · git 의 csv 5개는 줄바꿈만 다름(내용 같음), PackageManagerSettings·GvhProjectSettings.xml 은 Unity 가 만든 기록
- **사용자 차례** (`남은_작업_정리.html` 키 **kachigun-todo-1030b**): ① n-console 앱 콘텐츠 답(광고·광고 ID·데이터 보안) → n-website → **n-upload2 2번 AAB 10-31 까지** → n-adtest · 14일 끝 **11-06**, 프로덕션 신청 **11-07~** → "프로덕션 신청 답 만들어 줘"
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → 체크·의견 반영 · AAB 가 또 필요하면 Unity 닫고 `bash tools/unity_batch.sh KachiGun.EditorTools.BuildAab.Build` → `PYTHONUTF8=1 python tools/aab_check.py` · push 는 사용자(`! git -C "D:/00 Final_Game" push`)

## ▶ 재개 메모 (2026-10-30 낮 — `지금 상태.txt`: 새 계정으로 이전 계획 + 선행 작업)
- **사용자 상태(10-30)**: 앱은 **zkfpf1@gmail.com** 개발자 계정(FIBE·개인, 사업자 등록 불가)에 있음 · 새 개발자 계정 **kachigoogoo@gmail.com** = 개인사업자 등록 + 결제 프로필 작성 끝 · 비공개 테스트 중(10-24 제출·12명) → 끝나면 kachigoogoo 로 앱 이전
- **정한 순서** (`남은_작업_정리.html` 새 키 **`kachigun-todo-1030`**, 42항목, 이전 판 백업 = 스크래치 todo_backup_1026.html — 1026 체크·의견 0개): ① 2번 빌드(실제 광고 + 결제 코드 꺼 둠) 11-02 전 → ② 14일 끝(~11-08) 프로덕션 신청·출시(옛 계정, 결제 없음) → ③ 앱 이전(mv-account 계정 유형 확인 · mv-admob 광고 수익 받을 곳 결정 · 거래 ID · 신청/승인 · 라이선스 키 → `키 보관/google_play_license_key.txt`) → ④ 새 계정에서 설문 → 3번 빌드(키) → 내부 테스트 → 라이선스 테스터 → 상품 5개 → 시험 결제 → 프로덕션. 이유: kachigoogoo 가 개인 계정이면 옮긴 앱에 12명·14일을 다시 요구할 수 있음(구글 안내에 없음 — 확인 못 함), 옛 계정엔 결제 프로필 만들지 말 것
- **10-30 한 것**: 패키지 `com.google.ads.mobile` 11.5.0(OpenUPM, JumpJump 와 같음) + `com.unity.purchasing` 5.4.4 · `Assets/Plugins/Android` gradle 템플릿(JumpJump 것) · `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`(앱 ID ~5156919833) · `Core/AdService.cs`(AdIds·실제 보상형·UMP·MainThread, noAds 면 바로 보상, 에디터는 바로 보상) · `Core/Iap.cs`(불도깨비 Iap 를 가져옴: KRW 줄 = 상품, NoAllAds·AutoUpgrade = 영구(OnPurchasesFetched 로 되살림), 다이아 3 = 소모, 키 없으면 폰에서 원화 줄·자동강화 버튼 숨김, 에디터 가짜 결제) · `UnityPurchasing/generated/GooglePlayTangle.cs` 빈 키 · `Editor/IapTools.cs`(키 넣기·결제·광고 점검·`CompileAndroidBatch`) · 자동강화 기능(GM.AutoUpgradeTick 0.5초 가장 싼 강화, HUD 버튼 ON/OFF) · SaveData noAds/autoUpgrade/autoOn/iapOrders · BuildAab: `-debug` APK = `KACHI_TEST_ADS`(구글 테스트 광고) · PlayTest 11b 7줄 → **errors=0** · String 15줄 · `aab_check.py` 2번 기준(AD_ID·BILLING·AdMob ID 있어야 통과, APK 도) · `compile_check.sh` 결제 dll 참조
- 문서: `스토어 등록/게임설정_답안.html` 맨 위 ★(2번 빌드용 광고·광고 ID·데이터 보안 답, 웹사이트 = https://jeongjoonghee.github.io — app-ads.txt 같은 pub ID 이미 있음) · `개인정보처리방침.html` 새 판(광고·결제) — **10-30 배포 끝**(사용자 "배포해도 돼", Version 1dd83685 · 서바이벌 저장소 커밋 2aa6cdb, push 는 사용자 몫)
- **빌드 끝(10-30)**: 개발용 `Builds/kachizombie-1.0-1-debug.apk`(테스트 광고) · **`Builds/kachizombie-1.0-2.aab`**(versionCode 2, 실제 광고) — aab_check 전부 통과. 사용자 몫 = n-console(앱 콘텐츠 답) → n-website → n-upload2 · push 는 자동 승인에서 막힘 → 사용자가 `! git -C "D:/00 Final_Game" push`
- **10-30 2차(사용자 의견 반영)**: n-scope·k-bullet = 추천대로(1번) → **AAB 다시 안 구움** · k-date = **10-24** → 14일 끝 **11-06**, 프로덕션 신청 **11-07~**, 2번 AAB 는 **10-31 까지** 올리기 · n-console 메뉴 위치(모니터링 및 개선 › 정책 및 프로그램 › 앱 콘텐츠 / 맨 위 검색창) 문서에 적음 · n-website = 심심할 때 하는 게임 사이트여도 괜찮음(app-ads.txt pub 같음 확인), 원하면 FIBE 게임 목록 첫 화면 만들어 줄 수 있음 · Chrome 확장 연결 안 돼 Play Console 직접 확인은 못 함 · 같은 날 문서 정리: 끝난 6개를 "끝난 것"으로, 새 키 **kachigun-todo-1030b**(37항목), ⑥ d-site 추가, 백업 = 스크래치 todo_backup_1030a.html
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → 사용자 진행(n-console · n-website · n-upload2) 확인

## ▶ 재개 메모 (2026-10-26 오후 — 소리 검토)
- 사용자가 소리를 넣음 (생성형 = **코드 합성** `Kachi_Gun/Assets/Scripts/Core/AudioManager.cs`, 효과음 16·배경음 2, 호출 10개 파일) → 자동 시험 errors=0, 커밋함
- 검토: `tools/sound_review.py`(AudioManager 식을 파이썬으로 따라 만들어 wav·측정, 결과 `사운드_검토_wav/`(.gitignore)·`tools/_sound_metrics.json`) → **`사운드_검토.html`** (키 `kachigun-sound-1026`, 읽기 `python tools/todo_checks.py 사운드_검토.html`)
  - 결정 7: `f-bgm` 배경음 8초 반복(추천 코드로 40초쯤 4~6구간) · `f-dead` 좀비 죽음 폰 스피커 3%·보스 경고 27%(추천 한 옥타브 위) · `f-coin` 돈 소리 총보다 9dB 크고 높낮이 1.55배 고정(추천 절반·0.1초·맨 위면 처음으로) · `f-late` 후반 16채널 꽉 참(추천 전투 10칸·종류당 초당 8번) · `f-mine` · `f-switch` 보스 배경음 겹쳐 바꾸기 · `f-alike` 합성/보스 처치/승리 비슷
  - 찢어짐 없음(후반 최대 -4.2dB) · 크기 순서 맞음
- 남은_작업_정리: u-sound 지움, d-sound → `d-sound2`(소리 다듬기)
- **10-26 사용자 "추천대로" → 7개 전부 고침** (AudioManager.cs): 배경음 = 구간(Section)+드럼 `BuildSongClip` (일반 40초 5구간 · 보스 38.4초 6구간) · 죽음 480→960+노이즈 · 보스 경고 옥타브 위 · 맞음 420→130 · 실패 3겹 · 돈 0.225·0.1초·1.55 넘으면 1.0 · 무기 0.125초(초당 8)·빨리 쏘면 65%까지 작게 · 전투 채널 0~9 / 중요 10~15 · 광산 0.28·0.08초 · 배경음 플레이어 2개 0.5초 겹쳐 바꾸기 · 보스 처치 낮은 톱니+위 사각+쿵 · 승리 끝음 3배. `tools/sound_review.py` 도 같은 값, 고치기 전 wav = `사운드_검토_wav/before/`, 측정 `_sound_metrics_before.json`. PlayTest 배경음 길이 검사 · errors=0

## ▶ 재개 메모 (2026-10-26 — 비공개 테스트 진행 중, 남은 작업 문서 다시 짬)
- 사용자: "10월 24일에 비공개 테스트 넣었어". 1024 목록 체크 = ①결정 6·②10개·③3-1~3-6·검토·참여 링크·테스터 12명 확인 · **서명 키 백업(y-keybak)만 안 함**. 게임 파일은 10-24 제출 뒤 안 바뀜(git 깨끗)
- `남은_작업_정리.html` 새 키 **`kachigun-todo-1026`** (32항목, 이전 백업 = 스크래치 todo_backup_1024.html): ① `y-keybak`·`k-date`(12명 채운 날 → 14일 끝 11-08~09 맞추기)·`k-bullet`(기본탄 Bullet_06 그대로? 추천 그대로) ② `u-scope2`(추천 광고+결제 같이 2번 빌드, 11-02 전)·`u-ads`(추천 보상형+전면)·`u-iap`(9상품) ③ `u-admob`→`키 보관/admob.txt` · `u-payprofile`(FIBE 계정 결제 프로필, 불도깨비에서 만들었으면 그대로) · `u-upload2`(앱 콘텐츠 광고·광고 ID·데이터 보안·콘텐츠 등급 먼저 바꾸기) · `u-pay` · `u-license`(→ `키 보관/google_play_license_key.txt`) · `u-sound` ④ `d-ad`·`d-iap`(서바이벌 Unity IAP 5.4.4 코드 가져옴, Shop Product_Id)·`d-test2`·`d-aab2`(1.0 코드 2)·`d-answers2`(개인정보처리방침 재배포는 허락 받고) ⑤ 프로덕션 ⑥ 재생 확인 9
- 10-26 추가: 사용자 "사업자 등록 아직" → ② `u-biz` 추가 (개인 계정이 인앱 결제로 수익 내면 결제 프로필 전체 주소 스토어 공개 · 유형 못 바꿈 → 추천 = 2번 빌드는 실제 광고 + 결제 [초안] 꺼 둠, 사업자·주소 정한 뒤 결제 켬)
- 10-26 상품 정리 (사용자 지시): Shop.xlsx 결제 상품 5개만 — 모든 광고 제거 9,900원 · 자동강화 5,900 · 다이아 한 줌 2,900 · 주머니 5,900 · 상자 11,900 (Price_Type **KRW**, Price_Value 숫자, 화면 `ShopPopup.KrwText` → "9,900원"/"KRW 9,900"). 뺀 것: remove_forced_ads · perma_buff · mine_ticket · hotdeal_laser · gold_instant_30m(다이아 골드 상자 — PlayTest 골드 상자 검사는 줄이 없으면 건너뜀). 자동 시험 errors=0 (17_shop.png). u-iap 끝 → u-ads 추천을 "보상형만"으로 바꿈
- ⚠ `balance_apply_1020.py --apply/--retune` 은 `_backup_1020` 에서 표를 다시 만들어서 **10-24(미션 번갈아·Merge_Weight 등)·10-26(상품) 변경을 되돌림** — 다시 돌릴 일이 생기면 먼저 도구에 그 변경을 옮길 것
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → ①② 답 읽고 ④ 순서대로

## ▶ 재개 메모 (2026-10-24 저녁 — 비공개 테스트 제출 준비 ② 진행)
- 사용자 결정: 합성 확률 = **일반탄 각 18% · 레어탄(레이저·미사일) 각 14%** (Weapon_Master `Merge_Weight (%)` 칸, `Tables.RandomType`) → 시뮬 150챕터 광고 최대 205일 · 안 봄 684일 (밸런스는 마지막에)
- ① 결정 6개 끝: 패키지 **com.zkfpf.kachizombie** · 이름 카피바라vs좀비 / Capybara vs Zombies (스토어 제목 "카피바라vs좀비: 방치형 슈팅") · 지금 게임 그대로 · 개인정보 = 서바이벌 랭킹 서버 `/kachigun-privacy` · 규랩스 · 대한민국
- ② 한 것: 자동 시험 0오류 + 영어 화면(`PlayTest.RunEn` → Logs/PlayTest/en) · [테스트용] 버튼 `#if UNITY_EDITOR` · `Editor/BuildAab.cs`(메뉴 카치건 > AAB/APK 빌드·버전 +1·안드로이드 설정 맞추기) · `AndroidAppName.cs`(values=영어, values-ko=한국어) · 아이콘 `tools/app_icon_gen.py` + `AppIconSetup.cs` · 서명 키 `키 보관/upload.keystore`(별칭 kachizombie, 비번.txt — **출력 금지**, SHA1 C1:61:07:7F…) · `스토어 등록/` 개인정보처리방침.html · 스토어_등록정보.html · 게임설정_답안.html · `tools/store_graphics.py` + `PlayTest.RunStore`(스토어 캡처)
- **개인정보처리방침 배포 끝** (사용자 허락): https://survival-ranking.jeongsan-license.workers.dev/kachigun-privacy · 서바이벌 저장소에 커밋 366788c (push 안 함 — 서바이벌은 사용자 몫). 고치면 `스토어 등록/개인정보처리방침.html` → `D:\00 Survival\server\src\kachigun-privacy.html` 복사 → `npx wrangler deploy`
- **② 전부 끝 → 다음 = 사용자 ③ Play Console 7단계** (`남은_작업_정리.html`). AAB = `Kachi_Gun/Builds/kachizombie-1.0-1.aab`

## ▶ 재개 메모 (2026-10-24 오후 — `추가 요청/요청_01.docx` 반영, 중간에 터미널 꺼져 이어서 끝냄)
- 반영: ① 미션 보상 = 단계마다 골드 → 다이아 → 골드 번갈아 **한 종류만**(두 단계 합은 예전 30:70 과 같음, 시뮬 영향 +1일) ② 총알 이름 `종류_등급`(기본탄_D·산탄_D·속사탄_D·관통탄_C·레이저탄_S·미사일탄_S …, 영어 `Basic Round_D` 등) ③ 총알 아이콘 = 그림 전체(`Art/Bullet/icon_<type>`, Bullet_Spec Icon_Path) · 기본탄 발사체 = **Bullet_06**(`bullet_plain`, 문서엔 Bullet_09 라고 돼 있으나 그 파일 없음 → 사용자 확인 대기) · 속사탄 = Bullet_01 ④ **기본 4종 S~SSU 36줄** (공격력 = A 줄 × 등급 성장 누적 × 0.5, 나머지 사양 A 와 같음, Impl_Note 에 "10-24") · Weapon_Grade_Growth Available_Types 6종 ⑤ 영어 전환 안 되던 것 = 설정 창 icons 배열 3칸 → 4칸(언어 줄에서 오류) ⑥ **보급품 그림 25장** `tools/supply_icons.py`(리소스/Supply.png 5x5 → `Art/Supply/supply_01~25.png`, 배경·글자·워터마크 제거) + Supply.xlsx **Icon 칸**(그림 이름, 비우면 상자 아이콘) ⑦ Shop 핫딜 설명 "레이저탄_S 즉시 지급"
- **결정 대기 `p-merge`** (남은_작업_정리.html ①): S 이상 합성이 6종 균등이라 150챕터 광고 최대 150→198일 · 안 봄 539→673일. 추천 = Weapon_Master 에 Merge_Weight 칸
- Unity 열려 있어 **자동 시험 못 함**(컴파일 검사만 OK). PlayTest 에 10-24 검사 2개 추가(S~SSU 6종·약함·이름 / 총알·보급품 그림) → Unity 닫고 `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.Run --play`

## ▶ 재개 메모 (2026-10-24 — 사용자 "오늘 비공개 테스트 요청하려고 해, 남은 작업 상세히")
- `남은_작업_정리.html` 을 **비공개 테스트 제출 기준으로 다시 짬** (키 **`kachigun-todo-1024`**, 47항목, 이전 페이지 백업 = 스크래치 todo_backup_1021.html — 1021 키 체크·의견은 0개였음)
  - ① 결정 6: `p-pkg`(추천 com.zkfpf.capybaravszombie) · `p-enname`(Capybara vs Zombies · 스토어 제목 "카피바라vs좀비: 방치형 슈팅") · `p-scope`(추천 = 지금 게임 그대로 오늘 제출, 광고·결제·소리는 14일 동안 업데이트) · `p-privacy`(추천 서바이벌 랭킹 서버 `/kachigun-privacy`, 고르면 배포 허락) · `p-testers`(규랩스) · `p-country`(대한민국)
  - ② 내 몫 순서: `m-test` 자동 시험 → `m-clean` [테스트용] 버튼 삭제 → `m-settings` 패키지·1.0(1)·min 24·target 36·IL2CPP ARM64·앱 이름 한/영 → `m-icon` → `m-key`(키 보관\, 비번 출력 금지) → `m-aab`(서바이벌 BuildAab.cs 가져와 배치 빌드 → Builds/capybaravszombie-1.0-1.aab, AD_ID 없음 점검) → `m-shots`·`m-text`(→ `스토어 등록\`, 서바이벌 store_graphics.py·스토어_등록정보.html 방식) → `m-privacy` → `m-answers`(`스토어 등록\게임설정_답안.html`, 서바이벌 게임설정_10항목.html 고쳐 씀 — 광고 없음·광고 ID 아니요·로그인 없음·데이터 수집 없음·13세 이상)
  - ③ 사용자 Play Console 7단계(`y-app`~`y-keybak`) · ④ 검토 뒤 14일(`w-*`, 규랩스 요청 글은 내가) · ⑤ 14일 동안 업데이트(`u-ads`·`u-iap` 결정, AdMob·결제 프로필·소리·보급품, 내 몫 광고·결제·소리·클라우드(선택)) · ⑥ 프로덕션 · ⑦ 재생 확인
- 10-24 확인한 상태: 10-20 이후 바뀐 파일 없음 · Unity 닫혀 있음 · 네트워크 코드 없음 · Unity 서비스(분석) 꺼짐 · `키 보관/`·`*.keystore` 는 .gitignore 에 있음 · Unity 6000.0.84f1 에 AndroidPlayer 설치돼 있음
- **재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` → ① 결정 읽고 ② 순서대로. 사용자가 "추천대로 진행해 줘" 하면 ① 전부 추천안

## ▶ 재개 메모 (2026-10-20 밤 마무리 — 사용자 "다음에 작업할 수 있게")

**재개하면 이 순서로**
1. `Get-Process Unity` — Kachi_Gun 이 닫혀 있으면 먼저 자동 시험: `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.Run --play` (10-5~10-7 = 광고 다이아·미션 다이아+골드·영어, 아직 한 번도 안 돌림) → 영어 화면 캡처 → Unity 가 만든 `.meta`(Loc.cs·ProjectInfo.cs·skin_17/gun_17·String.csv·c_17.txt) 커밋. 열려 있으면 `bash tools/compile_check.sh` 만
2. `PYTHONUTF8=1 python tools/todo_checks.py` (키 **`kachigun-todo-1021`**, 28항목) → 체크·의견 반영. 문서 = `남은_작업_정리.html` (10-20 밤 새로 짬: ① 지금 바로 `u-priority`·`u-close` ② 재생 확인 `s2-*` ③ 리소스 `a2-supply`(supply_01~25.png 규격)·`a2-sound` ④ 스토어 `st-pkg`(추천 com.zkfpf.capybaravszombie)·`st-enname`·`st-iap`(9상품)·`st-ads`(전면 광고 여부)·`st-console`·`st-admob`(→ `키 보관/admob.txt`)·`st-pay`·`st-keybak`·`st-check-assets`·`st-privacy`(추천 서바이벌 랭킹 서버 /kachigun-privacy)·`st-closed` ⑤ 내 몫 `d2-ad/iap/store/sound/cloud` ⑥ `r2-*`). 이전 페이지 백업 = 스크래치 todo_backup_1020b.html
3. 사용자 우선순위(`u-priority`) 답에 따라 진행. 추천 = 광고·결제 + 스토어 준비 (서바이벌 `D:/00 Survival/스토어 등록/`·`게시 과정` 흐름 참고, 개발자 FIBE · jjhfibe@gmail.com)
- git: 커밋·push 는 내가 함 (origin = GitHub JeongJoongHee/KachiGun, main)
- 밸런스 다시 돌릴 땐 `python tools/balance_apply_1020.py --apply`(저장 값) / `--retune`(저장 값에서 다시 맞춤) — 항상 `Table/_backup_1020/` 에서 다시 씀. 사용자가 xlsx 를 직접 고쳤으면 먼저 확인할 것

## ▶ 재개 메모 (2026-10-20 — 남은 작업 의견 23개 반영)

**10-20 2차 결정**: 광산 = 보스 던전 1회의 **절반**(`MINE_RATIO` 0.5) → `--retune` 으로 다시 맞춤: M 0.880, 광고 최대 150챕터 149일(2h 175·10h 119), **광고 안 봄 538일 = 그대로**(사용자: 광고를 봐야 하는 구조), 무료 다이아 31%(광산 54%·보스 40%) · "무료3:결제7" 해석 맞음 · 슬롯 골드·미션 골드 그대로 · **사냥 안 만듦**(스테이지 늘리는 방향, 표 끝 너머 자동 계산) · 앱 이름 확정. 남은 결정 = 우선순위(g2-priority)

**재개하면**: `PYTHONUTF8=1 python tools/todo_checks.py` (키 `kachigun-todo-1020`) → 체크·의견 반영. Unity 열려 있으면 `bash tools/compile_check.sh` 만, 닫혀 있으면 자동 시험(10-5~10-7 새로: 광고 다이아·미션 다이아+골드·영어 글자).
**10-20 한 것** (커밋 0b56019, git 저장소 새로 — push 는 사용자 몫: `git push -u origin main`)
- 밸런스: `tools/balance_apply_1020.py` — 항상 `Table/_backup_1020/`(10-20 전 표)에서 다시 씀. 맞춘 값은 `tools/balance_1020_params.json`, `--apply` = 맞추기 없이 표만 다시. 결과 `tools/balance_1020.json` → 밸런스_점검.html 맨 위
  - 광고 최대·하루 4시간 = 50챕터 21일·100챕터 63일·150챕터 146일 / 2시간 168일 / 10시간 121일 / **광고 안 봄 452일**(결정 대기)
  - 골드 1/2 · 무료 다이아 = 살 수 있는 것 전부(214만)의 30% (보상 배율 M 0.577: 도전·보스 던전·광산·미션) · 광산 티켓 1장 = 같은 챕터 보스 던전 1회 보상(무료 다이아 69% 가 광산 — 결정 대기) · 슬롯 강화 골드 = 그 챕터 수입 10분 · 처치 미션 1단계 ≈ 1.5챕터 · 스테이지 미션 Max_Tier 150 · 합성 1·2·4·8
  - 시뮬레이터 `balance_sim.py` 에 광고 다이아·미션 골드·광산 실제 보석·슬롯 강화 골드 모으기 추가. xlsx → csv 는 `python tools/xlsx2csv.py` (Unity 열려 있어도 됨)
- 게임: 상점 [무료 다이아] 광고 40 x 하루 3(`AdGems_Daily/Amount`, 상점 빨간 점) · 미션 보상 다이아 30%+골드 70%(`Mission_Gem_Ratio`, `Gem_Gold_Kills` 6) · 스킨 17개(Skin_17 해적 선장 그림·뼈대, 18~30 삭제) · 펫/탈것·패스 폐기 · 앱 이름 `Editor/ProjectInfo.cs`
- **영어**: `Core/Loc.cs` (`L.T("한국어")`, `L.F`), 표 `Table/String.xlsx` 285줄 (Key 한국어·EN), 새 글자는 `python tools/strings_collect.py`. 설정 → 언어 버튼(씬 다시 불러옴). 긴 글자 칸은 `UIKit.Fit`
- 확인 대기: 남은_작업_정리.html ①(광고 안 봄 452일·무료3:결제7 해석·광산 비중·슬롯 골드·미션 골드 환산) ②(사냥 3안·우선순위·push) ③ 재생 확인(영어 화면 아직 캡처 못 함)

## ▶ 재개 메모 (2026-10-19 밤 마무리 — 사용자 "다음에 이어할 수 있게")

**재개하면 이 순서로**
1. `Get-Process Unity` — Kachi_Gun 이 열려 있으면 배치 시험 불가(컴파일 검사 `bash tools/compile_check.sh` 만)
2. 아래 "확인 대기" 를 사용자에게 물어 다음 작업 정하기
3. 수치를 고칠 땐 **xlsx(`Kachi_Gun/Table/`)가 원본** — csv 는 직접 고치지 말 것. 바꾼 뒤 `bash tools/unity_batch.sh KachiGun.EditorTools.TableConverter.RunBatch` → 자동 시험 → `python tools/balance_sim.py` 로 기간 확인

**지금 상태 (10-19 끝)**
- 기획 표 xlsx 15개 → csv 자동 변환(재생할 때·메뉴), 게임 전부 표로 동작. 보급품·총알 슬롯 강화·분해·미션 5종·골드 상자 있음
- 밸런스: **하루 4시간·무과금·광고 안 봄 = 150챕터 182일(6달)**. 강화 표는 `tools/balance_apply_1019.py`(K = 구간별 [0.47,0.47,0.47,0.47,0.45]) 가 `Player.xlsx`·`Config.xlsx`·`Buff.xlsx`·`Shop.xlsx`·`Unlock.xlsx` 를 백업(`Table/_backup_1019/`, 사용자 원본)에서 다시 씀 — **다시 돌리기 전 그 5개를 백업에서 되돌린 뒤 실행**
- 공속 상한(0.06초) 넘침 → 공격력 1:1 (`Stats.SpeedOverflow`), 공속 강화도 곱으로 성장, 광고 배율 x2
- 자동 시험 오류 0 (10-19 밤 마지막)

**확인 대기 (사용자 답 필요)**
- **광고를 계속 켜면 32일**에 끝남(무과금 182일) — 광고 배율·대상(골드만 등) 다시 정할지
- 100→150챕터가 14일로 빠름 — 후반만 더 느리게 다듬을지 (`balance_tune.candidate(k=[…])` 구간별)
- 밸런스 남은 것(`밸런스_점검.html` 2장): 다이아 수입 ≪ 쓸 곳(총알 SSU·슬롯 강화) · 미션 목표가 실제 진행과 안 맞음(처치 14단계에서 멈춤, 스테이지 137단계부터 불가) · 광산 보상 작음 · 슬롯 강화 골드 비용 의미 없음
- 총알 슬롯 강화를 "장착 칸마다"로 해석함 — 총알마다로 바꿀지
- 스킨 17~30 그림 없음(기본 그림) · 보급품 아이콘(상자+등급 색) 임시
- 게임 이름 · 스킨 이름 · 다음 우선순위(펫/탈것 · 사운드 · 광고/결제 SDK) · git 저장소 만들지

**보여 줄 문서**: `구현_정리.html`(전체 정리) · `밸런스_점검.html`(밸런스, 맨 위 = 최신 6달 결과)
**남은 작업 체크리스트 (10-19 작성)**: `남은_작업_정리.html` — 위 "확인 대기" + 재생 확인·리소스·없는 시스템·출시 전 정리 32항목. 체크·의견은 Chrome localStorage(키 `kachigun-todo-1019`) → `PYTHONUTF8=1 python tools/todo_checks.py` 로 읽음. 사용자가 "남은 작업 반영해 줘" 하면 이걸 먼저 읽을 것

## ▶ 10-19 밤 8 — 목표 6달로 다시 (사용자 "하루 4시간 무과금 기준 6달")
- `tools/balance_apply_1019.py` K = 구간별 [0.47, 0.47, 0.47, 0.47, 0.45] (백업에서 되돌린 뒤 다시 씀). 비용 x1.1509·1.0819·1.0537·1.0362·1.0268 / 성장 x1.0294·1.0155·1.0102·1.0069·1.0050
- 결과(광고 안 봄): 10챕터 4일 · 50챕터 73일 · 100챕터 168일 · **150챕터 182일**. 끝에 총알 SU·SU·U, 스킨 30, 보급품 25, 보스 던전 Lv 137. 자동 시험 오류 0
- **광고를 계속 켜면 32일** (x2 가 공격력·골드 둘 다라 강화 성장이 느릴수록 영향이 커짐) — 사용자에게 알림
- 남은 모양 문제: 100→150챕터가 14일로 빠름 (후반은 다이아·총알 등급이 끌고 감). 구간별 K 로 고를 수 있음 (`balance_tune.candidate(k=[…])`)
- 시뮬레이터 반복 사냥 계산 단위 30분(balance_sim.py)

## ▶ 10-19 밤 7 — 밸런스 적용 (사용자 결정: 목표 2달 · 강화표 수정 OK · 공속 넘침 → 공격력 1:1 · 광고 x2)
- `tools/balance_apply_1019.py`(K=0.505) 가 `Player.xlsx` Gold_Upgrade 를 다시 만듦: 구간 Lv 80/250/500/1000, 레벨/스테이지 2, 공격력·공속·돈 셋 다 같은 비율로 곱 성장 (구간별 비용 x1.1534·1.0831·1.0545·1.0367·1.0275 / 성장 x1.0317·1.0167·1.0109·1.0074·1.0056). 칸 이름 `Spd_Add_Per_Lv` → `Spd_Growth_Rate`(Tables 가 있으면 곱으로 이어 계산). Config Bracket_Growth_Rules 도 같은 값. 원본 백업 `Kachi_Gun/Table/_backup_1019/`
- 광고 x2: Buff.xlsx(buff_atk·buff_gold·dungeon_ad_x3 = 2, 이름/설명) · Config BuffMul·AdMultiplier 2 · Shop·Unlock 글자. 화면 글자는 `HUD.BuffX()`·결과 창이 표에서 읽음. 영구 3배 패키지는 그대로
- `Stats.SpeedOverflow()`: 상한 없는 간격 < Min_Fire_Interval 이면 그 비율을 `Damage` 에 곱함. 무기 창에 "넘친 공속 → 공격 xN"
- 결과(게임 csv 로 시뮬레이션): 4시간·광고 안 봄 61일 · 광고 계속 26일 · 2시간 78일 · 10시간 45일. 자동 시험 오류 0 (공속 넘침 1:1 시험 추가)
- 남은 밸런스: 다이아 수입 vs 쓸 곳 · 미션 목표 · 광산 보상 (밸런스_점검.html 2장)

## ▶ 10-19 밤 6 — 밸런스 점검 (사용자 "지금 테이블로 전체 밸런스 점검") → `밸런스_점검.html`
- 시뮬레이터 `tools/balance_sim.py`(csv 를 게임 식 그대로, 하루 4시간·최적 구매 가정) · 후보 `tools/balance_tune.py`
- 결과: 지금 표 = 150챕터 58시간(광고 계속 8시간). 6~25챕터만 벽(약 50시간), 25챕터 뒤 폭주(골드 강화 후반 구간 돈 성장 ≈ 비용 성장). 공속 상한 0.06초에 13챕터 도달(속도 강화 헛돈, 느린 총 압도) · 무료 다이아 ≈ 쓸 곳의 1% · 처치 미션 14단계에서 멈춤·스테이지 미션 137단계부터 불가
- 후보: Gold_Upgrade 구간을 레벨 80/250/500/1000, 레벨/스테이지 2, 공격력 성장 = 체력 성장^0.6 → 121시간(30일), 고르게. **xlsx 수정·공속 넘침→공격력 등은 사용자 허락·전체 길이 결정 대기**

## ▶ 10-19 밤 5 — 기획 표(xlsx) 적용 (사용자가 `Kachi_Gun/Table/` 에 xlsx 15개)
- **변환**: `Editor/XlsxReader.cs`(xlsx 직접 읽음, 설치 없음, 수식 = 저장된 계산값) + `Editor/TableConverter.cs` — 메뉴 `카치건 > 표 변환 (xlsx → csv)`, **재생 누를 때·에디터 열 때 xlsx 가 바뀌었으면 자동**(시각 = `Library/KachiGunTables.stamp`), 배치 `TableConverter.RunBatch`. 시트 하나 = csv 하나, 이름 = 시트 이름에서 `_150`·`_1500`·`_150Ch` 를 뗌. 바뀐 csv 만 씀. 엑셀로 열어 둬도 읽음
  - 검증: 변환 결과를 openpyxl 값과 6만 칸 대조 → 차이 0
- 예전 csv 5개(Config·Weapon·Skin·Zombie·Mission) 삭제 → 새 csv 24개. `Tables.cs` 새로 씀: 칸 이름의 `(초)` 같은 단위는 떼고 읽음(`Head()`), 표 끝 너머(스테이지 750·강화 1500·도전/보스 던전/미션 150)는 마지막 성장률로 이어서
- 표 → 코드: Stage_Table(스테이지별 처치 수·동시 수·간격·체력·골드·보스) · Chapter_Summary(맵 색·이름 → 새 챕터 토스트) · Gold_Upgrade(`Stats.Cost/Power/Speed/Money`) · Player_Base(`Capy.Scale`·조준 각·이동 속도·최소 발사 간격·`Field.Home/Sub` 자리) · Weapon_Grade_Growth(등급 13개 이름·색, `Tables.GradeName/GradeColor`) · Weapon_Master · Bullet_Spec(`Bullet.Fire(spec…)`) · Skin_Table(31) · Zombie_Master(속도 범위·멈춤 거리·키·그림자) · Challenge · Boss_Dungeon · Mine_Ore_Spec(4종, 거대 황금 크리스탈 = 금빛) · Mine_Scaling(보상 배율) · Mission_Master/Tier · Buff_Table(최대 누적 1시간) · Shop_Products(상점 목록) · Unlock_Roadmap(`GM.Unlocked(id)`·`GM.LockMsg(id)`·열림 알림)
- **새 시스템**: 보급품 창 `SupplyPopup`(25종, 6챕터마다 열림, 보유 효과 공격·속도·돈·보스 피해 합산, `S.supplies`) · **총알 슬롯 강화**(무기 창 장착 칸 → [강화], `S.slotLv[3]`, 다이아+골드+성공 확률, 장착 총알 등급이 최대 레벨·효과 배율 — 해석: 표의 "총알 슬롯 강화" 문구대로 칸마다. 사용자 확인 대기) · 분해(인벤토리 → [분해] 다이아) · 미션 보스 처치·총알 합성(`statBossKills`·`statMerges`) · 상점 골드 상자(다이아 100 → 지금 스테이지 좀비 600마리 골드 x 돈 배율)
- 보스 피해 배율: `Bullet.bossMul` → `GM.Damage(t, dmg, from, bossMul)` (보스일 때만)
- 스킨 17~30 은 그림이 없어 `Art.ArtSkin()` = 기본 그림 + 스킨 창 "그림 준비 중"
- PlayTest 10-1~10-4 추가(표 값·보급품·슬롯 강화·D +12 제한·분해·골드 상자·미션 기록) → 자동 시험 오류 0. 배치 변환도 확인(Unity(Mono) 와 .NET 의 아주 큰 수 마지막 자리 표기만 달라 5개 csv 다시 씀, 값은 같음). 캡처 `캡처/기획표_적용_화면들.png`
- 거대 황금 크리스탈 그림 `Gen/gem_gold.png` (`python tools/icon_gen.py gem_gold`) — 표 Sprite_Path 가 UI/icon_gem 이면 Huge 는 자동으로 이 그림
- 구현_정리.html 의 시스템 표·"수치 고치는 곳"·변경 기록·남은 것 갱신

## ▶ 10-19 밤 4 — 보스 시간 제한 + 반복 사냥 (사용자 "추천 방식으로")
- Config `BossTime` 30초. 진행 막대 = 남은 시간(빨강, "보스! N초"). 시간 끝 → `GM.BossFail()`: 보스는 오른쪽으로 걸어 나가 사라짐(`Zombie.Retreat`, 보상 없음) · `S.bossFarm = true`(세이브) · 토스트 "보스 실패! 강화 후 다시 도전하세요"
- 반복 사냥: 좀비는 계속 나오고 골드만 들어옴(처치 수·스테이지 그대로), 막대 = "반복 사냥 중 — 강화 후 보스 도전!" · Stage 아래 빨간 **[보스 도전]** 버튼(콩닥, `GM.ChallengeBoss()`) · 공격력 강화할 돈이 모이면 안내 화살표 다시(`GM.upgradeHint`, 강화하면 꺼짐)
- 멈춘 좀비가 겹치지 않게 stopDist 2.0~4.6 으로 넓힘
- 자동 시험에 3-0 보스 실패→반복 사냥→보스 도전→3-1 추가, 오류 0. 캡처 `캡처/보스실패_반복사냥.png`·`03b_boss_farm.png`

## ▶ 10-19 밤 3 — 배치·톤 (사용자 요청)
- 배너(Stage N-M·보스 등장·던전 이름) → **토스트**로 통일(`HUD.Banner` = 색 글자 토스트, 큰 글자 배너 삭제), 토스트 판 800x100 + 뜰 때 살짝 튐
- 강화 카드 3장 + 이름을 **한 판(panel_brown, `upgradePanel`)** 으로 묶음
- 오른쪽 줄: 공격 x3 → 골드 x3 → **절전모드**(나무 받침 + i_pause_w, -554) → **자동강화**(맨 아래, -694). Stage 아래 절전모드 버튼은 없앰
- 배경: `tools/side_map.py` 에 TONE(감마 0.78·×1.06·+6) → 평균 밝기 64 → 95
- 강화 안내 화살표 = 처음 쓰던 노란 화살표 Gen/arrow 로 되돌림(사용자 요청, icon_gen.py RETIRED 에서 arrow 뺌). Unity 열려 있어 시험 못 함 → 이어서 "두껍지 않고 샤프하게": icon_gen.arrow() 를 4배 크게 그려 줄이는 매끈한 날렵한 화살표(192px, 도트 아님)로, ArtImport 에서 arrow.png 만 Bilinear
- 이어서: 토스트 판 투명(글자 44·외곽선 4만) · 카피바라 1.2배(`Capy.Scale`, 루트 크기라 총·그림자·총구 같이) — 자동 시험 오류 0, 캡처 `캡처/배치_톤_캐릭터1.2배.png`

## ▶ 10-19 밤 2 — UI 팩 적용 (사용자가 리소스/ 에 도트 UI 팩 추가: Woods Journey·Buttons·Settings·Shop·Win_loose·Levels·Main_tiles·Icons 등)
- `tools/ui_kit.py`: 팩에서 부품 60개를 잘라 5배(NEAREST) → `Art/Kit/*.png` (원본 안 건드림). 9-slice 테두리 = BORDER(파이썬)·`Art.Kit()` 의 kitBorder(C#) 같은 값. 미리보기 `tools/_preview/ui_kit.png`, 부품 찾기용 번호 그림 `tools/_preview/kitidx/*.png`
  - 밝은 아이콘 `*_w`(갈색 받침 위용) · `badge`(빨간 ! 알림) · `outline`(흰 테두리 → 등급색 곱함)은 스크립트가 색을 바꿔 만듦
- `UIKit`: Panel = 양피지 창(초록 제목줄+X), ColorBtn = 색에 따라 초록 버튼/나무 버튼(회색 = 꺼짐 색), KitBtn·KitImg·TileBtn(나무 받침+아이콘)·Row(창 안 줄 = 둥근 나무판)·SetOn·Ink(양피지 위 갈색 글자)
- 바뀐 곳: 모든 창(제목줄·X 는 투명 버튼) · 확인 창(초록 [시작]/[확인]) · 결과 창(성공 별 3개 / 실패 파란 X) · 스킨·상점·미션·설정 줄 · 무기 창 칸(황토 칸 + 등급색 테두리) · 미션·진행·체력 막대(UI 팩 막대) · HUD 설정(톱니)·상점·미션(트로피)·버프(나무 받침)·자동강화(나무 ▶)·절전모드·골드/다이아 바탕·도전·챕터 마디(동그라미)·총알 칸·아래 버튼 줄·자물쇠·알림 ! · 안내 화살표(초록 ▼) · 토스트·던전 바탕
- **안 쓰는 그림 40장 삭제(사용자 요청)**: Gen 9(gear·mission·auto·arrow·lock·crate·bolt·moon·round_line) · UI 30(예전 UI.png 조각: btn_*·plank_*·panel_*·card_1~3·card_base·edge_*·statbox_*·stat_spd·icon_sword) · Map/main_map. 도구가 다시 만들지 않게 icon_gen.py RETIRED, slice_assets.py RETIRED → 중간 재료는 `tools/_build/` 에 저장(카드·아이콘 만들 때 읽음). 남은 생성 그림 = 효과(폭발·불꽃·그림자)·광산 회색 바위·round(빈 칸 바탕)·capy_head
- 삭제 뒤 Unity 가 열려 있어 자동 시험 못 함 → 코드가 부르는 그림 경로 30개가 모두 있는 것만 확인. (뒤에 자동 시험 통과)
- 캡처 `캡처/UI팩_적용_화면들.png`, 자동 시험 오류 0
- 테두리 매끈하게(사용자 "삐쭉삐쭉"): ui_kit.py big() = Scale2x 두 번(대각선 메움) → 5배 BICUBIC(알파 곱해서) + Kit 필터 Bilinear · clean_window() 로 창의 찢긴 자국(제목줄 홈·양피지 옆 들쭉날쭉)을 줄/열마다 흔한 색으로 폄. 캡처 `캡처/UI테두리_매끈.png`, 자동 시험 오류 0 (삭제 뒤 시험도 이걸로 통과)

## ▶ 10-19 밤 작업 — 뼈대(리깅) 애니메이션 (사용자 요청: PixelFantasy 로 좀비·카피바라 움직임 개선)
- PixelFantasy 는 뼈대가 아니라 자체 그림 한 장씩 바꾸는 방식이고 좀비(ZombieA·B)도 64px 작은 도트라 그대로 못 씀 → 사용자 결정: **Unity 2D Animation(이미 설치)으로 우리 그림에 뼈대 직접 심기**
- `tools/rig_gen.py`: 그림에 8px 그물 + 뼈(골반·허리·머리·허벅지/정강이·팔+든 무기) + 무게 → `Resources/Art/Rig/*.txt`(좀비 z_<id> 12, 카피바라 c_00~16). 뼈 자리 숫자 = ZOMBIE_RIG·CRAWL_RIG·CAPY. 미리보기(게임과 같은 식) `tools/_preview/rig_<이름>.png`(첫 칸 = 구역 색: 파랑 뒷다리·초록 앞다리·주황 뒷팔·분홍 앞팔)
- `Core/Rig.cs`: RigData(파일 → 그물·뼈·무게 든 Sprite, 실행 중 생성) · RigView(SpriteRenderer+SpriteSkin+뼈 Transform, Walk·Idle·Capy 자세 = rig_gen.pose_angles 와 같은 식, Flip = 통째 뒤집기)
  - 좀비: 3/4 앞모습이라 다리를 맞바꾸지 않고 **번갈아 발 들어 내딛는 걸음**(디딘 발이 땅에 붙게 골반 높이 계산 FootLift), 팔·무기 흔들림, 멈추면 꿈틀·허우적. 기는 좀비 = 두 팔 번갈아 뻗기. 사신 = 옷자락. 맞기·죽기는 원래 그림
  - 카피바라: 사격 자세 1장 + 숨쉬기·쏠 때 뒤로 젖힘·위를 겨누면 살짝 젖힘·걷기. **총은 몸통(spine) 뼈 자식**
- 시험: `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.RunRig --play` → `Logs/PlayTest/rig/*.png` (좀비 12종 세워 위상 돌림). 캡처 `캡처/뼈대_좀비걷기.gif`·`뼈대_좀비멈춤.gif`·`뼈대_좀비걷기_8장.png`
- **PixelFantasy 의 PixelTileEngine 이 Newtonsoft 를 필요로 해 프로젝트 전체 컴파일이 깨져 있었음** → Packages/manifest.json 에 `com.unity.nuget.newtonsoft-json` 3.2.1 추가(에셋은 안 지움)
- compile_check.sh 에 Unity.2D.Animation.Runtime 등 참조 추가
- UI: 총알 칸 등급 두 번 표시 고침 + 긴 이름 글자 줄임, 아래 버튼 판 = panel_small (저녁 UI 작업 자동 시험·캡처 확인 끝)

## ▶ 10-19 저녁 작업 — UI 배치 변경 (사용자 그림 `UI 수정.png`)
- 왼쪽 위: 설정 → **상점** → 미션(그림에 없어 상점 아래로) · 가운데: Stage → **[도전]** 버튼(빨간 점 = 할 수 있는 도전) → 절전모드
- 오른쪽: 골드/다이아 → **공격 x3 → 골드 x3 → 자동강화**
- **[메뉴] 드롭다운 삭제** → 맨 아래 버튼 줄 `Nav_*`: 무기·스킨·보급품·보스·광산(티켓 수·빨간 점)
- 아래: **총알 1·2·3 칸**(`AmmoSlot*`, 장착 무기 등급·이름, 누르면 무기 창) → 강화 카드(0.88배로 줄임) → 버튼 줄. 높이 합 `HUD.BottomUiHeight` 540
- 땅: `Field.FieldTop/Bottom` = 맵 px 820~1760 (아래 UI 에 안 가리게), 분대 y = 화면 0.385·0.512·0.640
- (밤에 Unity 닫고 자동 시험·캡처 확인 끝)

## ▶ 10-19 오후 작업 — 가로 전장으로 변경 (사용자 그림 `배경 수정.png` = PvZ 참고)
- 사용자 결정: **세로 화면 유지 · 줄(레인) 없음 · 배경은 지금 맵 무늬로 새로 · 총은 `총 이미지.png` 로 교체**
- 배경: `tools/side_map.py` — Main_Map 조각을 이어 붙여(1/4 크기에서 고르고 실제 크기 그대로 붙임, 좌우 뒤집기만) 위·아래 숲, 가운데 흙+밝은 길 → `Art/Map/side_map.png`. 숲 경계 숫자 = LAYOUT(top_edge 330·bottom_edge 2140), 다른 모양은 `python tools/side_map.py <seed>`. (옛 main_map.png 는 안 씀)
- `Field`: 흙 띠 = 맵 px y 760~1930 (`FieldTop/FieldBottom`), 분대 = 왼쪽 세로 한 줄(x 화면 13%, 리더 가운데 0.549 · 동료1 위 0.402 · 동료2 아래 0.696). 좀비는 오른쪽 화면 밖(`SpawnPoint`)에서 나와 `Zombie` 가 왼쪽으로 직진, 맨 앞 카피바라 + stopDist 에서 멈춤. 던전 `RandomRoad(near, far)` = 분대 앞 ~ 오른쪽 끝(옛 '아래~위' 뜻 대신).
  → 오전의 `캐릭터 위치.png` 자리(왼쪽 아래 + 빨간 점)는 이 배치로 대체됨.
- 총: `gun_split.py` 가 `총 이미지.png` 를 1.6배(NEAREST) + 스킨별 앞발을 펌프 위에 얹어 `gun_XX.png`(260x130, 회전 중심 90,55). 총구 = 중심에서 +137.6·+17.6px (`Art.GunMuzzle`).
- 캡처 `캡처/가로전장_전투.png`·`가로전장_화면들.png`, 자동 시험 오류 0

## ▶ 10-19 오전 작업 (사용자 요청: 캐릭터 자리 고정·동료 자리·총 분리)
- **분대 자리 고정**(스테이지): `캐릭터 위치.png` 대로 리더 = 왼쪽 아래, 동료 2 = 빨간 점 두 곳. 화면 비율 좌표 `Field.ScreenPt(fx, fy)`(폰 폭이 달라도 화면상 같은 자리) — Home (0.180, 0.734) · 동료1 (0.1025, 0.612) · 동료2 (0.442, 0.720), 값은 발 위치.
  스테이지에선 터치 이동 없음. **던전(도전·광산·보스)은 그대로 이동**(좀비·보스가 제자리에 서 있어 고정하면 못 깸) → 던전도 고정할지 사용자 답 대기.
- **총 분리**: `tools/gun_split.py`(slice_assets do_chars 가 부름) — 몸 시트 0~7칸에서 총+손잡이 앞발을 지우고 메움, 스킨별 총 `Char/gun_XX.png`(200x90, 회전 중심 34,40), 칸별 총 자리 `Char/gun_pos.txt`, 총구 불꽃 `Char/muzzle_flash.png`. 6번(반동) 칸은 7번 몸으로 대체, 반동은 코드(총이 뒤로 밀리며 위로 9°).
  `Capy`: 총은 Body 자식, 대상 쪽으로 회전(위 80°·아래 45° 까지), 총알은 돌아간 총구에서. (캡처는 오후 작업으로 대체)
- 원본 그림이 `리소스/` 로 옮겨져 slice_assets 에 `src()` 추가(맨 위 → 없으면 리소스 폴더)
- **치트 창**(에디터 전용, 빌드엔 안 들어감): 메뉴 `카치건 > 치트 창` — 골드 +1k~+1t·x10·직접 입력·0으로 / 다이아 +100~+100,000·직접 입력 / 광산·보스 티켓. `Editor/CheatWindow.cs`
- 알림: 스킨 16 원본은 칸마다 주황/회색 고양이가 섞여 있음(깜빡여 보임) — 원본 문제

## 원칙
- 원본 PNG 는 건드리지 않는다. 게임용 그림은 `tools/slice_assets.py` 가 잘라 `Kachi_Gun/Assets/Resources/Art` 에 만든다(다시 돌려도 같은 결과).
- 원본에 없는 작은 아이콘·효과(설정 톱니·미션·자물쇠·화살표·폭발 등)는 `tools/icon_gen.py` 로 직접 그린 것 → `Art/Gen`.
- 생성 도구 표시(✦)가 겹친 스킨 마지막 쓰러짐 칸은 앞 칸으로 대체(캐릭터가 쓰러질 일이 없어 안 보임).
- 씬은 카메라 + `Boot` 만. 맵·분대·UI 는 전부 코드가 만든다(인스펙터로 배치 안 고침 → 숫자는 코드에서).

## 구조 (`Kachi_Gun/Assets/Scripts`)
- `Core` — `Tables`(Resources/Tables/*.csv 24개 읽기 — 원본은 `Kachi_Gun/Table/*.xlsx`, 표 끝 너머는 마지막 성장률) · `SaveData`(PlayerPrefs JSON `KachiGun.Save.v1`, 보급품·슬롯 강화 레벨 포함) · `Stats`(강화·스킨·보급품·슬롯 강화·버프·공속 넘침) · `Num`(1k·1m·1b·1t 다음 1aa·1ab … 표기, 10-19 변경) · `Art`(시트 → 스프라이트) · `AdService`/`Iap`([임시] 광고 = 바로 지급, 결제 = 준비 중)
- `Game` — `Boot`(전부 생성) · `GameManager`(스테이지·보스·도전·광산·보스 던전·뽑기/합성/장착·스킨·버프·미션) · `Field`(맵·카메라·가로 흙 띠, 분대 자리·좀비 나오는 곳) · `Squad`(리더+동료2, 스테이지 = 자리 고정 · 던전 = AI 이동/터치 이동) · `Capy`(자동 사격, 뼈대 몸 + 몸통 뼈에 붙은 총) · `Zombie`(뼈대 걷기, 맞기·죽기는 그림)/`Ore`(`Target` 공통) · `Bullet`(단발·속사·산탄·드릴 관통·미사일, 레이저는 즉시 판정) · `Fx`(폭발·불꽃·레이저 줄, 피해 숫자·날아가는 지폐)
- `UI` — `HUD`(UI 수정.png 배치: 아래 버튼 줄·총알 칸, 드롭다운 없음) · `UIKit`(코드로 UI 만들기, 길게 누르기 `HoldButton`) · `Popup`(창 공통 + 확인/결과) · `WeaponPopup`(끌어서 합성) · `MenuPopups`(스킨·상점(표)·미션 5종·보급품·설정)
- `Editor` — `SceneBuilder` · `CheatWindow`(재화 치트) · `ArtImport`(압축 없음·최대 4096) · `PlayTest`(자동 시험 + 캡처) · `XlsxReader`·`TableConverter`(xlsx → csv, 메뉴 `카치건 > 표 변환`, 재생할 때 자동)

## 명령 (Git Bash)
- 컴파일 검사(Unity 열려 있어도 됨): `bash tools/compile_check.sh`
- 씬 다시 만들기: `bash tools/unity_batch.sh KachiGun.EditorTools.SceneBuilder.BuildAll`
- 움직임 연속 촬영: `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.RunAnim --play` → `Logs/PlayTest/anim·walk/*.png` (배치 모드는 시간이 빨리 흘러 속도감은 실제와 다름)
- 자동 시험: `bash tools/unity_batch.sh KachiGun.EditorTools.PlayTest.Run --play` → `Kachi_Gun/Logs/PlayTest/*.png` (보여 줄 땐 `캡처/` 로 복사)
- 그림 다시 자르기: `PYTHONIOENCODING=utf-8 python tools/slice_assets.py [chars zombies ui bullets map]` · 아이콘: `python tools/icon_gen.py`
- 표 변환: `bash tools/unity_batch.sh KachiGun.EditorTools.TableConverter.RunBatch`
- 밸런스: `PYTHONIOENCODING=utf-8 python tools/balance_sim.py` (지금 csv 로 150챕터까지 며칠) · 후보 `tools/balance_tune.py` · 적용 `tools/balance_apply_1019.py`
- Unity 에 Kachi_Gun 이 열려 있으면 배치가 안 됨(스크립트가 알려 줌)

## 좌표 메모
- 맵 1728x2448px, 100px = 1칸, 원점 가운데. `Field.P(px,py)` = 맵 픽셀(위가 0) → 월드. 분대 자리 = 화면 비율 `Field.ScreenPt` (10-19 작업 참고).
- 카메라는 맵 높이 전체가 보이게(폰 세로). 위 15%·아래 19% 는 UI 가 덮는 것으로 계산(`Field.TopUi/BottomUi`).
- 캐릭터 시트 4x4 칸 360px, **발 기준 정렬**(발 가운데 x=160, 바닥 8px 위 — 원본 칸 간격이 고르지 않아 칸 기준으로 맞추면 프레임마다 미끄러짐). 총은 따로 그림(gun_split.py) — 총구 = 총 회전 중심에서 +142px·+3px (`Art.GunMuzzle`).
- 좀비 시트 7칸 400x380: 걷기 0~3(걷기 1장에서 엉덩이 아래 다리를 앞뒤로 벌려 만듦, 기어가는 좀비는 늘였다 줄임, 사신은 옷자락) · 맞기 · 죽기 · 맞기 흰 실루엣. 걸은 거리 0.15칸마다 다음 걷기 그림.

## 기획서 대비 빠진 것 (다음 후보)
펫·탈것(12) · 사냥(35) · 시즌/VIP 패스 · 실제 광고/결제/클라우드 저장 · 사운드(리소스 없음) · 다국어 · 스킨 30종 중 그림 16종 · 보급품 그림

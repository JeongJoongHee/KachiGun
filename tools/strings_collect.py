# -*- coding: utf-8 -*-
"""다국어 글자 표 모으기 → Kachi_Gun/Table/String.xlsx (칸: Key = 한국어 · EN = 영어 · Where = 나오는 곳)
사용: python tools/strings_collect.py
 - 코드(Assets/Scripts, Editor 제외)의 한글 글자 + 표에서 화면에 나오는 이름·설명을 모음
 - 이미 있는 줄의 EN 은 그대로 둠 (직접 고친 영어는 안 지워짐). 새 줄은 아래 EN 사전으로 채우고, 없으면 비워 둠(게임에서는 한국어로 보임)
 - 표 안 줄바꿈은 \\n 두 글자로 적음 (게임이 줄바꿈으로 바꿈)
 - 마지막에 csv 도 만듦 (xlsx2csv)
"""
import csv, glob, io, os, re, sys
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment

TOOLS = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, TOOLS)
ROOT = os.path.join(TOOLS, '..', 'Kachi_Gun')
SCRIPTS = os.path.join(ROOT, 'Assets', 'Scripts')
TABLES = os.path.join(ROOT, 'Assets', 'Resources', 'Tables')
OUT = os.path.join(ROOT, 'Table', 'String.xlsx')
KO = re.compile('[가-힣]')

# 표에서 화면에 나오는 칸
TABLE_COLS = [
    ('Skin_Table', ['Name']), ('Weapon_Master', ['Name']), ('Zombie_Master', ['Name']),
    ('Supply_Collection', ['Name', 'Grade']), ('Mission_Master', ['Mission_Name']),
    ('Shop_Products', ['Name', 'Description', 'Tab_Name']), ('Chapter_Summary', ['Biome_Name']),
    ('Unlock_Roadmap', ['Lock_Toast_Message', 'Unlock_Banner_Message', 'Intro_Text', 'Content_Name']), ('Mine_Ore_Spec', ['Name_KR']),
    ('Speech_Lines', ['Text']),
    ('Friend_List', ['Name']),
    ('Survival_Concept', ['Name', 'Element']), ('Survival_Stage', ['Sub_Type', 'Sub_Name']), ('Survival_Buff', ['Name', 'Desc']), ('Survival_Gimmick', ['Element', 'Name', 'Desc', 'Hint']),   # 12-01 생존의 던전
    ('Bullet_Synergy', ['Name', 'Desc']), ('Research_Tree', ['Name', 'Desc', 'Branch', 'Short']), ('Relic_Master', ['Name', 'Desc']), ('Rift_Affix', ['Name', 'Desc', 'Good_For']),
    ('Event_Config', ['Title']), ('Event_Mission', ['Name']), ('Event_Gacha_Pool', ['Name']), ('Event_Milestone', ['Name']),   # 11-24 이벤트 1차
    ('Patch_Notes', ['Text']),   # 11-20 업데이트 내용   # 11-20 2차 업데이트   # 11-18 카피친구 이름   # 11-14 말풍선 대사 (speech_add_1111.py 가 넣은 줄이 '안 씀'으로 밀리지 않게)
]
# 코드에 있어도 번역하지 않는 것 (출시 전에 지울 테스트 버튼 등)
SKIP = {'[테스트용 — 에디터에서만 보임]', '다이아 +1000', '골드 x100', '다음 스테이지', '처음부터', '세이브를 지우고 처음부터 시작할까요?',
        '100 다이아', '언어 · Language', '한국어', '에디터에서는 종료되지 않습니다'}

EN = {
    # ---------- 1.0.24 업데이트 내용 (tools/notes_1024.py) ----------
    '생존의 던전 (Stage 30-1): 10개 구역 50스테이지 모험 맵! 레벨업 버프를 골라 지배자를 쓰러뜨리고 영구 능력치를 얻어요': 'Survival Dungeon (Stage 30-1): an adventure map with 10 zones and 50 stages! Pick level-up buffs, beat the Rulers and earn permanent bonuses',
    '카피바라 대사를 30가지 컨셉으로 새로 썼어요': 'All-new capybara lines in 30 themes',
    '빨간 점은 창을 열어 보면 꺼져요': 'Red dots now turn off once you open the window',
    '모든 던전에서 좀비가 화면 밖으로 밀려나지 않아요': 'Zombies no longer get pushed off screen in any dungeon',
    # ---------- 11-30 전투력 · 차원 균열 소탕 ----------
    '전투력': 'Power',
    '전투력: 장착한 총알과 능력치를 합친 총 전투력이 다이아 아래에 보여요': 'Power: your total combat power from equipped ammo and stats is shown below gems',
    '차원 균열 소탕: 모든 광고 제거 패키지 보유 시 깬 단계를 바로 소탕할 수 있어요': 'Rift Sweep: with the Remove All Ads pack, instantly sweep your highest cleared Rift level',
    '광고 없이 바로 보상 + 다이아 1000 · 비밀·보스·친구·균열 던전 소탕': 'No ads, instant rewards + 1000 gems · Sweep Secret/Boss/Friend/Rift',
    # ---------- 이벤트 1차 (11-24) ----------
    '{0} 랜덤 총알': 'Random {0} Ammo',
    # 11-24 결함 검증 의견: 확률 정보 (랜덤 총알 종류별 · 친구 카드 친구별 · 상점 SSS [확률])
    '{0} 랜덤 총알 종류': 'Random {0} Ammo Types', '친구 던전 Lv.{0} 기준': 'at Friend Dungeon Lv.{0}',
    '친구 던전이 열리기 전': 'Before Friend Dungeon opens', '확률': 'Odds',
    '등급은 확정, 종류만 위 확률로 정해집니다.': 'The grade is guaranteed; only the type is decided by the odds above.',
    # 1.0.22 업데이트 내용 (tools/notes_1022.py)
    '크리스마스 이벤트 (11-25 ~ 12-15): 미션으로 코인을 모아 산타 뽑기! 산타클로스 코스튬 · 크리스마스 선물 상자':
        'Christmas Event (11/25 - 12/15): Collect coins from missions and pull the Santa gacha! Santa Claus costume · Christmas Gift Box',
    '홈 화면에서 SSS 등급 랜덤 총알을 바로 살 수 있어요': 'Buy Random SSS Ammo right from the home screen',
    '도전 던전에서 좀비가 화면 밖으로 밀려나던 문제를 고쳤어요': 'Fixed zombies being pushed off screen in the Challenge dungeon',
    'D등급 랜덤 총알': 'Random D Ammo', '{0}일차는 {1}일 뒤에 열려요': 'Day {0} opens in {1} day(s)',
    '앞 일차를 다 깨지 않아도 매일 다음 일차가 열려요': 'A new day opens daily, even if earlier days are unfinished',
    '14일차까지 모두 열렸어요': 'All 14 days are open', '내일 접속': 'Tomorrow', '내일 접속하면 달성돼요': 'Log in tomorrow to complete',
    '열린 일차 {0} / {1} · 받은 미션 코인 {2} / {3}': 'Days open {0} / {1} · Mission coins {2} / {3}',
    '이벤트에서만 얻을 수 있습니다': 'Only available from the event',
    '이벤트 기간이 아닙니다': 'The event is not active',
    '코인': 'Coin',
    '교환은 코인 {0}개까지입니다': 'You can exchange up to {0} coins',
    '코인이 부족합니다': 'Not enough coins',
    '이미 받았습니다': 'Already claimed',
    '크리스마스 이벤트가 끝났습니다.': 'The Christmas Event has ended.',
    '남은 코인 {0}개 = 다이아 {1}': '{0} coins left = {1} gems',
    '받지 않은 누적 보상': 'Unclaimed pull rewards',
    '이벤트 정산': 'Event Rewards',
    '이벤트': 'Event',
    '크리스마스 이벤트 뽑기에서 얻을 수 있어요!': 'Get it from the Christmas Event capsules!',
    '이벤트로 이동': 'Go to Event',
    '뽑기통': 'Capsules',
    '이벤트 미션': 'Event Missions',
    '보유 코인': 'Coins',
    '확률 정보': 'Drop Rates',
    '누적 뽑기 보상': 'Total Pull Rewards',
    '이벤트가 끝나면 남은 코인은 1개당 다이아 {0} 으로 바뀝니다': 'When the event ends, each unused coin becomes {0} gems',
    '대박': 'Jackpot',
    '산타클로스': 'Santa Claus',
    '선물 상자': 'Gift Box',
    '{0}회': '{0}x',
    '{0}회 뽑기': 'Pull x{0}',
    '산타 뽑기 대축제 · 남은 기간 D-{0}': 'Santa Capsule Festival · D-{0}',
    '광고 무료 코인 ({0}/{1})': 'Free Ad Coin ({0}/{1})',
    '다이아 교환 ({0})': 'Gem Exchange ({0})',
    '{0}일 완료': 'Day {0} OK',
    '{0}일': 'Day {0}',
    '모든 일차를 끝냈습니다!': 'All days completed!',
    '{0}일차 미션 5개를 모두 받으면 다음 일차가 열려요': 'Claim all 5 Day {0} missions to open the next day',
    '{0} {1}회': '{0} x{1}',
    '좀비 {0}마리 잡기': 'Defeat {0} zombies',
    '바로가기': 'Go',
    '지금 {0}일차 · 받은 미션 코인 {1} / {2}': 'Day {0} · Mission coins {1} / {2}',
    '전투에서 좀비를 잡아 주세요': 'Defeat zombies in battle',
    '누적 {0}회 보상!': '{0} Pulls Reward!',
    '{0}회 보상': '{0} pulls reward',
    '대박 당첨!': 'JACKPOT!',
    '희귀 획득!': 'Rare Prize!',
    '획득!': 'You got it!',
    '바로 장착': 'Equip Now',
    '이미 있어서 다이아로 받았어요': 'Already owned, converted to gems',
    '컬렉션 코스튬에 등록되었습니다': 'Added to Collection: Costumes',
    '컬렉션 보급품에 등록되었습니다': 'Added to Collection: Supplies',
    '캡슐 뽑기 확률': 'Capsule Drop Rates',
    '{0}장': '{0} cards',
    '누적 뽑기 보상 (확정)': 'Total Pull Rewards (guaranteed)',
    '이미 가진 코스튬 · 보급품, 아직 열리지 않은 콘텐츠의 상품은 다이아로 대신 지급됩니다.': 'Owned costumes or supplies, and prizes for locked content, are given as gems instead.',
    '다이아 교환': 'Gem Exchange',
    '코인 1개 = 다이아 {0}': '1 coin = {0} gems',
    '보유 다이아 {0}': 'Gems owned {0}',
    '교환 가능 {0}개': '{0} left to exchange',
    '이벤트 한정 코스튬': 'Event Costume',
    '이벤트 획득': 'Event Only',
    '이벤트 한정 보급품': 'Event Supply',
    '크리스마스 선물 상자': 'Christmas Gift Box',
    '크리스마스 이벤트': 'Christmas Event',
    '접속 하기': 'Log in',
    '비밀던전 이용하기': 'Enter Secret Dungeon',
    '보스 던전 이용하기': 'Enter Boss Dungeon',
    '친구 던전 이용하기': 'Enter Friend Dungeon',
    '다이아 (대)': 'Gems (L)',
    'C등급 랜덤 총알': 'Random C Ammo',
    '다이아 (소)': 'Gems (S)',
    '카피친구 랜덤 카드': 'Random Capy Friend Card',
    'B등급 랜덤 총알': 'Random B Ammo',
    '골드 상자': 'Gold Chest',
    '골드 주머니': 'Gold Pouch',
    'A등급 기본 무기': 'A Basic Weapon',
    'S등급 기본 무기': 'S Basic Weapon',
    'SS등급 기본 무기': 'SS Basic Weapon',
    'SS등급 레이저 무기': 'SS Laser Weapon',
    # ---------- 전투 화면 ----------
    '절전모드': 'Eco', '상점': 'Shop', '미션': 'Missions', '자동강화': 'Auto', '공격': 'ATK', '골드': 'Gold', '다이아': 'Gems',
    '보스 도전': 'Fight Boss', '도전': 'Challenge', '도전 {0}': 'Challenge {0}', '공격력': 'Attack', '공격속도': 'Attack Speed', '돈 획득량': 'Gold Gain',
    '총알 {0}': 'Ammo {0}', '비어 있음': 'Empty', '무기': 'Weapons', '스킨': 'Skins', '보급품': 'Supplies', '보스': 'Boss', '광산': 'Mine',
    '포기': 'Give Up', '던전을 포기할까요?\\n(사용한 티켓은 돌아오지 않습니다)': 'Give up the dungeon?\\n(Used tickets are not refunded)',
    '눌러서 강화!': 'Tap to upgrade!', '절전 모드\\n\\n화면을 누르면 돌아옵니다': 'Eco Mode\\n\\nTap the screen to return',
    '남은 좀비 {0}': 'Zombies left {0}', '보스! {0}초': 'BOSS! {0}s', '반복 사냥 중 — 강화 후 보스 도전!': 'Farming — upgrade, then fight the boss!',
    '{0}초': '{0}s',
    # ---------- 진행 알림 ----------
    '보스 실패! 강화 후 다시 도전하세요': 'Boss failed! Upgrade and try again', '아직 보스를 만날 때가 아닙니다': "It's not time to face the boss yet",
    '보스 등장!': 'Boss incoming!', '아직 열리지 않았습니다': 'Not unlocked yet', '인벤토리가 가득 찼습니다': 'Inventory is full',
    '최고 등급입니다': 'Already the highest grade', '총알을 장착한 칸만 강화할 수 있습니다': 'Only slots with ammo equipped can be enhanced',
    '최고 강화입니다': 'Already max enhancement', '{0} 등급 총알은 +{1} 까지 — 더 높은 등급을 장착하세요': '{0} grade ammo caps at +{1} — equip a higher grade',
    '골드가 부족합니다': 'Not enough gold', '다이아가 부족합니다': 'Not enough gems', '이미 가진 보급품입니다': 'You already own this supply',
    '챕터 {0} 에서 열립니다': 'Unlocks at chapter {0}', '최소 1개의 총알을 장착해야 합니다': 'You must equip at least 1 ammo',
    '빈 칸에만 놓을 수 있습니다': 'Can only be placed in an empty slot', '{0}초 뒤에 다시 볼 수 있습니다': 'Available again in {0}s',
    '모든 단계를 끝냈습니다': 'All tiers completed', '아직 달성하지 못했습니다': 'Not achieved yet', '오늘은 다 받았습니다 (내일 다시)': 'All claimed today (come back tomorrow)',
    '다음 챕터에서 새 도전이 열립니다': 'A new challenge opens next chapter', '도전 {0} — 모두 처치!': 'Challenge {0} — defeat them all!',
    '오늘 티켓을 다 썼습니다': 'No tickets left today', '다이아 광산': 'Gem Mine', '보스 던전 Lv.{0}': 'Boss Dungeon Lv.{0}',
    '도전 {0} 성공!': 'Challenge {0} cleared!', '시간 초과': "Time's up", '채굴 끝!': 'Mining done!', '보스 처치!': 'Boss defeated!',
    '[테스트] 광고 대신 바로 지급': '[Test] Reward given without an ad', '결제는 준비 중입니다': 'Purchases are coming soon',
    # ---------- 10-30 실제 광고·결제 ----------
    '광고를 불러오는 중입니다. 잠시 뒤 다시 눌러 주세요': 'Loading the ad. Please tap again in a moment.',
    '광고를 띄우지 못했습니다. 잠시 뒤 다시 해 주세요': "Couldn't show the ad. Please try again later.",
    '{0} 구매 완료!': '{0} purchased!', '이미 가지고 있습니다': 'Already owned', '보유 중': 'Owned',
    '스토어에 연결하는 중입니다. 잠시 뒤 다시 눌러 주세요': 'Connecting to the store. Please tap again in a moment.',
    '[테스트] 가짜 결제 {0} — 살까요?': '[Test] Fake purchase {0} — buy?',
    '결제 승인을 기다리는 중입니다': 'Waiting for payment approval', '결제를 확인하지 못했습니다': "Couldn't verify the purchase",
    '{0} 구매 기록을 되살렸습니다': 'Restored your purchase: {0}', '결제를 취소했습니다': 'Purchase canceled',
    '앞의 결제를 처리하는 중입니다': 'A previous purchase is still processing', '결제하지 못했습니다': 'Purchase failed',
    '자동강화 켬': 'Auto upgrade ON', '자동강화 끔': 'Auto upgrade OFF',
    # ---------- 창 공통 · 던전 ----------
    '확인': 'OK', '시작': 'Start', '{0}초 안에 좀비 {1}마리를 모두 처치!': 'Defeat all {1} zombies within {0}s!',
    '화면을 눌러 분대를 직접 움직이면 빨라요': 'Tap the screen to move your squad — it\'s faster', '보상: 다이아 {0} (챕터당 1번)': 'Reward: {0} gems (once per chapter)',
    '보상 없음': 'No reward', '다이아 광산 {0}단계': 'Gem Mine Tier {0}', '모든 공격이 1 피해로 고정!': 'Every hit deals exactly 1 damage!',
    '오늘 티켓': "Today's tickets", '{0}초 안에 {1}를 처치!': 'Defeat {1} within {0}s!', '체력': 'HP', '보상: 다이아 {0}': 'Reward: {0} gems',
    '받기': 'Claim', '광고 보고': 'Watch ad', '돌아가기': 'Back',
    # ---------- 스킨 · 상점 · 보급품 · 미션 · 설정 ----------
    '그림 준비 중': 'Art coming soon', '다이아 {0} 으로 살까요?': 'Buy for {0} gems?', '{0}원': 'KRW {0}', '보유 효과': 'Owned bonus',
    '공격력 +{0}% · 공격속도 +{1}% · 돈 +{2}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}%', '보유 효과 합계': 'Total owned bonus',
    '공격력 +{0}% · 공격속도 +{1}% · 돈 획득량 +{2}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}%', '입는 중': 'Wearing', '보유': 'Owned',
    '스킨 구매': 'Buy Skin', '광고': 'Ad', '{0} 으로 살까요?': 'Buy for {0}?', '구매': 'Buy',
    '공격 +{0}% · 속도 +{1}% · 돈 +{2}% · 보스 +{3}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}% · Boss +{3}%',
    '보유 효과 합계 ({0}/{1})': 'Total owned bonus ({0}/{1})', '공격력 +{0}% · 공격속도 +{1}% · 돈 +{2}% · 보스 +{3}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}% · Boss +{3}%',
    '챕터 {0}': 'Ch. {0}', '보급품 구매': 'Buy Supply', '모든 단계 완료': 'All tiers complete', '완료': 'Done',
    '배경음': 'Music', '효과음': 'Sound', '진동': 'Vibration', '화면 진동': 'Screen Shake', '던전에서는 바꿀 수 없습니다': "Can't change during a dungeon", '저장': 'Save',
    '게임 종료': 'Quit Game', '게임을 종료할까요?': 'Quit the game?', '취소': 'Cancel', '종료': 'Quit',
    '방치 보상': 'Offline Reward', '자리를 비운 시간 {0}': 'Time away: {0}', '최대 {0}시간까지 쌓입니다': 'Stacks up to {0} hours',
    '스테이지 {0} 에서 계속 사냥했어요': 'Your squad kept hunting at Stage {0}', '{0}일 {1}시간': '{0}d {1}h', '{0}시간 {1}분': '{0}h {1}m', '{0}분': '{0}m',
    # 11-04 요청_02
    '오프라인 시간': 'Time away', '보상': 'Reward', '같은 탄알끼리만 합성할 수 있습니다': 'Only identical ammo can be merged',
    '같은 탄알 두 개를 끌어다 겹치면 합성!\\n장착 칸을 누르면 슬롯 강화 · 남는 총알은 분해 → 다이아': 'Drag two identical ammo together to merge!\\nTap an equipped slot to enhance · Salvage spares → gems',
    '스테이지': 'Stage', '출석 보상': 'Daily Reward', '{0}일차': 'Day {0}', '내일 또 받을 수 있어요!': 'Come back tomorrow for more!',
    '{0}일을 다 받으면 1일차부터 다시 시작합니다': 'After Day {0}, it starts again from Day 1',
    '비밀던전': 'Secret Dungeon', '비밀던전 {0}단계': 'Secret Dungeon Tier {0}', '비밀던전이 열렸습니다!': 'Secret Dungeon unlocked!', '비밀던전 플레이하기': 'Play the Secret Dungeon',
    '금전 획득량': 'Gold Gain', '금전 획득량 x2 (5분)': 'Gold x2 (5 min)',
    '공격력 +{0}% · 공격속도 +{1}% · 금전 +{2}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}%', '공격력 +{0}% · 공격속도 +{1}% · 금전 획득량 +{2}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}%',
    '공격 +{0}% · 속도 +{1}% · 금전 +{2}% · 보스 +{3}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}% · Boss +{3}%', '공격력 +{0}% · 공격속도 +{1}% · 금전 +{2}% · 보스 +{3}%': 'ATK +{0}% · SPD +{1}% · Gold +{2}% · Boss +{3}%',
    '저장했습니다 (기기 안)': 'Saved (on this device)', '불러오기 · 구매 복원 · 문의': 'Load · Restore · Contact',
    '클라우드 저장·결제 복원·문의는 준비 중입니다': 'Cloud save, restore and contact are coming soon', '켜짐': 'On', '꺼짐': 'Off',
    '설정': 'Settings',
    # ---------- 총알 창 ----------
    '총알': 'Ammo', '리더': 'Leader', '동료 1': 'Ally 1', '동료 2': 'Ally 2', '장착': 'Equip', '강화': 'Enhance', 'D 등급 총알 획득!': 'Got D grade ammo!',
    '같은 등급 두 개를 끌어다 겹치면 합성!\\n장착 칸을 누르면 슬롯 강화 · 남는 총알은 분해 → 다이아': 'Drag two of the same grade together to merge!\\nTap an equip slot to enhance · Salvage spares → gems',
    '뽑기': 'Draw', '총알을 누르면 정보가 나옵니다.\\n장착 칸으로 끌어다 놓으면 장착!': 'Tap ammo to see its info.\\nDrag it onto an equip slot to equip!',
    '{0}발': '{0} pellets', '{0}마리 관통': 'pierces {0}', '범위 {0}': 'radius {0}', '일직선 전부': 'hits the whole line',
    '공격력 {0} · 연사 {1}초': 'ATK {0} · fires every {1}s', '넘친 공속 → 공격 x{0}': 'Excess speed → ATK x{0}',
    '(칸 +{0}, 이 등급은 +{1}까지)': '(slot +{0}, this grade caps at +{1})', '최대 +{0}': 'max +{0}', '슬롯 강화 +{0}': 'Slot +{0}',
    '공격 +{0}% · 속도 +{1}% · 보스 +{2}%': 'ATK +{0}% · SPD +{1}% · Boss +{2}%', '분해': 'Salvage', '해제': 'Unequip',
    '{0} 을(를) 분해할까요?': 'Salvage {0}?', '슬롯 강화': 'Slot Enhance', '성공 확률 {0}%': 'Success rate {0}%',
    '공격속도 +{0}% · 보스 피해 +{1}%': 'SPD +{0}% · Boss DMG +{1}%', '강화 성공!': 'Enhanced!', '강화 실패… (재료만 사라짐)': 'Enhance failed… (materials lost)',
    '합성!': 'Merged!', '장착 중인 총알은 해제한 뒤 합성할 수 있습니다': 'Unequip ammo before merging it',
    '단발': 'Single', '산탄': 'Shotgun', '속사': 'Rapid', '관통': 'Pierce', '레이저': 'Laser', '미사일': 'Missile',
    # ---------- 표: 스킨 ----------
    '기본 카피': 'Classic Capy', '밀짚모자': 'Straw Hat', '천사 날개': 'Angel Wings', '새싹': 'Sprout', '꿀꿀 돼지': 'Piggy', '악어 잠옷': 'Croc Pajamas',
    '원시인': 'Caveman', '검은 두건': 'Black Hood', '그림자 망토': 'Shadow Cloak', '공룡 잠옷': 'Dino Pajamas', '모험가 배낭': "Explorer's Pack",
    '박쥐 날개': 'Bat Wings', '멜빵바지': 'Overalls', '꼬꼬 잠옷': 'Chicken Pajamas', '빨간 망토': 'Red Cape', '상어 잠옷': 'Shark Pajamas',
    '줄무늬 고양이': 'Tabby Cat', '해적 선장': 'Pirate Captain',
    # ---------- 표: 총알 ----------
    '리볼버': 'Revolver', '소드오프 샷건': 'Sawed-off Shotgun', '우지': 'Uzi', '상위 리볼버': 'Elite Revolver', '펌프액션 샷건': 'Pump Shotgun',
    '돌격소총': 'Assault Rifle', '매그넘': 'Magnum', '전투 샷건': 'Combat Shotgun', '중기관총': 'Heavy MG', '관통 라이플': 'Piercing Rifle',
    '황금 매그넘': 'Golden Magnum', '드래곤 샷건': 'Dragon Shotgun', '미니건': 'Minigun', '레일 라이플': 'Rail Rifle', '레이저 건': 'Laser Gun',
    '미사일 런처': 'Missile Launcher', '플라즈마 레이저': 'Plasma Laser', '다연장 미사일': 'Multi Missile', '오메가 레이저': 'Omega Laser',
    '핵 미사일': 'Nuke Missile', '하이퍼 레이저': 'Hyper Laser', '전술 핵 미사일': 'Tactical Nuke', '퀘이사 레이저': 'Quasar Laser',
    '반물질 미사일': 'Antimatter Missile', '네뷸라 레이저': 'Nebula Laser', '중력자 미사일': 'Graviton Missile', '노바 레이저': 'Nova Laser',
    '초신성 미사일': 'Supernova Missile', '보이드 레이저': 'Void Laser', '차원파괴 미사일': 'Rift Missile', '제네시스 레이저': 'Genesis Laser',
    '아포칼립스 미사일': 'Apocalypse Missile',
    # ---------- 표: 좀비 ----------
    '기어오는 좀비': 'Crawler', '칼 좀비': 'Knife Zombie', '좀비': 'Zombie', '모자 좀비': 'Hat Zombie', '양동이 좀비': 'Bucket Zombie',
    '갑옷 좀비': 'Armored Zombie', '방망이 좀비': 'Bat Zombie', '농부 좀비': 'Farmer Zombie', '미라': 'Mummy', '뚱보 좀비': 'Fat Zombie',
    '사신 좀비': 'Reaper Zombie', '변이 오우거': 'Mutant Ogre',
    # ---------- 표: 보급품 ----------
    '비상 건빵': 'Emergency Crackers', '통조림 캔': 'Canned Food', '정수 필터': 'Water Filter', '야전 반합': 'Mess Kit', '에너지 바': 'Energy Bar',
    '구급 상자': 'First Aid Kit', '아드레날린 주사': 'Adrenaline Shot', '군용 무전기': 'Field Radio', '야간 투시경': 'Night Vision',
    '방탄 조끼': 'Bulletproof Vest', '전술 탄띠': 'Tactical Bandolier', '고농축 스팀팩': 'Mega Stimpack', '열화우라늄 탄심': 'DU Core',
    '냉각 모듈': 'Cooling Module', '플라즈마 배터리': 'Plasma Battery', '양자 증폭기': 'Quantum Amplifier', '중력 제어 코어': 'Gravity Core',
    '나노 수복 혈청': 'Nano Serum', '바이오 리액터': 'Bio Reactor', '초전도 코일': 'Superconductor Coil', '암흑물질 셀': 'Dark Matter Cell',
    '차원 도약 엔진': 'Warp Engine', '항성 에너지 핵': 'Stellar Core', '영구기관 모듈': 'Perpetual Engine', '카피바라의 성배': 'Capybara Grail',
    '일반': 'Common', '고급': 'Uncommon', '희귀': 'Rare', '영웅': 'Epic', '전설': 'Legendary', '신화': 'Mythic', '초월': 'Transcendent',
    '불멸': 'Immortal', '태초': 'Primordial',
    # ---------- 표: 미션 · 상점 · 챕터 · 열림 · 광산 ----------
    '좀비 처치하기': 'Defeat zombies', '스테이지 클리어하기': 'Clear stages', '광산 플레이하기': 'Play the mine', '보스 처치하기': 'Defeat bosses',
    '총알 합성하기': 'Merge ammo',
    '공격력 x2 (5분)': 'Attack x2 (5 min)', '돈 획득량 x2 (5분)': 'Gold x2 (5 min)', '강제 광고 제거': 'Remove Forced Ads', '모든 광고 제거': 'Remove All Ads',
    '자동강화 패키지': 'Auto Upgrade Pack', '영구 3배 버프': 'Permanent x3 Buff', '광산 티켓 확장': 'Mine Ticket Pack', '핫딜 레이저 총알': 'Hot Deal: Laser Ammo',
    '다이아 한 줌 (500)': 'Handful of Gems (500)', '다이아 주머니 (1,800)': 'Pouch of Gems (1,800)', '다이아 상자 (4,200)': 'Chest of Gems (4,200)',
    '30분 방치 골드 상자': '30-min Gold Chest', '무료 다이아': 'Free Gems',
    '광고 1편 · 연속 시청 시 시간 누적': '1 ad · time stacks when watched again', '자동 전면 광고 제거 + 돼지저금통': 'No more forced ads + piggy bank',
    '보상형 광고도 바로 보상': 'Rewards without watching ads', '하단 강화 자동 + 다이아 500': 'Upgrades buy themselves + 500 gems',
    '공격력·돈 x3 영구 + 다이아 1,000': 'Permanent x3 attack & gold + 1,000 gems', '하루 광산 티켓 2 → 6 + 다이아 500': 'Daily mine tickets 2 → 6 + 500 gems',
    'S 등급 레이저 건 즉시 지급': 'Get an S grade Laser Gun now', '다이아 500개 즉시 획득': 'Get 500 gems now', '다이아 1,800개 즉시 획득': 'Get 1,800 gems now',
    '다이아 4,200개 즉시 획득': 'Get 4,200 gems now', '현재 스테이지 기준 600마리 처치 골드': 'Gold of 600 zombies at your current stage',
    '광고 1편 · 다이아 40 · 하루 3번': '1 ad · 40 gems · 3 times a day',
    '폐허 숲길': 'Ruined Forest Trail', '오염된 해안': 'Polluted Coast', '사막 도로': 'Desert Road', '얼어붙은 설원': 'Frozen Snowfield',
    '지하 연구소': 'Underground Lab', '오염 구역': 'Contaminated Zone',
    '무기는 다이아 100 또는 도전 클리어 에서 열립니다': 'Weapons unlock with 100 gems or a challenge clear',
    'Stage 1-2 에서 열립니다': 'Unlocks at Stage 1-2', 'Stage 4-1 에서 열립니다': 'Unlocks at Stage 4-1', 'Stage 6-1 에서 열립니다': 'Unlocks at Stage 6-1',
    'Stage 10-1 에서 열립니다': 'Unlocks at Stage 10-1', '무기 메뉴가 열렸습니다!': 'Weapons unlocked!', '스킨이 열렸습니다!': 'Skins unlocked!',
    '다이아 광산이 열렸습니다!': 'Gem Mine unlocked!', '보급품이 열렸습니다!': 'Supplies unlocked!', '보스 던전이 열렸습니다!': 'Boss Dungeon unlocked!',
    '큰 푸른 보석': 'Big Blue Gem', '작은 푸른 보석': 'Small Blue Gem', '회색 바위': 'Gray Rock', '거대 황금 크리스탈': 'Huge Gold Crystal',
}

# 10-24 총알 이름 규칙 "종류_등급" (Weapon_Master Name) → 영어 "Type_Grade"
for _ko, _en in (('기본탄', 'Basic Round'), ('산탄', 'Buckshot'), ('속사탄', 'Rapid Round'), ('관통탄', 'Piercing Round'), ('레이저탄', 'Laser Round'), ('미사일탄', 'Missile')):
    for _g in ('D', 'C', 'B', 'A', 'S', 'SS', 'SSS', 'R', 'SR', 'SSR', 'U', 'SU', 'SSU'):
        EN[f'{_ko}_{_g}'] = f'{_en}_{_g}'
EN['레이저탄_S 즉시 지급'] = 'Get a Laser Round_S now'
# 11-05 총알 관리 창(추가 요청/UI 수정.png) · 아래 탭 총알/코스튬
EN.update({'총알 관리': 'Ammo', '총알 정보': 'Ammo Info', '코스튬': 'Costumes', '코스튬 구매': 'Buy Costume', '코스튬이 열렸습니다!': 'Costumes unlocked!',
           '총알 메뉴가 열렸습니다!': 'Ammo unlocked!', '총알은 다이아 100 또는 도전 클리어 에서 열립니다': 'Ammo unlocks with 100 gems or a challenge clear',
           '일괄 합성': 'Merge All', '같은 탄알을 겹쳐서 합성하세요!': 'Drop matching ammo together to merge!', '합성할 수 있는 같은 탄알이 없습니다': 'No matching ammo to merge',
           '{0}번 합성!': '{0} merged!', '분해할 총알을 눌러 고르세요 (여러 개 가능)': 'Tap ammo to salvage (pick several)', '{0}개 고름 → 다이아 +{1}': '{0} picked → +{1} gems',
           '총알 {0}개를 분해할까요?': 'Salvage {0} ammo?', '분해할 총알이 없습니다': 'No ammo to salvage', '장착 중인 총알은 분해할 수 없습니다': "Equipped ammo can't be salvaged",
           '취소': 'Cancel', '슬롯 강화는 없어졌습니다': 'Slot enhancing has been removed'})
# 11-07 버그 점검: 클라우드 저장 · 예비 세이브 · 끌어다 놓아 장착
EN.update({'세이브를 읽지 못해 예비 세이브로 불러왔습니다': "Couldn't read your save - loaded the backup save",
           '클라우드 저장': 'Cloud Save', '지금 저장': 'Save Now', '불러오기': 'Load', '구글 계정 연결': 'Connect Google Account', '다시 연결': 'Reconnect',
           '구글 계정에 진행을 저장해 두면\\n폰을 바꾸거나 다시 설치해도 이어서 할 수 있어요.': 'Save your progress to your Google account\\nto keep playing after changing phones or reinstalling.',
           '클라우드 저장은 다음 업데이트에서 열립니다': 'Cloud save opens in the next update', '연결하는 중…': 'Connecting…',
           '연결된 계정: {0}': 'Account: {0}', '마지막 클라우드 저장: {0}': 'Last cloud save: {0}',
           '1분마다 · 게임을 내릴 때 자동으로 저장됩니다': 'Saved automatically every minute and when you leave the game', '저장하는 중…': 'Saving…',
           '구글 계정에 연결하지 못했습니다': "Couldn't connect to your Google account", '클라우드에 저장했습니다': 'Saved to the cloud',
           '클라우드에 저장하지 못했습니다': "Couldn't save to the cloud",
           '클라우드에 저장된 진행으로 바꿀까요?\\n이 기기의 지금 진행은 지워집니다.': 'Replace with the progress saved in the cloud?\\nThe current progress on this device will be lost.',
           '지워진 진행은 복구할 수 없으니 신중히 골라 주세요.': 'Lost progress cannot be recovered. Please choose carefully.',
           # 11-12 새 버전 알림 · 다이아 부족 → 상점
           '새 버전': 'New Version', '업데이트': 'Update',
           '새 버전이 나왔습니다.\\n스토어에서 업데이트해 주세요.': 'A new version is available.\\nPlease update from the store.',
           '다이아 부족': 'Not Enough Gems', '필요 {0} · 보유 {1}': 'Need {0} · Have {1}',
           '상점에서 다이아를 얻을 수 있어요.': 'You can get gems in the Shop.', '상점으로': 'Go to Shop',
           # 11-12 쿠폰
           '쿠폰': 'Coupon', '쿠폰 번호': 'Coupon code', '사용': 'Use', '쿠폰 보상: {0}': 'Coupon reward: {0}',
           '쿠폰 번호를 넣고 [사용]을 눌러 주세요.\\n같은 쿠폰은 한 번만 쓸 수 있어요.': 'Enter a coupon code and tap [Use].\\nEach coupon can be used only once.',
           '쿠폰 번호를 넣어 주세요': 'Please enter a coupon code', '없는 쿠폰 번호입니다': 'Invalid coupon code',
           '이미 사용한 쿠폰입니다': 'This coupon has already been used', '아직 사용할 수 없는 쿠폰입니다': 'This coupon is not available yet',
           '기간이 지난 쿠폰입니다': 'This coupon has expired',
           '진행 고르기': 'Choose Progress', '이 기기와 클라우드의 진행이 다릅니다.\\n이어서 할 진행을 골라 주세요.': 'This device and the cloud have different progress.\\nChoose which one to continue.',
           '이 기기': 'This Device', '클라우드': 'Cloud', '{0} 쓰기': 'Use {0}', '코스튬 {0}개': '{0} costumes',
           '{0} 진행으로 이어서 할까요?\\n{1}의 진행은 지워집니다.': 'Continue with the {0} progress?\\nThe {1} progress will be lost.',
           '클라우드를 읽지 못했습니다. 잠시 뒤 다시 해 주세요': "Couldn't read the cloud. Please try again later", '클라우드 데이터를 읽지 못했습니다': "Couldn't read the cloud data",
           '클라우드에서 불러왔습니다': 'Loaded from the cloud', '클라우드에 저장된 데이터가 없습니다': 'No data saved in the cloud', '테스트 계정': 'Test Account',
           '카드로 끌어다 놓아 장착 · 같은 탄알끼리 겹쳐 합성': 'Drag onto a card to equip · Drop matching ammo together to merge',
           '장착: 총알을 위 카드로 끌어다 놓으세요': 'To equip: drag the ammo onto a card above',
           # 11-12 코드 점검: 클라우드 세이브가 더 새 판의 게임에서 저장됨
           '클라우드 진행이 더 새 버전의 게임에서 저장되었습니다.\\n게임을 업데이트해 주세요': 'The cloud progress was saved by a newer version of the game.\\nPlease update the game.', '보물': 'Treasure'})
# 11-13 초반 정착 상품 990원 SS 미사일탄 (1회 한정)
EN.update({'SS급 미사일탄': 'SS Missile', '1회 한정 · SS 미사일탄 1개 · 빈 칸에 바로 장착': 'One-time offer · 1 SS Missile · auto-equipped',
           '빈 칸에 바로 장착했습니다': 'Equipped to an empty slot', '총알 인벤토리에 넣었습니다': 'Added to your ammo inventory',
           '인벤토리가 가득 차 있어 빈 칸이 생기면 들어갑니다': 'Inventory is full - it will be added when a slot opens up',
           '기다리던 총알이 인벤토리에 들어갔습니다': 'Your pending ammo was added to the inventory',
           '이미 구매한 상품입니다 (1회 한정)': 'Already purchased (one-time offer)', '구매 완료': 'Purchased',
           # 같은 날 홈 화면 아이콘 글자
           '단 1번!': 'Only once!', '1회 구매': 'One time', '{0} 총알 지급': 'Get {0} Ammo'})


# 11-14 출석 7일 · 같은 등급 합성 · 뽑기 D 등급 안내 · 다이아 첫 구매 2배
EN.update({'※ 뽑기는 무조건 D 등급 총알만 나옵니다': '※ Draws always give D grade ammo only',
           '카드로 끌어다 놓아 장착 · 같은 등급끼리 겹쳐 합성': 'Drag onto a card to equip · Drop same-grade ammo together to merge',
           '합성할 수 있는 같은 등급 총알이 없습니다': 'No same-grade ammo to merge',
           '첫 구매 {0}배! 다이아 {1} → {2}': 'First purchase x{0}! Gems {1} → {2}',
           '첫 구매 {0}배! 다이아 +{1}': 'First purchase x{0}! Gems +{1}', '첫 구매 {0}배': 'First Buy x{0}'})

# 11-17 다이아 폭탄 (월 3회 · 매월 1일 갱신) + 기존 다이아 상품 +10%
EN.update({'작은 다이아 폭탄 (3,500)': 'Small Gem Bomb (3,500)', '다이아 폭탄 (8,000)': 'Gem Bomb (8,000)',
           '초대형 다이아 폭탄 (27,000)': 'Mega Gem Bomb (27,000)',
           '다이아 3,500개 · 한 달에 3번': '3,500 gems · 3 times a month', '다이아 8,000개 · 한 달에 3번': '8,000 gems · 3 times a month',
           '다이아 27,000개 · 한 달에 3번': '27,000 gems · 3 times a month',
           '다이아 한 줌 (550)': 'Handful of Gems (550)', '다이아 550개 즉시 획득': 'Get 550 gems now',
           '다이아 주머니 (2,000)': 'Pouch of Gems (2,000)', '다이아 2,000개 즉시 획득': 'Get 2,000 gems now',
           '다이아 상자 (4,600)': 'Chest of Gems (4,600)', '다이아 4,600개 즉시 획득': 'Get 4,600 gems now',
           '다이아 {0} · 평소의 {1}배 · 이번 달 {2}번 남음': '{0} gems · {1}x the usual · {2} left this month',
           '이번 달 구매 끝 · 매월 1일에 다시 열려요': 'Sold out this month · Back on the 1st',
           '다음 달': 'Next month', '월 {0}회': '{0}/month', '배': 'x', '다이아 폭탄': 'Gem Bomb', '최대 {0}배!': 'Up to {0}x!'})
# 11-17 상점 탭
EN.update({'패키지': 'Packs', '무료': 'Free', '상품': 'Items'})
# 11-18 1차 업데이트: 무료 총알 · 컬렉션 · 카피친구 · 친구 던전
EN.update({
    '총알 {0}개를 인벤토리에 넣었습니다': 'Added {0} bullets to your inventory', '인벤토리가 꽉 차 있어 총알을 받지 못했습니다': 'Inventory is full - no bullets received',
    '인벤토리가 꽉 차서 총알 {0}개만 받았습니다': 'Inventory full - only {0} bullets received', '지금은 들어갈 수 없습니다': "You can't enter right now",
    '오늘 입장을 다 썼습니다': 'No entries left today', '친구 던전 Lv.{0}': 'Friend Dungeon Lv.{0}', '보스 {0}/{1}': 'Boss {0}/{1}',
    '없는 친구입니다': 'Unknown friend', '친구 던전 Lv.{0} 부터 만날 수 있어요': 'Meet them from Friend Dungeon Lv.{0}', '최대 레벨입니다': 'Max level',
    '카드가 부족합니다 ({0}/{1})': 'Not enough cards ({0}/{1})', '친구 던전 Lv.{0} 성공!': 'Friend Dungeon Lv.{0} cleared!',
    '컬렉션': 'Collection', '카피친구': 'Capy Friends', '보스 피해': 'Boss DMG', '{0} Lv.{1}! {2} +{3}%': '{0} Lv.{1}! {2} +{3}%',
    '{0} 최대 레벨 · {1} +{2}%': '{0} max level · {1} +{2}%', '다음 레벨까지 카드 {0}/{1} · {2} +{3}% → +{4}%': 'Cards to next level {0}/{1} · {2} +{3}% → +{4}%',
    '던전 Lv.{0}': 'Dungeon Lv.{0}', '레벨 업!': 'Level up!', '친구 던전': 'Friend Dungeon', '깬 단계': 'cleared',
    '깬 단계는 왼쪽 버튼으로 다시 골라 도전할 수 있어요': 'Use the left button to replay cleared levels',
    '{0}초 안에 보스 {1}마리를 모두 처치!': 'Defeat all {1} bosses in {0}s!', '보스 체력': 'Boss HP', '스테이지 {0} 수준': 'Stage {0} level',
    '이기면 카피친구 카드 {0}장': 'Win: {0} Capy Friend cards', '오늘 입장': "Today's entries", '실패해도 사용한 입장은 돌아오지 않습니다': 'Entries are not refunded on failure',
    '입장': 'Enter', '광고 보고 입장': 'Watch ad to enter', '내일 다시': 'Come back tomorrow', '친구': 'Friends', '남은 보스 {0}/{1}': 'Bosses left {0}/{1}',
    '카피친구 카드 {0}장': '{0} Capy Friend cards', '새 친구!': 'New!', '사용한 입장은 돌아오지 않습니다': 'Used entries are not refunded',
    '친구 던전이 열렸습니다!': 'Friend Dungeon unlocked!', '컬렉션이 열렸습니다!': 'Collection unlocked!',
    '무료 총알': 'Free Bullets', '광고 1편 · D 등급 총알 5개 · 하루 3번': '1 ad · 5 D-grade bullets · 3 per day', '금전': 'Gold',
    '토끼': 'Rabbit', '다람쥐': 'Squirrel', '햄스터': 'Hamster', '양': 'Sheep', '염소': 'Goat', '사슴': 'Deer', '나무늘보': 'Sloth', '코알라': 'Koala',
    '인벤토리가 꽉 차있으면 보상을 받을 수 없습니다.': "You can't receive the reward while your inventory is full.", '광고 1편 · D 등급 총알 1개 · 하루 3번': '1 ad · 1 D-grade bullet · 3 per day',
    'Stage 2-1 에서 열립니다': 'Unlocks at Stage 2-1', '보급품이 열렸습니다!': 'Supplies unlocked!',
    '던전': 'Dungeon',
    '웜뱃': 'Wombat', '기니피그': 'Guinea Pig', '너구리': 'Raccoon', '고양이': 'Cat', '강아지': 'Puppy', '젖소': 'Cow', '당나귀': 'Donkey',
})

# ---------- 11-20 2차 업데이트 (시너지 · 도감 · 연구소 · 차원 균열 · 유물) ----------
EN.update({
    '처형!': 'Execute!', '행운의 클로버! D 등급 총알 +1': 'Lucky Clover! +1 D-grade bullet', '보스전용': 'Boss',
    '없는 연구입니다': 'Unknown research', '연구 포인트가 부족합니다 ({0}/{1})': 'Not enough Research Points ({0}/{1})', '되돌릴 연구가 없습니다': 'No research to reset',
    '균열의 파편이 부족합니다 ({0}/{1})': 'Not enough Rift Shards ({0}/{1})', '없는 유물입니다': 'Unknown relic', '아직 없는 유물입니다': "You don't own this relic yet",
    '조각이 부족합니다 ({0}/{1})': 'Not enough pieces ({0}/{1})', '장착 칸이 가득 찼습니다 (먼저 하나를 해제하세요)': 'All slots are full (unequip one first)',
    '차원 균열 Lv.{0}': 'Dimension Rift Lv.{0}', '균열 보스!': 'Rift Boss!', '웨이브 {0}/{1}': 'Wave {0}/{1}', '차원 균열 Lv.{0} 돌파!': 'Dimension Rift Lv.{0} cleared!',
    '도감': 'Codex', '웨이브 {0}/{1} · 남은 좀비 {2}': 'Wave {0}/{1} · Zombies left {2}', '첫 돌파 보너스: 다이아 {0} · 파편 {1}': 'First clear bonus: {0} gems · {1} shards',
    '균열의 파편': 'Rift Shards', '유물': 'Relics', '차원 균열': 'Dimension Rift', '분대 시너지': 'Squad Synergy', '아무거나': 'any',
    '서로 다른 탄종 3개': '3 different types', '지금: {0}': 'Active: {0}', '지금: 없음': 'Active: none',
    '장착 3칸의 탄종 조합 · 여러 개가 맞으면 위쪽 하나만': 'Based on your 3 equipped ammo types · only the top match applies',
    '카피바라 왕관 x{0}': 'Capybara Crown x{0}', '차원 균열 Lv.{0} 을 깨면 열립니다': 'Unlocks after clearing Dimension Rift Lv.{0}',
    '아래 유물을 눌러 장착하세요': 'Tap a relic below to equip it', '전설 확정까지 {0}회': 'Legendary guaranteed in {0}', '빈 칸': 'Empty', '균열 Lv.{0}': 'Rift Lv.{0}',
    '보유 효과 (장착 안 해도): 공격력 +{0}%': 'Owned bonus (even unequipped): ATK +{0}%', '미보유': 'Not owned', '광고 소환': 'Ad Summon',
    '1회 소환': 'Summon x1', '파편': 'Shards', '10회 소환': 'Summon x10', '아직 없음': 'Not owned yet', '조각 {0}/{1}': 'Pieces {0}/{1}',
    '보유 효과: 레벨마다 공격력 +{0}%': 'Owned bonus: ATK +{0}% per level', '레벨 업': 'Level Up', '유물 소환': 'Relic Summon', '조각': 'Piece',
    '좀비 도감': 'Zombie Codex', '전술 연구소': 'Tactics Lab', '모두 받기': 'Claim All', '받을 보상이 없습니다': 'Nothing to claim',
    '아직 만나지 못한 좀비입니다': "You haven't met this zombie yet", '{0} · 모든 단계 완료 ({1}마리)': '{0} · all tiers done ({1} kills)',
    '{0} · {1}/{2}마리 → 다이아 {3} · RP {4}': '{0} · {1}/{2} kills → {3} gems · {4} RP',
    '발견 {0}/{1} · 받은 단계 {2}/{3} · 연구 포인트 {4}': 'Found {0}/{1} · Tiers {2}/{3} · Research Points {4}', '연구 초기화': 'Reset Research',
    '오늘 1번 무료': 'Free once today', '연구를 모두 되돌리고 연구 포인트 {0} 을(를) 돌려받을까요?': 'Reset all research and get {0} Research Points back?',
    '연구 포인트 {0} · 도감 단계를 받으면 모입니다': 'Research Points {0} · earned from Codex tiers', '연구': 'Research',
    '오늘의 변이': "Today's mutation", '유리한 세팅': 'Good with', '{0}초 안에 균열 보스 {1}마리를 처치!': 'Defeat {1} rift bosses within {0}s!',
    '{0}초 안에 웨이브 3개를 모두 처치!': 'Clear all 3 waves within {0}s!', '잡졸 {0} · 엘리트 {1} · 보스': '{0} minions · {1} elites · boss',
    '이기면 균열의 파편 {0}개': 'Win: {0} Rift Shards', '없음 — 3칸 탄종 조합을 맞춰 보세요 (눌러서 목록)': 'None — match your 3 ammo types (tap for list)',
    '무료 유물 소환': 'Free Relic Summon', '광고 1편 · 유물 1회 소환 · 하루 1번 (차원 균열이 열리면)': '1 ad · 1 relic summon · once a day (after the Rift opens)',
    'Stage 8-1 에서 열립니다': 'Unlocks at Stage 8-1', '분대 시너지가 열렸습니다!': 'Squad Synergy unlocked!', 'Stage 15-1 에서 열립니다': 'Unlocks at Stage 15-1',
    '좀비 도감 · 전술 연구소가 열렸습니다!': 'Zombie Codex · Tactics Lab unlocked!', 'Stage 30-1 에서 열립니다': 'Unlocks at Stage 30-1',
    '차원 균열이 열렸습니다! (2부 개방)': 'The Dimension Rift has opened! (Part 2)', '차원문이 열렸다! 2부 시작이야!': 'The rift is open! Part 2 begins!',
    '저 너머에서 처음 보는 좀비들이 와!': 'New zombies are coming through!',
    # 시너지
    '정밀 사격': 'Precision Fire', '치명타 확률 +{0}% · 치명타 피해 +{1}%': 'Crit chance +{0}% · Crit DMG +{1}%', '근접 제압': 'Close Suppression',
    '산탄 +{0}발 · 넉백 x{1}': '+{0} pellets · Knockback x{1}', '탄막 폭주': 'Bullet Storm', '공격속도 +{0}% (상한을 넘으면 공격력으로)': 'Attack speed +{0}% (overflow becomes ATK)',
    '관통 일섬': 'Piercing Flash', '관통 +{0} · 꿰뚫을 때마다 피해 +{1}%': 'Pierce +{0} · +{1}% DMG per pierce', '프리즘 과부하': 'Prism Overload',
    '보스 피해 +{0}% · 레이저 굵게': 'Boss DMG +{0}% · thicker laser', '융단 폭격': 'Carpet Bombing', '폭발 범위 +{0}% · {1}발마다 대형 미사일(피해 2배)': 'Blast radius +{0}% · big missile every {1} shots (2x DMG)',
    '화력 지원': 'Fire Support', '보스 피해 +{0}% · 폭발 피해 +{1}%': 'Boss DMG +{0}% · Blast DMG +{1}%', '약점 포착': 'Weak Spot',
    '치명타 확률 +{0}% · 보스전 시간 +{1}초': 'Crit chance +{0}% · Boss time +{1}s', '제압 사격': 'Suppressing Fire',
    '{0}번 쏠 때마다 앞으로 충격파 (분대 초당 피해 x{1}%)': 'Shockwave every {0} shots (squad DPS x{1}%)', '전술 분대': 'Tactical Squad', '공격력 +{0}% · 골드 +{1}%': 'ATK +{0}% · Gold +{1}%',
    # 연구
    '치명타 훈련': 'Crit Training', '명중할 때 {0}% 확률로 치명타': '{0}% chance to crit on hit', '화력': 'Firepower', '치명타 증폭': 'Crit Amplifier',
    '치명타 피해 +{0}% (기본 150%)': 'Crit DMG +{0}% (base 150%)', '보스 처형': 'Boss Execution', '보스 체력 15% 이하일 때 피해 +{0}%': '+{0}% DMG when the boss is below 15% HP',
    '연쇄 번개': 'Chain Lightning', '명중할 때 {0}% 확률로 주변 3마리에 번개 (공격력 80%)': '{0}% chance on hit to zap 3 nearby (80% ATK)', '특수': 'Special',
    '빙결 탄두': 'Frost Rounds', '명중할 때 {0}% 확률로 1.5초 동안 이동 속도 -40% (보스 -15%)': '{0}% chance on hit to slow by 40% for 1.5s (boss 15%)',
    '연쇄 폭발': 'Chain Blast', '처치할 때 {0}% 확률로 주변에 폭발 (그 좀비 최대 체력의 15%)': '{0}% chance on kill to explode (15% of its max HP)',
    '보물 추적': 'Treasure Tracking', '돈가방 좀비 출현 +{0}% · 돈가방 골드 +{1}%': 'Money Bag zombies +{0}% · their gold +{1}%', '지원': 'Support',
    '보급 최적화': 'Supply Optimization', '방치 최대 시간 +{0}시간 · 방치 효율 +{1}%p': 'Idle max time +{0}h · idle rate +{1}%p',
    # 유물
    '황금 모래시계': 'Golden Hourglass', '보스전 · 던전 제한 시간 +{0}초': 'Boss · dungeon time +{0}s', '도적의 주머니': "Thief's Pouch",
    '스테이지 골드 +{0}% · 돈가방 출현 +{1}%': 'Stage gold +{0}% · Money Bags +{1}%', '날카로운 송곳니': 'Sharp Fang', '치명타 확률 +{0}%': 'Crit chance +{0}%',
    '가벼운 부츠': 'Light Boots', '분대 전진 속도 +{0}%': 'Squad advance speed +{0}%', '화약통 인형': 'Powder Keg Doll', '폭발 범위 +{0}% · 폭발 피해 +{1}%': 'Blast radius +{0}% · Blast DMG +{1}%',
    '광전사의 뿔': "Berserker's Horn", '보스 체력 50% 이하일 때 공격력 +{0}%': 'ATK +{0}% when the boss is below 50% HP', '얼음 수정': 'Ice Crystal',
    '좀비가 나오면 2초 동안 이동 속도 -{0}%': 'New zombies are slowed by {0}% for 2s', '행운의 클로버': 'Lucky Clover',
    '총알 분해 다이아 +{0}% · 합성할 때 {1}% 확률로 D 총알 하나 더': 'Salvage gems +{0}% · {1}% chance of a bonus D bullet when merging',
    '용의 심장': 'Dragon Heart', '8초마다 리더가 화염구 (분대 초당 피해 x{0}% 범위 피해)': 'Leader casts a fireball every 8s (squad DPS x{0}% area DMG)',
    '차원 시계': 'Dimension Clock', '번개 · 빙결 · 연쇄 폭발 확률 x{0}': 'Lightning · Frost · Chain Blast chance x{0}', '카피바라 왕관': 'Capybara Crown',
    '분대 시너지 효과 x{0}': 'Squad Synergy effect x{0}', '무한의 탄창': 'Infinite Magazine', '{0}발 쏠 때마다 총알 1발 더': '+1 bullet every {0} shots',
    # 변이
    '군단 균열': 'Legion Rift', '웨이브 마릿수 x{0} · 한 마리 체력 x{1}': 'Wave size x{0} · HP each x{1}', '미사일 · 산탄 · 연쇄 폭발': 'Missiles · Shotguns · Chain Blast',
    '중갑 균열': 'Armored Rift', '일반 피해 x{0} · 관통 · 레이저 · 치명타 피해 x{1}': 'Normal DMG x{0} · Pierce · Laser · Crit DMG x{1}', '관통 · 레이저 · 치명타 연구': 'Pierce · Laser · Crit research',
    '질주 균열': 'Sprint Rift', '좀비 이동 속도 x{0} · 빙결 효과 x{1}': 'Zombie speed x{0} · Frost effect x{1}', '빙결 탄두 · 산탄 넉백': 'Frost Rounds · Shotgun knockback',
    '거신 균열': 'Titan Rift', '웨이브 1~2 없이 보스 {0}마리 · 파편 x{1}': 'No waves 1-2 · {0} bosses · Shards x{1}', '보스 처형 · 단발/레이저 · 모래시계': 'Boss Execution · Single/Laser · Hourglass',
    '황금 균열': 'Golden Rift', '돈가방 좀비가 {0}% 섞임 · 이기면 골드 보너스 (좀비 {1}마리분)': '{0}% Money Bag zombies · win for bonus gold ({1} kills worth)',
    '도적의 주머니 · 보물 추적': "Thief's Pouch · Treasure Tracking",
})


# ---------- 11-20 2차 수정 ----------
EN.update({
    '{0} 획득!': '{0} acquired!', '구매 한도를 다 채웠습니다': 'Purchase limit reached', '앞 연구 슬롯을 먼저 구매하세요': 'Buy the previous research slot first',
    '먼저 연구해서 Lv.1 을 만드세요': 'Research it to Lv.1 first', '연구 칸이 가득 찼습니다 (해제하거나 상점에서 칸 추가)': 'Research slots are full (unequip one or buy a slot in the Shop)',
    '{0}번 남음': '{0} left', '시너지': 'Synergy', '지금: {0} — 세 칸 모두 {1} 등급 이상이면 켜짐': 'Now: {0} — activates when all 3 are {1} grade or higher',
    '장착 3칸 탄종 조합 · {0} 등급 이상 3칸 · 여러 개가 맞으면 위쪽 하나만': 'Based on your 3 equipped types · all {0}+ grade · only the top match applies',
    '공격력 +{0}%': 'ATK +{0}%', '장착 안 해도 · 유물 레벨마다': 'even unequipped · per relic level', '광고 파편': 'Ad Shards',
    '발견 {0} · 받은 단계 {1} · 연구 포인트 {2}': 'Found {0} · Tiers {1} · Research Points {2}', '아래 연구의 [장착]을 눌러 넣으세요': 'Tap [Equip] on a research below',
    '연구 포인트 {0} · 장착 {1}/{2} · 도감 단계를 받으면 모입니다': 'Research Points {0} · Equipped {1}/{2} · earned from Codex tiers', '장착해야 효과': 'equip to activate',
    '세 칸 모두 {0} 등급 이상이면 켜짐': 'activates when all 3 are {0}+ grade', '무료 균열의 파편': 'Free Rift Shards',
    '광고 1편 · 균열의 파편 40개 · 하루 3번 (차원 균열이 열리면)': '1 ad · 40 Rift Shards · 3 per day (after the Rift opens)',
    '연구 슬롯 2번째': 'Research Slot 2', '연구 슬롯 3번째': 'Research Slot 3', '연구 슬롯 4번째': 'Research Slot 4', '연구 슬롯 5번째': 'Research Slot 5',
    '전술 연구소 장착 칸 +1 (영구)': '+1 Tactics Lab slot (permanent)', 'SSS 등급 랜덤 총알': 'Random SSS Ammo', 'SSS 등급 총알 1개 (종류 랜덤) · 최대 3번': '1 SSS-grade ammo (random type) · up to 3 times',
    'Stage 25-1 에서 열립니다': 'Unlocks at Stage 25-1', 'Stage 45-1 에서 열립니다': 'Unlocks at Stage 45-1', '산탄 +{0}발': '+{0} pellets',
    '보스 피해 +{0}%': 'Boss DMG +{0}%', '폭발 범위 +{0}%': 'Blast radius +{0}%', '보스 체력 20% 이하일 때 피해 +{0}%': '+{0}% DMG when the boss is below 20% HP',
    '명중할 때 {0}% 확률로 주변 10마리에 번개 (공격력 100%)': '{0}% chance on hit to zap 10 nearby (100% ATK)',
    '명중할 때 {0}% 확률로 빙결 (1.5초 느려짐 · 빙결된 적은 피해 +10%)': '{0}% chance on hit to freeze (slowed 1.5s · frozen enemies take +10% DMG)',
    '처치할 때 {0}% 확률로 주변에 폭발 (그 좀비 최대 체력의 10%)': '{0}% chance on kill to explode (10% of its max HP)',
})

# 11-20 본진 시스템 · 밸런스 (밸런스_검증.html 의견) · 업데이트 내용
EN.update({
    '다음 입장은 Lv.{0} 으로 골라 두었어요 (던전 창 화살표로 바꿀 수 있어요)': 'Next entry is set to Lv.{0} (change it with the arrows in the dungeon window)',
    '본진 붕괴!': 'Base Destroyed!', '본진이 무너졌다!': 'The base fell!',
    'Stage {0} 에서 강화 후 다시 도전': 'Upgrade at Stage {0} and try again', '다시 시작': 'Starting over',
    '반복 사냥 중 — 강화 후 다시 도전!': 'Farming — upgrade and try again!', '다음 스테이지 도전': 'Next Stage',
    '업데이트 내용': 'Update Notes', '아직 업데이트 내용이 없습니다': 'No update notes yet',
    '치명타 피해 +{0}% · 치명타 확률 +{1}%': 'Crit damage +{0}% · Crit chance +{1}%',
    '넉백 x{0} · 산탄 피해 +{1}%': 'Knockback x{0} · Shotgun damage +{1}%',
    '관통 +{0} · 관통탄 피해 +{1}%': 'Pierce +{0} · Piercing damage +{1}%',
    '보스 피해 +{0}% · 레이저 굵기 x{1}': 'Boss damage +{0}% · Laser width x{1}',
    '일반 몬스터 피해 +{0}%': 'Damage to normal monsters +{0}%',
    '명중할 때 {0}% 확률로 감속 (감속된 적이 받는 피해 +{1}%)': '{0}% chance on hit to slow (slowed enemies take +{1}% damage)',
    '골드 +{0}%': 'Gold +{0}%',
    '치명타 피해 +{0}% (기본 150%) · 치명타 확률 +{1}%': 'Crit damage +{0}% (base 150%) · Crit chance +{1}%',
    '보스 체력 25% 이하일 때 피해 +{0}%': 'Damage +{0}% when the boss is below 25% HP',
    '명중할 때 {0}% 확률로 번개 (맞은 적 + 주변 6마리 · 공격력 100%)': '{0}% chance on hit for lightning (target + 6 nearby · 100% damage)',
    '명중할 때 {0}% 확률로 빙결 (1.5초 느려짐 · 빙결된 적은 피해 +12%)': '{0}% chance on hit to freeze (slowed 1.5s · frozen enemies take +12% damage)',
    '처치할 때 {0}% 확률로 주변에 폭발 (그 좀비 최대 체력의 15%)': '{0}% chance on kill to explode nearby (15% of its max HP)',
    '돈가방 좀비 출현 +{0}% · 돈가방 골드 +{1}%': 'Money bag zombies +{0}% · Money bag gold +{1}%',
    '방치 최대 시간 +{0}시간 · 방치 효율 +{1}%p': 'Idle max time +{0}h · Idle efficiency +{1}%p',
    '골드 획득량 +{0}% (스테이지 · 방치 · 미션)': 'Gold gain +{0}% (stages · idle · missions)',
    '단단한 방패': 'Sturdy Shield', '본진 체력 +{0}%': 'Base HP +{0}%',
    '보스 몬스터 피해 +{0}%': 'Damage to bosses +{0}%',
    '본진을 때린 좀비를 {0}% 확률로 3초 동안 공격 속도 -{1}%': 'Zombies hitting the base: {0}% chance of -{1}% attack speed for 3s',
    '합성할 때 {0}% 확률로 D 등급 총알 하나 더': '{0}% chance of an extra D bullet when merging',
    '10초마다 하늘에서 화염구 (분대 초당 피해 x{0}% 범위 피해)': 'Every 10s a fireball falls from the sky (squad DPS x{0}% area damage)',
    '용의 심장 화염구를 {0}% 확률로 한 번 더': '{0}% chance for Dragon Heart to drop another fireball',
    '공격력 · 공격속도 +{0}% · 치명타 확률 +{1}% · 치명타 피해 +{2}%': 'ATK · Attack speed +{0}% · Crit chance +{1}% · Crit damage +{2}%',
    '무한의 카피바라': 'Infinite Capybara',
    '15초마다 환영 카피가 5초 동안 지원 사격 (리더 피해의 {0}%)': 'Every 15s a phantom capy gives 5s of support fire ({0}% of leader damage)',
    '본진 등장! 카피바라 앞 덩굴 울타리를 지키세요 — 무너지면 앞 스테이지로 물러나 다시 준비합니다': 'New: the Base! Defend the vine fence in front of the capybaras — if it falls you step back a stage to regroup',
    '분대 시너지 (Stage 15-1): SSS 등급 총알 3칸의 탄종 조합으로 10가지 효과': 'Squad Synergy (Stage 15-1): 10 effects from the bullet types of 3 SSS+ bullets',
    '좀비 도감 · 전술 연구소 (Stage 25-1): 좀비를 잡아 다이아와 연구 포인트를 모으세요': 'Zombie Codex · Tactics Lab (Stage 25-1): defeat zombies for gems and research points',
    '차원 균열 · 유물 12종 (Stage 35-1): 매일 바뀌는 변이 · 균열의 파편으로 유물 소환': 'Dimension Rift · 12 Relics (Stage 35-1): daily mutations · summon relics with rift shards',
    '새 전투 효과: 치명타 · 연쇄 번개 · 빙결 · 하늘에서 떨어지는 화염구 · 환영 카피': 'New combat effects: crits · chain lightning · freeze · falling fireballs · phantom capy',
    'SS 등급 이상 단발 · 산탄 · 속사 · 관통 · 레이저 총알 공격력 상향': 'SS+ single · shotgun · rapid · piercing · laser bullets deal more damage',
    '상점: 연구 슬롯 · SSS 등급 랜덤 총알 · 무료 균열의 파편': 'Shop: research slots · random SSS bullet · free rift shards',
    '던전 소탕: 모든 광고 제거 패키지 보유 시 비밀던전 · 보스 · 친구 던전을 바로 소탕할 수 있어요': 'Dungeon Sweep: instant sweep for Secret, Boss and Friend dungeons with Remove All Ads',
    '보스 체력은 화면 아래 막대로 · 업데이트 내용은 설정에서 다시 볼 수 있어요': 'Boss HP bar moved to the bottom · Update notes are in Settings',
})

# 11-20 수정_01 (소탕 · 유물 35-1 · 연구소 · 정보 상자)
EN.update({
    '소탕은 모든 광고 제거 패키지가 있으면 쓸 수 있어요': 'Sweep is available with the Remove All Ads pack',
    '지금은 할 수 없습니다': "You can't do that right now", '한 번 깬 뒤에 소탕할 수 있습니다': 'Clear it once to unlock Sweep',
    '소탕 완료!': 'Sweep complete!', '소탕': 'Sweep', '광고 제거 패키지': 'No-Ads Pack',
    '시너지는 {0} 등급 총알부터 적용 가능합니다 (장착 3칸 모두)': 'Synergy works with {0}+ bullets only (all 3 equipped)',
    '지금 효과': 'Current effect', '다음 레벨': 'Next level', '보유 효과 (장착 안 해도)': 'Owned bonus (even unequipped)', '장착 중': 'Equipped',
    '얻으면': 'When obtained', '얻는 법': 'How to get', '균열의 파편으로 소환': 'Summon with rift shards', '레벨마다 공격력 +{0}%': 'ATK +{0}% per level',
    '지금': 'Now', '연구소': 'Lab', '연구 효과 (장착한 연구)': 'Research effects (equipped)', '장착한 연구가 없습니다 — 아래 [장착]': 'No research equipped — tap [Equip] below',
    '아직 연구 안 함': 'Not researched yet', 'Lv.1 효과': 'Lv.1 effect', '비용 RP {0} · 가진 RP {1}': 'Cost {0} RP · You have {1} RP',
    '없음 — SSS 등급 총알 3칸부터 적용 (눌러서 목록)': 'None — needs 3 SSS+ bullets (tap for list)',
    '광고 1편 · 균열의 파편 40개 · 하루 3번 (유물이 열리면)': '1 ad · 40 rift shards · 3 per day (once relics unlock)',
    'Stage 35-1 에서 열립니다': 'Unlocks at Stage 35-1', '유물이 열렸습니다! (총알 [유물] 탭)': 'Relics unlocked! (Ammo > Relics tab)',
    '치명타 확률 +{0}%': 'Crit chance +{0}%', '치명 피해 +{0}% · 치명타 +{1}%': 'Crit dmg +{0}% · Crit +{1}%', '보스 처형 +{0}%': 'Boss execute +{0}%',
    '연쇄 번개 {0}%': 'Chain lightning {0}%', '빙결 {0}%': 'Freeze {0}%', '연쇄 폭발 {0}%': 'Chain blast {0}%',
    '돈가방 +{0}% · 골드 +{1}%': 'Money bags +{0}% · Gold +{1}%', '방치 +{0}시간 · +{1}%p': 'Idle +{0}h · +{1}%p',
    '도감': 'Codex',
})

# 11-20 본진_밸런스_적용.html 의견 (해금 안내 · 소탕 결과 · 상자)
EN.update({
    '새 기능!': 'New!', '알겠어!': 'Got it!', '받은 것': 'Rewards', '능력치': 'Stats', '보유 효과': 'Owned bonus', '카피친구': 'CapyFriends', '카드 {0}/{1}': 'Cards {0}/{1}',
    '도전 던전이 열렸어! 60초 안에 좀비를 몽땅 잡으면 다이아를 줄게~': 'Challenge unlocked! Defeat every zombie in 60s for gems~',
    '총알을 뽑아 보자! 같은 등급 두 개를 겹치면 더 센 총알이 돼. 장착 카드에 끌어다 놔~': "Let's draw bullets! Stack two of the same grade for a stronger one. Drag it onto a card~",
    '코스튬이 열렸어! 모으기만 해도 능력치가 쑥쑥 오른다구~': 'Costumes unlocked! Just collecting them boosts your stats~',
    '상점이 열렸어! 광고를 보면 무료 다이아도 받을 수 있어~': 'The shop is open! Watch an ad for free gems too~',
    '미션이 생겼어! 좀비 잡고 강화하면 다이아를 줄게!': 'Missions! Defeat zombies and upgrade to earn gems!',
    '광고 한 편이면 공격력이랑 골드가 2배! 바쁠 때 켜 둬~': 'One ad doubles ATK and gold! Turn it on when you are busy~',
    '절전모드! 화면을 어둡게 하고 배터리를 아끼면서 계속 싸워 줄게~': 'Power saving! I will keep fighting with a dim screen to save battery~',
    '비밀던전이 열렸어! 모든 공격이 1 피해야. 반짝이는 광석을 깨서 다이아를 캐자!': 'Secret dungeon! Every hit deals 1 damage. Break the shiny ores for gems!',
    '보급품을 모으면 분대가 영원히 강해져! 다이아로 하나씩 모아 봐~': 'Supplies make the squad stronger forever! Collect them with gems~',
    '보스 던전이 열렸어! 하루 티켓으로 센 보스를 잡고 다이아를 왕창 받자!': 'Boss dungeon! Use daily tickets to beat strong bosses for lots of gems!',
    '친구 던전이 열렸어! 보스 3마리를 잡으면 카피친구 카드를 줘. 친구들이 도와줄 거야~': 'Friend dungeon! Beat 3 bosses for CapyFriend cards. Friends will help you~',
    '분대 시너지! SSS 등급 총알 3칸의 탄종 조합으로 특별한 힘이 생겨~': 'Squad synergy! Combine the types of 3 SSS+ bullets for a special power~',
    '좀비 도감이랑 전술 연구소가 열렸어! 좀비를 잡을수록 연구 포인트가 쌓여~': 'Zombie Codex and Tactics Lab! Defeating zombies earns research points~',
    '유물이 열렸어! 균열의 파편으로 소환해서 장착하면 신기한 힘이 생겨~': 'Relics unlocked! Summon them with rift shards and equip for amazing powers~',
    '차원 균열이 열렸어! 매일 바뀌는 변이를 이겨 내고 파편을 모으자!': 'Dimension Rift! Beat the daily mutation and collect shards!',
})
EN.update({'도전 던전': 'Challenge Dungeon', '무기 (총알 뽑기/합성)': 'Ammo (draw / merge)', '반복 미션': 'Missions', '공격/골드 x2 버프': 'ATK / Gold x2 Buff', '보급품 (수집품)': 'Supplies', '보스 던전': 'Boss Dungeon', '친구 던전 (카피친구)': 'Friend Dungeon (CapyFriends)', '분대 탄종 시너지': 'Squad Synergy', '좀비 도감 · 전술 연구소': 'Zombie Codex · Tactics Lab', '차원 균열 (2부)': 'Dimension Rift (Part 2)'})   # 11-20 해금 안내 창 제목 (Content_Name)
EN.update({'광고 없이 바로 보상 + 다이아 1000 · 비밀던전·보스·친구 던전 소탕': 'No ads, instant rewards · Sweep for Secret/Boss/Friend dungeons'})   # 11-20 광고 제거 + 소탕
EN.update({'좀비다! 잠시 멈춰!': 'Zombies! Hold it!', '멈춰! 여기서 막자!': "Stop! Let's hold them here!", '좀비 떼 발견! 다들 멈춰!': 'Zombie horde! Everyone stop!'})   # 11-20 Halt 대사


def code_strings():
    """(글자, 파일) — 주석·Debug 줄 제외, $"" 안 한글은 경고"""
    out, warn = [], []
    # 따옴표 사이 조각을 겹쳐서 모두 봄: $"{L.T("광산")} …" 안의 "광산" 도 잡힘.
    # (따옴표 밖 조각은 코드라 한글이 없음 → 한글 있는 조각 = 글자)
    seg = re.compile(r'(?="((?:[^"\\\n]|\\.)*)")')
    for f in sorted(glob.glob(os.path.join(SCRIPTS, '**', '*.cs'), recursive=True)):
        rel = os.path.relpath(f, SCRIPTS).replace('\\', '/')
        if rel.startswith('Editor/'): continue
        for n, line in enumerate(io.open(f, encoding='utf-8'), 1):
            s = line.strip()
            if 'Debug.Log' in line or s.startswith('//'): continue
            # 줄 끝 주석 떼기 (글자 밖의 // 만)
            q, cut = False, len(line)
            for i, ch in enumerate(line):
                if ch == '"' and (i == 0 or line[i - 1] != '\\'): q = not q
                if not q and line.startswith('//', i): cut = i; break
            code = line[:cut]
            for m in seg.finditer(code):
                t = m.group(1)
                if not KO.search(t) or t in SKIP or '{L.' in t or 'L.T(' in t: continue
                # $"" 안에 한글이 그대로 박힌 글자 = 번역 안 됨 → 알림
                if re.search(r'\{[^}]*\}', t) and not re.fullmatch(r'[^{}]*(\{\d\}[^{}]*)*', t): warn.append(f'{rel}:{n}: {t}'); continue
                out.append((t, rel))
    return out, warn


def table_strings():
    out = []
    for name, cols in TABLE_COLS:
        p = os.path.join(TABLES, name + '.csv')
        if not os.path.exists(p): continue
        for r in csv.DictReader(io.open(p, encoding='utf-8-sig')):
            for c in cols:
                v = (r.get(c) or '').strip()
                if v and v != '-' and KO.search(v): out.append((v.replace('\n', '\\n'), name + '.' + c))
    return out


# 12-01 4차 업데이트: 생존의 던전 · 새 대사 · 화면 글자의 영어는 그 도구들 안에
import survival_1201, speech_1201, survival_en
for m in (survival_1201, speech_1201, survival_en): EN.update(m.EN)


def main():
    old = {}
    if os.path.exists(OUT):
        ws = openpyxl.load_workbook(OUT).worksheets[0]
        for row in ws.iter_rows(min_row=2, values_only=True):
            if row and row[0]: old[str(row[0])] = (row[1] or '', row[2] or '')
    code, warn = code_strings()
    rows, seen = [], set()
    for t, where in code + table_strings():
        if t in seen: continue
        seen.add(t)
        en = old[t][0] if t in old and old[t][0] else EN.get(t, '')
        rows.append((t, en, where))
    # 코드·표에서 사라진 줄도 지우지 않고 맨 아래에 둠 (직접 쓴 영어 보존)
    gone = [(k, v[0], '(지금은 안 씀) ' + v[1].replace('(지금은 안 씀) ', '')) for k, v in old.items() if k not in seen]

    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = 'String'
    ws.append(['Key', 'EN', 'Where'])
    for r in rows + gone: ws.append(list(r))
    head = PatternFill('solid', fgColor='2F5233')
    for c in ws[1]: c.font = Font(bold=True, color='FFFFFF'); c.fill = head
    miss = PatternFill('solid', fgColor='FFE699')
    for row in ws.iter_rows(min_row=2):
        if not row[1].value: row[1].fill = miss          # 영어가 빈 칸 = 노란색
        for c in row: c.alignment = Alignment(wrap_text=True, vertical='top')
    ws.column_dimensions['A'].width = 60; ws.column_dimensions['B'].width = 60; ws.column_dimensions['C'].width = 30
    ws.freeze_panes = 'A2'
    wb.save(OUT)
    empty = [r[0] for r in rows if not r[1]]
    print(f'String.xlsx: {len(rows)}줄 (영어 빈 칸 {len(empty)}) · 안 쓰는 줄 {len(gone)}')
    for e in empty: print('  영어 없음:', e)
    for w in warn: print('  [경고] 번역 못 하는 글자($"" 안 한글):', w)
    # String.xlsx 만 csv 로 (다른 표는 건드리지 않음)
    import xlsx2csv
    wb = openpyxl.load_workbook(OUT, data_only=True)
    text = xlsx2csv.sheet_csv(wb.worksheets[0])
    with io.open(os.path.join(TABLES, 'String.csv'), 'w', encoding='utf-8-sig', newline='') as fp: fp.write(text)
    print('String.csv 씀')


if __name__ == '__main__':
    main()

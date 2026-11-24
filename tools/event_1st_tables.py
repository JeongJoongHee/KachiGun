# -*- coding: utf-8 -*-
"""이벤트 1차 (크리스마스 산타 뽑기) 표 만들기.
사용: PYTHONUTF8=1 python tools/event_1st_tables.py
     --csv-only      Event.xlsx 가 Excel 에 열려 있을 때: 게임이 읽는 csv 만 씀 (Excel 을 닫은 뒤 옵션 없이 다시 돌릴 것)
     --xlsx-to <폴더> 그 폴더에 Event.xlsx 만 만듦 (시험용 복사본)
 - Table/Event.xlsx 새로 만듦 (Event_Config · Event_Mission · Event_Gacha_Pool · Event_Milestone)
 - Table/Supply.xlsx 에 Acquire_Type 칸 + 26번 선물 상자 (이미 있으면 값만 맞춤)
 - Skin.xlsx 는 수식 칸이 있어 tools/event_1st_skin.ps1 (Excel) 로 고침 — 이 도구는 csv 만 뽑음
 - csv 는 이벤트 · Skin_Table · Supply_Collection 만 씀 (다른 표의 끝자리 반올림 차이를 건드리지 않게)
값은 이벤트/이벤트_1차_기획서.html 사용자 의견(키 kachigun-event1-1124) 기준.
"""
import copy, io, os, sys, tempfile
import openpyxl
from openpyxl.styles import Font, PatternFill

TOOLS = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, TOOLS)
import xlsx2csv

ROOT = os.path.join(TOOLS, '..', 'Kachi_Gun')
TABLE = os.path.join(ROOT, 'Table')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Tables')

CONFIG = [
    ('Event_Id', 'Title', 'Enabled', 'Start_KST', 'End_KST', 'Total_Mission_Days', 'Pity_Target',
     'Ad_Coin_Daily', 'Diamond_Coin_Cost', 'Diamond_Coin_Limit', 'Expire_Gem_Per_Coin'),
    # 종료 시각은 그 순간부터 끝 (12-16 00:00 KST = 12-15 까지 21일) · 사용자 의견: 하루 당김 · 교환 한도 300
    # 11-24 밤 사용자 "시작을 하루 당겨서 11월 25일 시작(KST)" → 21일 그대로 끝도 하루 당김 (11-25 ~ 12-16 00:00)
    ('xmas_2026', '크리스마스 이벤트', 1, '2026-11-25 00:00', '2026-12-16 00:00', 14, 300, 1, 100, 300, 30),
]
# Target = 일차당 양. Kill: N일차 = 누적 2,000 x N (열린 일차까지만 쌓임) · 던전: N일차 = 누적 3 x N (14일차 42번) · Login: 접속한 날 수
MISSIONS = [
    ('Order', 'Mission_Id', 'Name', 'Type', 'Target', 'Coin_Reward'),
    (1, 'ev_login', '접속 하기', 'Login', 1, 1),
    (2, 'ev_kill', '좀비 처치하기', 'Kill', 2000, 1),
    # 11-24 밤 사용자 결함 검증 의견 "친구 2 · 보스 2 · 광산 2 — 던전은 다 2번" (일차당 2 · 14일차 28번)
    (3, 'ev_mine', '비밀던전 이용하기', 'Mine', 2, 1),
    (4, 'ev_boss', '보스 던전 이용하기', 'Boss', 2, 1),
    (5, 'ev_friend', '친구 던전 이용하기', 'Friend', 2, 1),
]
# Reward_Id: Skin/Supply = 번호 · RandBullet = 등급 번호(C 1 · B 2) · Dup_Gems = 이미 가졌거나 아직 안 열린 콘텐츠일 때 대신 주는 다이아
POOL = [
    ('Id', 'Tier', 'Name', 'Reward_Type', 'Reward_Id', 'Amount', 'Weight', 'Dup_Gems'),
    ('ev_p_skin', 'Jackpot', '산타클로스', 'Skin', 18, 1, 0.5, 1500),
    ('ev_p_supply', 'Jackpot', '크리스마스 선물 상자', 'Supply', 26, 1, 1.0, 1000),
    ('ev_p_gem_l', 'Rare', '다이아 (대)', 'Gems', 0, 150, 4.5, 0),
    ('ev_p_shard', 'Rare', '균열의 파편', 'RiftShards', 0, 60, 6.0, 80),
    ('ev_p_bul_c', 'Rare', 'C등급 랜덤 총알', 'RandBullet', 1, 1, 8.0, 0),      # 사용자 의견: 희귀 = C
    ('ev_p_gem_s', 'Common', '다이아 (소)', 'Gems', 0, 40, 18.0, 0),
    ('ev_p_friend', 'Common', '카피친구 랜덤 카드', 'FriendCards', 0, 2, 16.0, 50),
    ('ev_p_bul_d', 'Common', 'D등급 랜덤 총알', 'RandBullet', 0, 1, 16.0, 0),   # 사용자 의견: 일반 = D (B 는 오타)
    ('ev_p_gold_l', 'Common', '골드 상자', 'GoldKills', 0, 800, 10.0, 0),
    ('ev_p_gold_s', 'Common', '골드 주머니', 'GoldKills', 0, 300, 20.0, 0),
]
# Bullet Reward_Id = 총알 코드 (등급 x 10 + 종류: 0 단발 · 4 레이저)
MILESTONES = [
    ('Pulls', 'Name', 'Reward_Type', 'Reward_Id', 'Amount', 'Dup_Gems'),
    (30, 'A등급 기본 무기', 'Bullet', 30, 1, 0),
    (70, 'S등급 기본 무기', 'Bullet', 40, 1, 0),
    (150, 'SS등급 기본 무기', 'Bullet', 50, 1, 0),
    (250, 'SS등급 레이저 무기', 'Bullet', 54, 1, 0),
    (300, '산타클로스', 'Skin', 18, 1, 1500),
    (300, '크리스마스 선물 상자', 'Supply', 26, 1, 1000),
]
# 사용자 의견: 공격력 10 · 속도 2.5 · 금전 5 · 보스 2.5
SUPPLY_26 = {'Supply_Id': 26, 'Grade': '이벤트', 'Name': '크리스마스 선물 상자', 'Unlock_Chapter': 1, 'Cost_Gems': 0,
             'Atk_Bonus (%)': 10, 'Spd_Bonus (%)': 2.5, 'Gold_Bonus (%)': 5, 'Boss_Dmg_Bonus (%)': 2.5, 'Icon': 'supply_event_01', 'Acquire_Type': 'Event'}


def sheet(wb, name, rows):
    ws = wb.create_sheet(name)
    for r in rows: ws.append(list(r))
    for c in ws[1]:
        c.font = Font(bold=True, color='FFFFFF'); c.fill = PatternFill('solid', fgColor='2F5233')
    for i in range(1, len(rows[0]) + 1):
        ws.column_dimensions[openpyxl.utils.get_column_letter(i)].width = 20
    ws.freeze_panes = 'A2'


def build_event(path=None):
    wb = openpyxl.Workbook(); wb.remove(wb.active)
    sheet(wb, 'Event_Config', CONFIG); sheet(wb, 'Event_Mission', MISSIONS)
    sheet(wb, 'Event_Gacha_Pool', POOL); sheet(wb, 'Event_Milestone', MILESTONES)
    wb.save(path or os.path.join(TABLE, 'Event.xlsx'))
    total = sum(r[6] for r in POOL[1:])
    assert abs(total - 100) < 1e-9, total


def build_supply():
    p = os.path.join(TABLE, 'Supply.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb.worksheets[0]
    head = [c.value for c in ws[1]]
    if 'Acquire_Type' not in head:
        ws.cell(1, len(head) + 1, 'Acquire_Type')
        ws.cell(1, len(head) + 1)._style = copy.copy(ws.cell(1, len(head))._style)
        head.append('Acquire_Type')
        for row in range(2, ws.max_row + 1):
            if ws.cell(row, 1).value is not None: ws.cell(row, len(head), 'Gems')
    row = next((r for r in range(2, ws.max_row + 1) if ws.cell(r, 1).value == 26), None)
    if row is None:
        row = next((r for r in range(2, ws.max_row + 2) if ws.cell(r, 1).value is None), ws.max_row + 1)
    for k, v in SUPPLY_26.items(): ws.cell(row, head.index(k) + 1, v)
    wb.save(p)


def export(event_path=None):
    names = []
    for f in ('Event', 'Skin', 'Supply'):
        wb = openpyxl.load_workbook(event_path if f == 'Event' and event_path else os.path.join(TABLE, f + '.xlsx'), data_only=True)
        for ws in wb.worksheets:
            n = xlsx2csv.csv_name(ws.title)
            with io.open(os.path.join(OUT, n + '.csv'), 'w', encoding='utf-8-sig', newline='') as fp:
                fp.write(xlsx2csv.sheet_csv(ws))
            names.append(n)
    print('csv:', ', '.join(names))


if __name__ == '__main__':
    if '--xlsx-to' in sys.argv:
        build_event(os.path.join(sys.argv[sys.argv.index('--xlsx-to') + 1], 'Event.xlsx'))
    elif '--csv-only' in sys.argv:
        tmp = os.path.join(tempfile.mkdtemp(), 'Event.xlsx')
        build_event(tmp); export(tmp)
    else:
        build_event(); build_supply(); export()

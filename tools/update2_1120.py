# -*- coding: utf-8 -*-
"""11-20 2차 업데이트 (업데이트/2차 업데이트/2차_업데이트_기획서.md) 표 만들기 — 여러 번 돌려도 같은 결과.
사용: PYTHONUTF8=1 python tools/update2_1120.py   (그 뒤 python tools/strings_collect.py 로 영어 글자 + csv)

 1) Table/Synergy.xlsx  Bullet_Synergy  : 분대 탄종 시너지 10종 (Rule_Type Same/Has/Set/Distinct · Priority 큰 것 하나만)
 2) Table/Codex.xlsx    Zombie_Codex    : 도감 단계 (일반 · 보스 x 5단계 목표 · 다이아 · 연구 포인트)
                        Research_Tree   : 전술 연구소 8종 (비용 = Cost_Base → Cost_Max 를 레벨에 따라 고르게 · 효과 = Val_Base + Val_Per_Lv x (Lv-1))
 3) Table/Rift.xlsx     Rift_Affix      : 일일 균열 변이 5종 (날짜로 하나)
                        Rift_Zombies    : 차원 균열에 나오는 좀비 (Wave Normal/Elite/Boss)
                        Relic_Master    : 유물 12종 (Val_Lv1 → Val_Lv10 고르게 · Own_Atk_Per_Lv = 보유 효과)
                        Relic_Level     : 레벨마다 필요한 조각
 4) Config.xlsx Global_Config 줄 · Unlock.xlsx synergy/codex/rift · Zombie.xlsx 판타지 12종 MinChapter 31~86 · Speech.xlsx RiftOpen · Shop.xlsx free_relic_ad
 ※ 숫자는 기획서 값 그대로 [임시] (사용자 규칙: 시스템 먼저, 밸런스는 마지막). 이미 있는 Synergy/Codex/Rift.xlsx 는 덮어씀 → 표를 직접 고쳤으면 이 도구 먼저 고칠 것
"""
import os
import openpyxl
from openpyxl.styles import Font, PatternFill

T = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Kachi_Gun', 'Table')
FILL = PatternFill('solid', fgColor='FFE9C46A')

# ---------------------------------------------------------------- 시너지
# (Id, 이름, 설명({0}{1} = Value1·2), Rule_Type, Types, Priority, Effect_Key, Value1, Value2)
SYNERGY = [
    ('syn_single3', '정밀 사격', '치명타 확률 +{0}% · 치명타 피해 +{1}%', 'Same', 'single', 100, 'Crit', 15, 35),
    ('syn_shotgun3', '근접 제압', '산탄 +{0}발 · 넉백 x{1}', 'Same', 'shotgun', 100, 'Pellet', 2, 1.5),
    ('syn_fast3', '탄막 폭주', '공격속도 +{0}% (상한을 넘으면 공격력으로)', 'Same', 'fast', 100, 'Speed', 25, 0),
    ('syn_pierce3', '관통 일섬', '관통 +{0} · 꿰뚫을 때마다 피해 +{1}%', 'Same', 'pierce', 100, 'Pierce', 3, 8),
    ('syn_laser3', '프리즘 과부하', '보스 피해 +{0}% · 레이저 굵게', 'Same', 'laser', 100, 'LaserBoss', 25, 1.4),
    ('syn_missile3', '융단 폭격', '폭발 범위 +{0}% · {1}발마다 대형 미사일(피해 2배)', 'Same', 'missile', 100, 'Missile', 25, 5),
    ('syn_heavy', '화력 지원', '보스 피해 +{0}% · 폭발 피해 +{1}%', 'Has', 'missile|laser', 80, 'Heavy', 20, 15),
    ('syn_hunter', '약점 포착', '치명타 확률 +{0}% · 보스전 시간 +{1}초', 'Set', 'single|pierce|laser', 70, 'Hunter', 12, 3),
    ('syn_suppress', '제압 사격', '{0}번 쏠 때마다 앞으로 충격파 (분대 초당 피해 x{1}%)', 'Set', 'shotgun|fast|pierce', 70, 'Wave', 10, 150),
    ('syn_tactical', '전술 분대', '공격력 +{0}% · 골드 +{1}%', 'Distinct', '', 10, 'Tactical', 15, 15),
]
RULE_NOTE = 'Rule_Type: Same = 세 칸 모두 Types 한 종류 · Has = Types 가 모두 들어 있음(나머지 칸은 아무거나) · Set = 세 칸이 정확히 Types 세 종류 · Distinct = 세 칸이 서로 다른 종류 / 장착 3칸이 다 차야 하고, 맞는 것 중 Priority 가 가장 큰 하나만'

# ---------------------------------------------------------------- 도감 · 연구소
CODEX = [   # (Role_Type, Tier, Kill_Target, Reward_Gems, Reward_RP)
    ('Normal', 1, 10, 30, 1), ('Normal', 2, 50, 50, 1), ('Normal', 3, 200, 80, 2), ('Normal', 4, 1000, 120, 2), ('Normal', 5, 5000, 200, 4),
    ('Boss', 1, 1, 30, 1), ('Boss', 2, 3, 50, 1), ('Boss', 3, 10, 80, 2), ('Boss', 4, 25, 120, 2), ('Boss', 5, 50, 200, 4),
]
# (Id, Branch, 이름, 설명({0}{1}), Max_Lv, Cost_Base, Cost_Max, Val_Base, Val_Per_Lv, Val2_Base, Val2_Per_Lv, Icon)
RESEARCH = [
    ('res_crit_rate', '화력', '치명타 훈련', '명중할 때 {0}% 확률로 치명타', 15, 2, 6, 2, 2, 0, 0),
    ('res_crit_dmg', '화력', '치명타 증폭', '치명타 피해 +{0}% (기본 150%)', 15, 2, 6, 10, 10, 0, 0),
    ('res_exec', '화력', '보스 처형', '보스 체력 15% 이하일 때 피해 +{0}%', 10, 3, 8, 15, 5, 0, 0),
    ('res_chain', '특수', '연쇄 번개', '명중할 때 {0}% 확률로 주변 3마리에 번개 (공격력 80%)', 10, 3, 8, 4, 1, 0, 0),
    ('res_frost', '특수', '빙결 탄두', '명중할 때 {0}% 확률로 1.5초 동안 이동 속도 -40% (보스 -15%)', 10, 3, 8, 5, 1, 0, 0),
    ('res_corpse', '특수', '연쇄 폭발', '처치할 때 {0}% 확률로 주변에 폭발 (그 좀비 최대 체력의 15%)', 10, 3, 8, 8, 2, 0, 0),
    ('res_treasure', '지원', '보물 추적', '돈가방 좀비 출현 +{0}% · 돈가방 골드 +{1}%', 10, 2, 6, 15, 15, 5, 5),
    ('res_offline', '지원', '보급 최적화', '방치 최대 시간 +{0}시간 · 방치 효율 +{1}%p', 10, 2, 6, 0.4, 0.4, 2, 2),
]

# ---------------------------------------------------------------- 차원 균열 · 유물
AFFIX = [   # (Id, 이름, 설명, Val1, Val2, 유리한 세팅)
    ('affix_swarm', '군단 균열', '웨이브 마릿수 x{0} · 한 마리 체력 x{1}', 2, 0.55, '미사일 · 산탄 · 연쇄 폭발'),
    ('affix_armor', '중갑 균열', '일반 피해 x{0} · 관통 · 레이저 · 치명타 피해 x{1}', 0.8, 1.35, '관통 · 레이저 · 치명타 연구'),
    ('affix_haste', '질주 균열', '좀비 이동 속도 x{0} · 빙결 효과 x{1}', 1.35, 2, '빙결 탄두 · 산탄 넉백'),
    ('affix_titan', '거신 균열', '웨이브 1~2 없이 보스 {0}마리 · 파편 x{1}', 2, 1.15, '보스 처형 · 단발/레이저 · 모래시계'),
    ('affix_gold', '황금 균열', '돈가방 좀비가 {0}% 섞임 · 이기면 골드 보너스 (좀비 {1}마리분)', 35, 600, '도적의 주머니 · 보물 추적'),
]
RIFT_Z = [('skeleton', 'Normal', 10), ('dog', 'Normal', 10), ('vampire', 'Normal', 8), ('werewolf', 'Normal', 8), ('spider', 'Normal', 8),
          ('mimic', 'Normal', 6), ('centaur', 'Normal', 7), ('yetiz', 'Normal', 7), ('eyeball', 'Normal', 7),
          ('golem', 'Elite', 10), ('cyclops', 'Elite', 10), ('kraken', 'Elite', 10),
          ('minotaur', 'Boss', 1), ('wyvern', 'Boss', 1), ('dragon', 'Boss', 1)]
# (Id, Grade, 이름, 설명({0}{1}), Weight, Effect_Key, Val_Lv1, Val_Lv10, Val2_Lv1, Val2_Lv10)
RELICS = [
    ('rel_hourglass', 'Rare', '황금 모래시계', '보스전 · 던전 제한 시간 +{0}초', 1, 'Time', 3, 8, 0, 0),
    ('rel_pouch', 'Rare', '도적의 주머니', '스테이지 골드 +{0}% · 돈가방 출현 +{1}%', 1, 'Pouch', 25, 80, 50, 50),
    ('rel_fang', 'Rare', '날카로운 송곳니', '치명타 확률 +{0}%', 1, 'Crit', 5, 15, 0, 0),
    ('rel_boots', 'Rare', '가벼운 부츠', '분대 전진 속도 +{0}%', 1, 'Advance', 20, 50, 0, 0),
    ('rel_keg', 'Epic', '화약통 인형', '폭발 범위 +{0}% · 폭발 피해 +{1}%', 1, 'Keg', 15, 40, 20, 60),
    ('rel_horn', 'Epic', '광전사의 뿔', '보스 체력 50% 이하일 때 공격력 +{0}%', 1, 'Horn', 20, 60, 0, 0),
    ('rel_crystal', 'Epic', '얼음 수정', '좀비가 나오면 2초 동안 이동 속도 -{0}%', 1, 'Crystal', 30, 50, 0, 0),
    ('rel_clover', 'Epic', '행운의 클로버', '총알 분해 다이아 +{0}% · 합성할 때 {1}% 확률로 D 총알 하나 더', 1, 'Clover', 20, 60, 3, 12),
    ('rel_dragon', 'Legend', '용의 심장', '8초마다 리더가 화염구 (분대 초당 피해 x{0}% 범위 피해)', 1, 'Dragon', 300, 600, 0, 0),
    ('rel_clock', 'Legend', '차원 시계', '번개 · 빙결 · 연쇄 폭발 확률 x{0}', 1, 'Clock', 1.3, 1.8, 0, 0),
    ('rel_crown', 'Legend', '카피바라 왕관', '분대 시너지 효과 x{0}', 1, 'Crown', 1.4, 2.0, 0, 0),
    ('rel_mag', 'Legend', '무한의 탄창', '{0}발 쏠 때마다 총알 1발 더', 1, 'Mag', 6, 3, 0, 0),
]
RELIC_NEED = [1, 2, 3, 5, 8, 12, 16, 22, 30]   # Lv2 ~ Lv10 (Lv1 = 처음 얻음)

CONFIG = [   # (키, 값, 단위, 분류, 표, 설명)
    ('Crit_Base_Mul', 150, '%', '2차 전투', 'Codex.xlsx', '11-20 치명타 기본 피해 (연구 치명타 증폭 · 시너지가 더함)'),
    ('Proc_Cooldown', 0.08, '초', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개 · 연쇄 폭발 한 번 터진 뒤 다음까지 (우르르 구간에서 한꺼번에 터지지 않게)'),
    ('Chain_Targets', 3, '마리', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개가 옮겨 가는 좀비 수'),
    ('Chain_Mul', 0.8, '배', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개 피해 = 맞은 총알 피해 x 이 값'),
    ('Chain_Radius', 3.2, '칸', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개가 닿는 거리'),
    ('Frost_Time', 1.5, '초', '2차 전투', 'Codex.xlsx', '11-20 빙결 시간'),
    ('Frost_Slow', 40, '%', '2차 전투', 'Codex.xlsx', '11-20 빙결 이동 속도 감소 (일반)'),
    ('Frost_Boss_Slow', 15, '%', '2차 전투', 'Codex.xlsx', '11-20 빙결 이동 속도 감소 (보스)'),
    ('Exec_Hp', 15, '%', '2차 전투', 'Codex.xlsx', '11-20 보스 처형: 보스 체력이 이 % 이하일 때'),
    ('Corpse_Hp_Pct', 15, '%', '2차 전투', 'Codex.xlsx', '11-20 연쇄 폭발 피해 = 죽은 좀비 최대 체력 x 이 %'),
    ('Corpse_Radius', 1.6, '칸', '2차 전투', 'Codex.xlsx', '11-20 연쇄 폭발 범위'),
    ('Research_Reset_Gems', 100, '다이아', '2차 연구소', 'Codex.xlsx', '11-20 연구 초기화 (하루 1번 무료, 그 뒤 이 다이아)'),
    ('Rift_Tickets', 2, '회/일', '2차 균열', 'Rift.xlsx', '11-20 차원 균열 하루 무료 입장'),
    ('Rift_Ad_Daily', 2, '회/일', '2차 균열', 'Rift.xlsx', '11-20 무료를 다 쓴 뒤 광고 보고 더 들어갈 수 있는 수'),
    ('Rift_Time', 60, '초', '2차 균열', 'Rift.xlsx', '11-20 제한 시간'),
    ('Rift_Ch_Base', 28, '챕터', '2차 균열', 'Rift.xlsx', '11-20 균열 Lv.N 체력 = 챕터 (이 값 + Rift_Ch_Step x N) 첫 스테이지 — Lv.1 = 챕터 30'),
    ('Rift_Ch_Step', 2, '챕터', '2차 균열', 'Rift.xlsx', '11-20 균열 한 단계마다 오르는 챕터'),
    ('Rift_W1', 20, '마리', '2차 균열', 'Rift.xlsx', '11-20 웨이브 1 잡졸 수'),
    ('Rift_W2', 5, '마리', '2차 균열', 'Rift.xlsx', '11-20 웨이브 2 엘리트 수'),
    ('Rift_Hp_Mul', 1, '배', '2차 균열', 'Rift.xlsx', '11-20 잡졸 체력 = 그 스테이지 좀비 체력 x 이 값 [임시]'),
    ('Rift_Elite_Hp', 4, '배', '2차 균열', 'Rift.xlsx', '11-20 엘리트 체력 = 잡졸 체력 x 이 값 [임시]'),
    ('Rift_Elite_Scale', 1.25, '배', '2차 균열', 'Rift.xlsx', '11-20 엘리트 크기'),
    ('Rift_Boss_Hp_Mul', 1, '배', '2차 균열', 'Rift.xlsx', '11-20 균열 보스 체력 = 친구 던전 보스와 같은 식 x 이 값 [임시]'),
    ('Rift_Wave_Gap', 0.8, '초', '2차 균열', 'Rift.xlsx', '11-20 웨이브를 다 잡은 뒤 다음 웨이브까지'),
    ('Rift_Shards', 60, '개', '2차 균열', 'Rift.xlsx', '11-20 이기면 균열의 파편 (Lv.1)'),
    ('Rift_Shards_Add', 10, '개', '2차 균열', 'Rift.xlsx', '11-20 단계마다 더 주는 파편'),
    ('Rift_First_Step', 5, '단계', '2차 균열', 'Rift.xlsx', '11-20 이 단계마다(5 · 10 · 15 …) 처음 깨면 보너스'),
    ('Rift_First_Gems', 300, '다이아', '2차 균열', 'Rift.xlsx', '11-20 첫 돌파 보너스 다이아'),
    ('Rift_First_Shards', 900, '개', '2차 균열', 'Rift.xlsx', '11-20 첫 돌파 보너스 파편 (유물 10회 소환분)'),
    ('Relic_Pull_Cost', 100, '파편', '2차 유물', 'Rift.xlsx', '11-20 유물 1회 소환'),
    ('Relic_Pull10_Cost', 900, '파편', '2차 유물', 'Rift.xlsx', '11-20 유물 10회 소환'),
    ('Relic_Pity', 30, '회', '2차 유물', 'Rift.xlsx', '11-20 이 횟수 안에 전설이 안 나오면 전설 확정 (전설이 나오면 다시 셈)'),
    ('Relic_Rate_Rare', 60, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 희귀'),
    ('Relic_Rate_Epic', 30, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 영웅'),
    ('Relic_Rate_Legend', 10, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 전설'),
    ('Relic_Max_Refund', 50, '파편', '2차 유물', 'Rift.xlsx', '11-20 최대 레벨 유물을 또 뽑으면 돌려주는 파편'),
    ('Relic_Own_Atk', 2, '%/Lv', '2차 유물', 'Rift.xlsx', '11-20 보유 효과: 유물 레벨 1마다 공격력 + 이 % (장착 안 해도)'),
    ('Relic_Slot3_Lv', 5, '단계', '2차 유물', 'Rift.xlsx', '11-20 유물 3번째 칸 = 균열 이 단계를 깨면'),
    ('Relic_Slot4_Lv', 15, '단계', '2차 유물', 'Rift.xlsx', '11-20 유물 4번째 칸 = 균열 이 단계를 깨면'),
    ('AdRelic_Daily', 1, '회/일', '광고', 'Shop.xlsx', '11-20 광고 보고 유물 1회 소환 (상점 무료 탭 · 유물 창)'),
    ('Crystal_Time', 2, '초', '2차 유물', 'Rift.xlsx', '11-20 얼음 수정: 좀비가 나온 뒤 느려지는 시간'),
    ('Wave_Min_Gap', 1.5, '초', '2차 전투', 'Synergy.xlsx', '11-20 제압 사격 충격파는 이 초에 한 번까지 (리더 연사가 빠르면 너무 자주 터지지 않게 — 기획서 기대 피해 +15~25% 안)'),
    ('Dragon_Gap', 8, '초', '2차 유물', 'Rift.xlsx', '11-20 용의 심장: 화염구 간격'),
    ('Dragon_Radius', 2.2, '칸', '2차 유물', 'Rift.xlsx', '11-20 용의 심장: 화염구 폭발 범위'),
]

UNLOCK = [   # 표 칸 순서 그대로
    ['synergy', '분대 탄종 시너지', '총알 창 장착 카드 아래 [시너지]', 'Stage', 35, '8-1', 35, 'Stage 8-1 에서 열립니다', '분대 시너지가 열렸습니다!'],
    ['codex', '좀비 도감 · 전술 연구소', '컬렉션 [도감] 탭', 'Stage', 70, '15-1', 70, 'Stage 15-1 에서 열립니다', '좀비 도감 · 전술 연구소가 열렸습니다!'],
    ['rift', '차원 균열 · 유물 (2부)', '던전 [차원 균열] 탭 · 총알 [유물] 탭', 'Stage', 145, '30-1', 145, 'Stage 30-1 에서 열립니다', '차원 균열이 열렸습니다! (2부 개방)'],
]
# 판타지 좀비 12종: 60~148 → 31~86 (5챕터 간격)
FANTASY = ['skeleton', 'dog', 'vampire', 'werewolf', 'spider', 'mimic', 'golem', 'centaur', 'yetiz', 'cyclops', 'kraken', 'eyeball']
SPEECH = [   # (Id, Trigger, Reply_To, Who, Weight, Text, Note)
    ('rift_open_1', 'RiftOpen', '', 'Leader', 1, '차원문이 열렸다! 2부 시작이야!', '11-20 2차 업데이트 30-1 차원 균열 열림'),
    ('rift_open_2', 'RiftOpen', '', 'Leader', 1, '저 너머에서 처음 보는 좀비들이 와!', '11-20 2차 업데이트 30-1 차원 균열 열림'),
]


def head(ws, cols):
    ws.append(cols)
    for c in ws[1]: c.font = Font(bold=True); c.fill = FILL


def lin(a, b, lv, mx): return a + (b - a) * (lv - 1) / max(1, mx - 1)


def synergy_xlsx():
    wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Bullet_Synergy'
    head(ws, ['Id', 'Name', 'Desc', 'Rule_Type', 'Types', 'Priority', 'Effect_Key', 'Value1', 'Value2', 'Note'])
    for r in SYNERGY: ws.append(list(r) + [RULE_NOTE])
    for c, w in zip('ABCDEFGHIJ', (14, 14, 46, 10, 22, 9, 11, 8, 8, 60)): ws.column_dimensions[c].width = w
    wb.save(os.path.join(T, 'Synergy.xlsx')); print('Synergy.xlsx', len(SYNERGY))


def codex_xlsx():
    wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Zombie_Codex'
    head(ws, ['Role_Type', 'Tier', 'Kill_Target', 'Reward_Gems', 'Reward_RP', 'Note'])
    for r in CODEX: ws.append(list(r) + ['Role_Type: Boss = Zombie_Master Role 보스전용 · 나머지 Normal / 좀비 종류마다 따로 셈 (스테이지 · 던전 어디서 잡아도)'])
    wr = wb.create_sheet('Research_Tree')
    head(wr, ['Id', 'Branch', 'Name', 'Desc', 'Max_Lv', 'Cost_Base', 'Cost_Max', 'Total_Cost', 'Val_Base', 'Val_Per_Lv', 'Val2_Base', 'Val2_Per_Lv', 'Val_Max', 'Icon', 'Note'])
    tot_all = 0
    for (i, br, nm, ds, mx, cb, cm, vb, vp, v2b, v2p) in RESEARCH:
        tot = sum(round(lin(cb, cm, lv, mx)) for lv in range(1, mx + 1)); tot_all += tot
        wr.append([i, br, nm, ds, mx, cb, cm, tot, vb, vp, v2b, v2p, round(vb + vp * (mx - 1), 2), i,
                   'Lv 비용 = Cost_Base → Cost_Max 를 레벨에 따라 고르게(반올림) · 효과 = Val_Base + Val_Per_Lv x (Lv-1) · Desc 의 {0} = 효과 · {1} = Val2'])
    for c, w in zip('ABCDEFGHIJKLMNO', (14, 7, 12, 50, 7, 9, 9, 10, 8, 10, 9, 11, 8, 14, 60)): wr.column_dimensions[c].width = w
    wb.save(os.path.join(T, 'Codex.xlsx'))
    rp = sum(r[4] for r in CODEX if r[0] == 'Normal')
    print('Codex.xlsx 연구 전부 RP', tot_all, '· 좀비 한 종류 RP', rp)


def rift_xlsx():
    wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Rift_Affix'
    head(ws, ['Id', 'Name', 'Desc', 'Val1', 'Val2', 'Good_For', 'Note'])
    for r in AFFIX: ws.append(list(r) + ['매일 하나 (기기 날짜 yyyyMMdd 로 정함 · 서버 없음)'])
    wz = wb.create_sheet('Rift_Zombies')
    head(wz, ['Id', 'Wave', 'Weight', 'Note'])
    for r in RIFT_Z: wz.append(list(r) + ['Wave: Normal = 웨이브 1 잡졸 · Elite = 웨이브 2 · Boss = 웨이브 3 (단계마다 차례로)'])
    wm = wb.create_sheet('Relic_Master')
    head(wm, ['Id', 'Grade', 'Name', 'Desc', 'Weight', 'Effect_Key', 'Val_Lv1', 'Val_Lv10', 'Val2_Lv1', 'Val2_Lv10', 'Icon', 'Note'])
    for r in RELICS: wm.append(list(r) + [r[0], 'Grade: Rare 희귀 · Epic 영웅 · Legend 전설 (확률 = Config Relic_Rate_*) · Weight = 같은 등급 안 비중 · 효과는 Lv1 → Lv10 고르게'])
    for c, w in zip('ABCDEFGHIJKL', (14, 8, 14, 52, 7, 10, 8, 8, 8, 9, 14, 60)): wm.column_dimensions[c].width = w
    wl = wb.create_sheet('Relic_Level')
    head(wl, ['Lv', 'Need_Pieces', 'Cum_Pieces'])
    cum = 0
    wl.append([1, 0, 0])
    for lv, n in enumerate(RELIC_NEED, 2): cum += n; wl.append([lv, n, cum])
    wb.save(os.path.join(T, 'Rift.xlsx')); print('Rift.xlsx 유물', len(RELICS), '· 만렙 조각', cum)


def config():
    p = os.path.join(T, 'Config.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb['Global_Config']
    have = {ws.cell(r, 1).value: r for r in range(2, ws.max_row + 1)}
    for row in CONFIG:
        if row[0] not in have: ws.append(list(row)); continue
        r = have[row[0]]
        for c, v in enumerate(row, 1):
            if ws.cell(r, c).value != v: ws.cell(r, c).value = v
    wb.save(p); print('Config', len(CONFIG), '줄')


def unlock():
    p = os.path.join(T, 'Unlock.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb.active
    rows = {ws.cell(r, 1).value: r for r in range(2, ws.max_row + 1)}
    for u in UNLOCK:
        if u[0] in rows:
            for c, v in enumerate(u, 1): ws.cell(rows[u[0]], c).value = v
        else: ws.append(u)
    wb.save(p); print('Unlock + synergy · codex · rift')


def zombie():
    p = os.path.join(T, 'Zombie.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb['Zombie_Master']
    hd = [c.value for c in ws[1]]; ci = hd.index('MinChapter') + 1
    rows = {ws.cell(r, 1).value: r for r in range(2, ws.max_row + 1)}
    for k, zid in enumerate(FANTASY):
        ws.cell(rows[zid], ci).value = 31 + k * 5
    wb.save(p); print('Zombie 판타지 12종 MinChapter 31~86')


def speech():
    p = os.path.join(T, 'Speech.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb['Speech_Lines']
    rows = {ws.cell(r, 1).value: r for r in range(2, ws.max_row + 1)}
    for s in SPEECH:
        if s[0] in rows:
            for c, v in enumerate(s, 1): ws.cell(rows[s[0]], c).value = v
        else: ws.append(list(s))
    wb.save(p); print('Speech + RiftOpen', len(SPEECH))


def shop():
    p = os.path.join(T, 'Shop.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb['Shop_Products']
    rows = {ws.cell(r, 2).value: r for r in range(2, ws.max_row + 1)}
    fb = rows.get('free_bullets_ad')
    tab, tabn = (ws.cell(fb, 11).value, ws.cell(fb, 12).value) if fb else (3, '무료')
    R = [7, 'free_relic_ad', 'Ad_Relic', '무료 유물 소환', '광고 1편 · 유물 1회 소환 · 하루 1번 (차원 균열이 열리면)', 'Ad', '광고', 0,
         'Relic x1 (Global_Config AdRelic_Daily)', '11-20 2차 업데이트', tab, tabn]
    if 'free_relic_ad' in rows:
        for c, v in enumerate(R, 1): ws.cell(rows['free_relic_ad'], c).value = v
    else: ws.append(R)
    wb.save(p); print('Shop + free_relic_ad (탭', tab, ')')


if __name__ == '__main__':
    synergy_xlsx(); codex_xlsx(); rift_xlsx(); config(); unlock(); zombie(); speech(); shop()

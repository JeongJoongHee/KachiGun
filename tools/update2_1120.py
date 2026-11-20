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
 5) Table/Notes.xlsx Patch_Notes : 업데이트 내용 (설정 › [업데이트 내용]) — 11-20 본진 시스템.docx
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
SYNERGY = [   # 11-20 밸런스(밸런스_검증.html 의견 "단발 치명타 피해 · 산탄 넉백 · 속사 공속 · 관통 +n · 레이저 보스 · 미사일 일반 · 화력 지원 공격력 · 약점 포착 치명 확률 · 제압 사격 확률 감속 · 전술 골드 — 각 DPS +20% 쯤")
    ('syn_single3', '정밀 사격', '치명타 피해 +{0}% · 치명타 확률 +{1}%', 'Same', 'single', 100, 'CritDmg', 100, 13),
    ('syn_shotgun3', '근접 제압', '넉백 x{0} · 산탄 피해 +{1}%', 'Same', 'shotgun', 100, 'Knock', 1.5, 20),
    ('syn_fast3', '탄막 폭주', '공격속도 +{0}% (상한을 넘으면 공격력으로)', 'Same', 'fast', 100, 'Speed', 20, 0),
    ('syn_pierce3', '관통 일섬', '관통 +{0} · 관통탄 피해 +{1}%', 'Same', 'pierce', 100, 'Pierce', 2, 20),
    ('syn_laser3', '프리즘 과부하', '보스 피해 +{0}% · 레이저 굵기 x{1}', 'Same', 'laser', 100, 'LaserBoss', 20, 1.2),
    ('syn_missile3', '융단 폭격', '일반 몬스터 피해 +{0}%', 'Same', 'missile', 100, 'NormalDmg', 20, 0),
    ('syn_heavy', '화력 지원', '공격력 +{0}%', 'Has', 'missile|laser', 80, 'Atk', 20, 0),
    ('syn_hunter', '약점 포착', '치명타 확률 +{0}%', 'Set', 'single|pierce|laser', 70, 'Crit', 40, 0),
    ('syn_suppress', '제압 사격', '명중할 때 {0}% 확률로 감속 (감속된 적이 받는 피해 +{1}%)', 'Set', 'shotgun|fast|pierce', 70, 'Slow', 10, 20),
    ('syn_tactical', '전술 분대', '골드 +{0}%', 'Distinct', '', 10, 'Gold', 20, 0),
]
RULE_NOTE = 'Rule_Type: Same = 세 칸 모두 Types 한 종류 · Has = Types 가 모두 들어 있음(나머지 칸은 아무거나) · Set = 세 칸이 정확히 Types 세 종류 · Distinct = 세 칸이 서로 다른 종류 / 장착 3칸이 다 차야 하고, 맞는 것 중 Priority 가 가장 큰 하나만 · 11-20 2차: 세 칸 모두 SSS 등급 이상이어야 (Config Synergy_Min_Grade)'

# ---------------------------------------------------------------- 도감 · 연구소
CODEX = [   # (Role_Type, Tier, Kill_Target, Reward_Gems, Reward_RP)
    # 11-20 2차 수정 "연구 모두 완성 300일": 연구 전부 ≈ 도감 RP 의 97% · 처치 목표를 약 4.8배로 (update2_balance.py --tune-res → 반올림)
    ('Normal', 1, 50, 30, 1), ('Normal', 2, 250, 50, 1), ('Normal', 3, 1000, 80, 2), ('Normal', 4, 5000, 120, 2), ('Normal', 5, 25000, 200, 4),
    ('Boss', 1, 5, 30, 1), ('Boss', 2, 15, 50, 1), ('Boss', 3, 50, 80, 2), ('Boss', 4, 120, 120, 2), ('Boss', 5, 240, 200, 4),
]
# (Id, Branch, 이름, 설명({0}{1}), Max_Lv, Cost_Base, Cost_Max, Val_Base, Val_Per_Lv, Val2_Base, Val2_Per_Lv, Short) — Short = 11-20 수정_01 연구소 줄 · 위 합계 상자의 짧은 글
RESEARCH = [   # 11-20 밸런스(검증 의견 "보스전 실질 DPS 를 10% 정도로 모두"): 최대 = 치명타 20% · 치명 피해 +60%(덤 확률 10%) · 처형 25% 이하 +60% · 번개 10% (맞은 적 + 6마리) · 빙결 5% (+12%) · 폭발 20% 15% · 보물 150/100 · 방치 4시간/20%p
    ('res_crit_rate', '화력', '치명타 훈련', '명중할 때 {0}% 확률로 치명타', 10, 3, 9, 2, 2, 0, 0, '치명타 확률 +{0}%'),
    ('res_crit_dmg', '화력', '치명타 증폭', '치명타 피해 +{0}% (기본 150%) · 치명타 확률 +{1}%', 10, 3, 9, 6, 6, 1, 1, '치명 피해 +{0}% · 치명타 +{1}%'),
    ('res_exec', '화력', '보스 처형', '보스 체력 25% 이하일 때 피해 +{0}%', 10, 3, 9, 6, 6, 0, 0, '보스 처형 +{0}%'),
    ('res_chain', '특수', '연쇄 번개', '명중할 때 {0}% 확률로 번개 (맞은 적 + 주변 6마리 · 공격력 100%)', 10, 3, 9, 1, 1, 0, 0, '연쇄 번개 {0}%'),
    ('res_frost', '특수', '빙결 탄두', '명중할 때 {0}% 확률로 빙결 (1.5초 느려짐 · 빙결된 적은 피해 +12%)', 10, 3, 9, 0.5, 0.5, 0, 0, '빙결 {0}%'),
    ('res_corpse', '특수', '연쇄 폭발', '처치할 때 {0}% 확률로 주변에 폭발 (그 좀비 최대 체력의 15%)', 10, 3, 9, 2, 2, 0, 0, '연쇄 폭발 {0}%'),
    ('res_treasure', '지원', '보물 추적', '돈가방 좀비 출현 +{0}% · 돈가방 골드 +{1}%', 10, 2, 7, 15, 15, 10, 10, '돈가방 +{0}% · 골드 +{1}%'),
    ('res_offline', '지원', '보급 최적화', '방치 최대 시간 +{0}시간 · 방치 효율 +{1}%p', 10, 2, 7, 0.4, 0.4, 2, 2, '방치 +{0}시간 · +{1}%p'),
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
# (Id, Grade, 이름, 설명({0}{1}{2}), Weight, Effect_Key, Val_Lv1, Val_Lv10, Val2_Lv1, Val2_Lv10, Val3_Lv1, Val3_Lv10)
RELICS = [   # 11-20 밸런스(검증 의견): 12종 새 효과 — 가벼운 부츠 → 단단한 방패(본진) · 무한의 탄창 → 무한의 카피바라(환영 카피)
    ('rel_hourglass', 'Rare', '황금 모래시계', '보스전 · 던전 제한 시간 +{0}초', 1, 'Time', 3, 8, 0, 0, 0, 0),
    ('rel_pouch', 'Rare', '도적의 주머니', '골드 획득량 +{0}% (스테이지 · 방치 · 미션)', 1, 'Pouch', 10, 40, 0, 0, 0, 0),
    ('rel_fang', 'Rare', '날카로운 송곳니', '치명타 피해 +{0}% · 치명타 확률 +{1}%', 1, 'Fang', 20, 80, 3, 8, 0, 0),
    ('rel_shield', 'Rare', '단단한 방패', '본진 체력 +{0}%', 1, 'Shield', 20, 80, 0, 0, 0, 0),
    ('rel_keg', 'Epic', '화약통 인형', '일반 몬스터 피해 +{0}%', 1, 'Keg', 10, 100, 0, 0, 0, 0),   # 11-20 본진_밸런스 의견: 최대 100%
    ('rel_horn', 'Epic', '광전사의 뿔', '보스 몬스터 피해 +{0}%', 1, 'Horn', 10, 100, 0, 0, 0, 0),
    ('rel_crystal', 'Epic', '얼음 수정', '본진을 때린 좀비를 {0}% 확률로 3초 동안 공격 속도 -{1}%', 1, 'Crystal', 20, 60, 50, 50, 0, 0),
    ('rel_clover', 'Epic', '행운의 클로버', '합성할 때 {0}% 확률로 D 등급 총알 하나 더', 1, 'Clover', 5, 20, 0, 0, 0, 0),
    ('rel_dragon', 'Legend', '용의 심장', '10초마다 하늘에서 화염구 (분대 초당 피해 x{0}% 범위 피해)', 1, 'Dragon', 250, 500, 0, 0, 0, 0),
    ('rel_clock', 'Legend', '차원 시계', '용의 심장 화염구를 {0}% 확률로 한 번 더', 1, 'Clock', 20, 60, 0, 0, 0, 0),
    ('rel_crown', 'Legend', '카피바라 왕관', '공격력 · 공격속도 +{0}% · 치명타 확률 +{1}% · 치명타 피해 +{2}%', 1, 'Crown', 15, 50, 3, 10, 60, 200),   # 의견: 공속 50% · 치명 10% · 치명 피해 200%
    ('rel_phantom', 'Legend', '무한의 카피바라', '15초마다 환영 카피가 5초 동안 지원 사격 (리더 피해의 {0}%)', 1, 'Phantom', 200, 600, 0, 0, 0, 0),   # 의견: 600%
]
RELIC_NEED = [1, 2, 3, 5, 8, 12, 16, 22, 30]   # Lv2 ~ Lv10 (Lv1 = 처음 얻음)

CONFIG = [   # (키, 값, 단위, 분류, 표, 설명)
    ('Crit_Base_Mul', 150, '%', '2차 전투', 'Codex.xlsx', '11-20 치명타 기본 피해 (연구 치명타 증폭 · 시너지가 더함)'),
    ('Proc_Cooldown', 0.08, '초', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개 · 연쇄 폭발 한 번 터진 뒤 다음까지 (우르르 구간에서 한꺼번에 터지지 않게)'),
    ('Chain_Targets', 6, '마리', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개: 맞은 적 + 옮겨 가는 좀비 수 (밸런스 10 → 6)'),
    ('Chain_Mul', 1, '배', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개 피해 = 맞은 총알 피해 x 이 값 (보스 혼자여도 맞은 적은 꼭 맞음)'),
    ('Chain_Radius', 3.2, '칸', '2차 전투', 'Codex.xlsx', '11-20 연쇄 번개가 닿는 거리'),
    ('Frost_Time', 1.5, '초', '2차 전투', 'Codex.xlsx', '11-20 빙결 시간'),
    ('Frost_Slow', 40, '%', '2차 전투', 'Codex.xlsx', '11-20 빙결 이동 속도 감소 (일반)'),
    ('Frost_Boss_Slow', 15, '%', '2차 전투', 'Codex.xlsx', '11-20 빙결 이동 속도 감소 (보스)'),
    ('Exec_Hp', 25, '%', '2차 전투', 'Codex.xlsx', '11-20 보스 처형: 보스 체력이 이 % 이하일 때 (밸런스 20 → 25)'),
    ('Corpse_Hp_Pct', 15, '%', '2차 전투', 'Codex.xlsx', '11-20 연쇄 폭발 피해 = 죽은 좀비 최대 체력 x 이 % (밸런스 10 → 15)'),
    ('Corpse_Radius', 1.6, '칸', '2차 전투', 'Codex.xlsx', '11-20 연쇄 폭발 범위'),
    ('Research_Reset_Gems', 100, '다이아', '2차 연구소', 'Codex.xlsx', '11-20 연구 초기화 (하루 1번 무료, 그 뒤 이 다이아)'),
    ('Rift_Tickets', 2, '회/일', '2차 균열', 'Rift.xlsx', '11-20 차원 균열 하루 무료 입장'),
    ('Rift_Ad_Daily', 3, '회/일', '2차 균열', 'Rift.xlsx', '11-20 무료를 다 쓴 뒤 광고 보고 더 들어갈 수 있는 수'),
    ('Rift_Time', 60, '초', '2차 균열', 'Rift.xlsx', '11-20 제한 시간'),
    ('Rift_Ch_Base', 33, '챕터', '2차 균열', 'Rift.xlsx', '11-20 균열 Lv.N 체력 = 챕터 (이 값 + Rift_Ch_Step x N) 첫 스테이지 — Lv.1 = 챕터 35 (의견: 균열 35-1 오픈 · 2차 수정 때는 43 = 45챕터)'),
    ('Rift_Ch_Step', 2, '챕터', '2차 균열', 'Rift.xlsx', '11-20 균열 한 단계마다 오르는 챕터'),
    ('Rift_W1', 20, '마리', '2차 균열', 'Rift.xlsx', '11-20 웨이브 1 잡졸 수'),
    ('Rift_W2', 5, '마리', '2차 균열', 'Rift.xlsx', '11-20 웨이브 2 엘리트 수'),
    ('Rift_Hp_Mul', 0.32, '배', '2차 균열', 'Rift.xlsx', '11-20 잡졸 체력 = 그 스테이지 좀비 체력 x 이 값 (35-1 도착 화력으로 Lv.1 을 겨우 깨는 정도 — 시뮬 광고 1.04배 · 무광고 1.2배)'),
    ('Rift_Elite_Hp', 2, '배', '2차 균열', 'Rift.xlsx', '11-20 엘리트 체력 = 잡졸 체력 x 이 값 (밸런스 4 → 2)'),
    ('Rift_Elite_Scale', 1.25, '배', '2차 균열', 'Rift.xlsx', '11-20 엘리트 크기'),
    ('Rift_Boss_Hp_Mul', 0.75, '배', '2차 균열', 'Rift.xlsx', '11-20 균열 보스 체력 = 친구 던전 보스와 같은 식 x 이 값 (밸런스 1 → 0.75)'),
    ('Rift_Wave_Gap', 0.8, '초', '2차 균열', 'Rift.xlsx', '11-20 웨이브를 다 잡은 뒤 다음 웨이브까지'),
    ('Rift_Shards', 60, '개', '2차 균열', 'Rift.xlsx', '11-20 이기면 균열의 파편 (Lv.1)'),
    ('Rift_Shards_Add', 10, '개', '2차 균열', 'Rift.xlsx', '11-20 단계마다 더 주는 파편'),
    ('Rift_First_Step', 5, '단계', '2차 균열', 'Rift.xlsx', '11-20 이 단계마다(5 · 10 · 15 …) 처음 깨면 보너스'),
    ('Rift_First_Gems', 300, '다이아', '2차 균열', 'Rift.xlsx', '11-20 첫 돌파 보너스 다이아'),
    ('Rift_First_Shards', 900, '개', '2차 균열', 'Rift.xlsx', '11-20 첫 돌파 보너스 파편 (유물 10회 소환분)'),
    ('Relic_Pull_Cost', 100, '파편', '2차 유물', 'Rift.xlsx', '11-20 유물 1회 소환'),
    ('Relic_Pull10_Cost', 900, '파편', '2차 유물', 'Rift.xlsx', '11-20 유물 10회 소환'),
    ('Relic_Pity', 50, '회', '2차 유물', 'Rift.xlsx', '11-20 이 횟수 안에 전설이 안 나오면 전설 확정 (전설이 나오면 다시 셈) · 밸런스 의견 100 → 50'),
    ('Relic_Rate_Rare', 79, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 희귀 (밸런스 80 → 79)'),
    ('Relic_Rate_Epic', 19, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 영웅'),
    ('Relic_Rate_Legend', 2, '%', '2차 유물', 'Rift.xlsx', '11-20 소환 확률 전설 (밸런스 의견 1 → 2)'),
    ('Relic_Max_Refund', 50, '파편', '2차 유물', 'Rift.xlsx', '11-20 최대 레벨 유물을 또 뽑으면 돌려주는 파편'),
    ('Relic_Own_Atk', 12.7, '%/Lv', '2차 유물', 'Rift.xlsx', '11-20 보유 효과: 유물 레벨 1마다 공격력 + 이 % (장착 안 해도) · 본진_밸런스 의견 "보급품의 70%" — 12종 만렙 120Lv x 12.7 = +1,524% ≈ 보급품 공격 합 2,182% x 0.7'),
    ('Relic_Slot3_Lv', 5, '단계', '2차 유물', 'Rift.xlsx', '11-20 유물 3번째 칸 = 균열 이 단계를 깨면'),
    ('Relic_Slot4_Lv', 15, '단계', '2차 유물', 'Rift.xlsx', '11-20 유물 4번째 칸 = 균열 이 단계를 깨면'),
    ('AdShards_Daily', 3, '회/일', '광고', 'Shop.xlsx', '11-20 2차 수정: 무료 유물 → 광고 보고 균열의 파편 (상점 무료 탭 · 유물 창) 하루 횟수'),
    ('AdShards_Amount', 40, '개', '광고', 'Shop.xlsx', '11-20 2차 수정: 광고 1번에 받는 균열의 파편'),
    ('Synergy_Min_Grade', 6, '등급', '2차 전투', 'Synergy.xlsx', '11-20 2차 수정: 장착 3칸이 모두 이 등급 이상이어야 시너지 (6 = SSS · 0 = 등급 상관없음)'),
    ('Frost_Dmg_Bonus', 12, '%', '2차 전투', 'Codex.xlsx', '11-20 빙결 탄두로 빙결된 적이 받는 피해 + (밸런스 10 → 12 · 연구 설명 글의 12% 와 같이)'),
    ('Research_Slots_Free', 1, '칸', '2차 연구소', 'Codex.xlsx', '11-20 2차 수정: 연구는 장착한 것만 효과 · 처음 열린 칸 (나머지 4칸 = 상점 패키지 research_slot_2~5)'),
    ('Sss_Bullet_Limit', 3, '회', '결제', 'Shop.xlsx', '11-20 2차 수정: SSS 등급 랜덤 총알 상품 계정당 최대 구매 수'),
    ('Crystal_Time', 3, '초', '2차 유물', 'Rift.xlsx', '11-20 얼음 수정: 본진을 때린 좀비의 공격 속도가 느려지는 시간'),
    ('Dragon_Gap', 10, '초', '2차 유물', 'Rift.xlsx', '11-20 용의 심장: 하늘에서 화염구가 떨어지는 간격'),
    ('Dragon_Radius', 2.2, '칸', '2차 유물', 'Rift.xlsx', '11-20 용의 심장: 화염구 폭발 범위'),
    ('Rift_Titan_Hp', 1.5, '배', '2차 균열', 'Rift.xlsx', '11-20 밸런스: 거신 균열 보스 체력 x 이 값 (웨이브 1~2 가 없어 너무 쉬웠음)'),
    ('Dragon_Again', 0.6, '초', '2차 유물', 'Rift.xlsx', '11-20 차원 시계: 화염구 한 번 더 = 이 초 뒤'),
    ('Phantom_Gap', 15, '초', '2차 유물', 'Rift.xlsx', '11-20 무한의 카피바라: 환영 카피가 나오는 간격'),
    ('Phantom_Time', 5, '초', '2차 유물', 'Rift.xlsx', '11-20 무한의 카피바라: 환영 카피가 쏘는 시간'),
    ('Phantom_X', -0.7, '칸', '2차 유물', 'Rift.xlsx', '11-20 환영 카피 자리 = 리더 + (X, Y)'),
    ('Phantom_Y', 0.85, '칸', '2차 유물', 'Rift.xlsx', '11-20 환영 카피 자리 = 리더 + (X, Y)'),
    ('Syn_Slow_Pct', 40, '%', '2차 전투', 'Synergy.xlsx', '11-20 제압 사격 감속: 이동 속도 - 이 %'),
    ('Syn_Slow_Time', 2, '초', '2차 전투', 'Synergy.xlsx', '11-20 제압 사격 감속 시간'),
    ('Stage_Hold', 1, '0/1', '연출', 'Config.xlsx', '11-20 본진_밸런스 의견: 1 = 스테이지에서 좀비를 만나면 "좀비다! 잠시 멈춰!" 하고 그 스테이지가 끝날 때까지 서서 싸움 · 0 = 예전(앞이 비면 다시 걸어감)'),
    ('Stage_Walk_Time', 1.8, '초', '연출', 'Config.xlsx', '11-20 본진_밸런스 의견 "전진 연출을 살리게 스테이지 이동에 약간의 텀": 스테이지를 깨면 이 초 동안 앞으로 걸어감 (그동안 좀비 안 나옴, 보스 뒤 이동 연출은 Travel_Time)'),
    ('Base_On', 1, '0/1', '본진', 'Config.xlsx', '11-20 본진 시스템.docx: 1 = 분대 앞 덩굴 울타리 · 좀비가 때리면 본진 체력이 줄고 0 이면 스테이지 실패 (마지막으로 깬 스테이지로) · 0 = 예전'),
    ('Base_Hp', 100, '체력', '본진', 'Config.xlsx', '11-20 본진 체력 (단단한 방패 유물 + %)'),
    ('Base_Hit_Dmg', 1, '체력', '본진', 'Config.xlsx', '11-20 좀비 한 대 = 이 값 x 그 좀비 체력 배율(HpMul, 최소 0.5) · 보스는 안 때림'),
    ('Base_Hit_Gap', 1.0, '초', '본진', 'Config.xlsx', '11-20 좀비가 울타리를 때리는 간격 (조금씩 흔들림)'),
    ('Base_Gap', 2.9, '칸', '본진', 'Config.xlsx', '11-20 울타리 자리 = 맨 앞 카피바라 + 이 칸 (1.0 → 2.1 → 4.2 → 의견 "지금의 0.7" 2.9)'),
    ('Base_Wheel', 1.3, '칸', '본진', 'Config.xlsx', '11-20 울타리 위 · 아래 끝 바퀴 지름 (0 = 바퀴 없음) — 의견 "울타리 양쪽을 다 감싸게 크게" 0.62 → 1.3 · 걸어가면 굴러감'),
    ('Base_Reach', 1.2, '칸', '본진', 'Config.xlsx', '11-20 울타리에서 이 칸 안에 멈춘 좀비만 때림'),
    ('Base_Regen_Delay', 3, '초', '본진', 'Config.xlsx', '11-20 이 초 동안 안 맞으면 체력이 차오름'),
    ('Base_Regen_Pct', 2, '%/초', '본진', 'Config.xlsx', '11-20 차오르는 빠르기 (최대 체력의 %)'),
    ('Base_Seg_Step', 0.62, '칸', '본진', 'Config.xlsx', '11-20 울타리 그림을 세로로 쌓는 간격'),
]

UNLOCK = [   # 표 칸 순서 그대로 · 11-20 2차 수정: 15-1 · 25-1 · 45-1
    ['synergy', '분대 탄종 시너지', '총알 창 [시너지] 탭 · 장착 카드 아래 띠', 'Stage', 70, '15-1', 70, 'Stage 15-1 에서 열립니다', '분대 시너지가 열렸습니다!'],
    ['codex', '좀비 도감 · 전술 연구소', '컬렉션 [도감] 탭', 'Stage', 120, '25-1', 120, 'Stage 25-1 에서 열립니다', '좀비 도감 · 전술 연구소가 열렸습니다!'],
    ['rift', '차원 균열 (2부)', '던전 [차원 균열] 탭 (11-20 의견 "유물과 같이 35-1")', 'Stage', 170, '35-1', 170, 'Stage 35-1 에서 열립니다', '차원 균열이 열렸습니다! (2부 개방)'],
    ['relic', '유물', '총알 [유물] 탭 · 광고 파편 (11-20 수정_01 "유물은 스테이지 35 부터")', 'Stage', 170, '35-1', 170, 'Stage 35-1 에서 열립니다', '유물이 열렸습니다! (총알 [유물] 탭)'],
]
# 판타지 좀비 12종: 60~148 → 45~100 (5챕터 간격, 2차 수정)
FANTASY = ['skeleton', 'dog', 'vampire', 'werewolf', 'spider', 'mimic', 'golem', 'centaur', 'yetiz', 'cyclops', 'kraken', 'eyeball']
SPEECH = [   # (Id, Trigger, Reply_To, Who, Weight, Text, Note)
    ('rift_open_1', 'RiftOpen', '', 'Leader', 1, '차원문이 열렸다! 2부 시작이야!', '11-20 2차 업데이트 30-1 차원 균열 열림'),
    ('rift_open_2', 'RiftOpen', '', 'Leader', 1, '저 너머에서 처음 보는 좀비들이 와!', '11-20 2차 업데이트 30-1 차원 균열 열림'),
    ('halt_1', 'Halt', '', 'Leader', 3, '좀비다! 잠시 멈춰!', '11-20 본진_밸런스 의견: 스테이지에서 좀비를 만나 멈출 때'),
    ('halt_2', 'Halt', '', 'Leader', 1, '멈춰! 여기서 막자!', '11-20 본진_밸런스 의견: 스테이지에서 좀비를 만나 멈출 때'),
    ('halt_3', 'Halt', '', 'Leader', 1, '좀비 떼 발견! 다들 멈춰!', '11-20 본진_밸런스 의견: 스테이지에서 좀비를 만나 멈출 때'),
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


RES_COST_MUL = 1.27   # 연구 비용 배율 — update2_balance.py --tune-res 가 찾은 값 (광고 다 봄 · 연구 전부 300일)


def codex_xlsx():
    wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Zombie_Codex'
    head(ws, ['Role_Type', 'Tier', 'Kill_Target', 'Reward_Gems', 'Reward_RP', 'Note'])
    for r in CODEX: ws.append(list(r) + ['Role_Type: Boss = Zombie_Master Role 보스전용 · 나머지 Normal / 좀비 종류마다 따로 셈 (스테이지 · 던전 어디서 잡아도)'])
    wr = wb.create_sheet('Research_Tree')
    head(wr, ['Id', 'Branch', 'Name', 'Desc', 'Max_Lv', 'Cost_Base', 'Cost_Max', 'Total_Cost', 'Val_Base', 'Val_Per_Lv', 'Val2_Base', 'Val2_Per_Lv', 'Val_Max', 'Icon', 'Short', 'Note'])
    tot_all = 0
    for (i, br, nm, ds, mx, cb, cm, vb, vp, v2b, v2p, sh) in RESEARCH:
        cb, cm = round(cb * RES_COST_MUL, 2), round(cm * RES_COST_MUL, 2)
        tot = sum(round(lin(cb, cm, lv, mx)) for lv in range(1, mx + 1)); tot_all += tot
        wr.append([i, br, nm, ds, mx, cb, cm, tot, vb, vp, v2b, v2p, round(vb + vp * (mx - 1), 2), i, sh,
                   'Lv 비용 = Cost_Base → Cost_Max 를 레벨에 따라 고르게(반올림) · 효과 = Val_Base + Val_Per_Lv x (Lv-1) · Desc 의 {0} = 효과 · {1} = Val2'])
    for c, w in zip('ABCDEFGHIJKLMNOP', (14, 7, 12, 50, 7, 9, 9, 10, 8, 10, 9, 11, 8, 14, 26, 60)): wr.column_dimensions[c].width = w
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
    head(wm, ['Id', 'Grade', 'Name', 'Desc', 'Weight', 'Effect_Key', 'Val_Lv1', 'Val_Lv10', 'Val2_Lv1', 'Val2_Lv10', 'Val3_Lv1', 'Val3_Lv10', 'Icon', 'Note'])
    for r in RELICS: wm.append(list(r) + [r[0], 'Grade: Rare 희귀 · Epic 영웅 · Legend 전설 (확률 = Config Relic_Rate_*) · Weight = 같은 등급 안 비중 · 효과는 Lv1 → Lv10 고르게 · Desc {0}{1}{2} = Val · Val2 · Val3'])
    for c, w in zip('ABCDEFGHIJKLMN', (14, 8, 14, 52, 7, 10, 8, 8, 8, 9, 8, 9, 14, 60)): wm.column_dimensions[c].width = w
    wl = wb.create_sheet('Relic_Level')
    head(wl, ['Lv', 'Need_Pieces', 'Cum_Pieces'])
    cum = 0
    wl.append([1, 0, 0])
    for lv, n in enumerate(RELIC_NEED, 2): cum += n; wl.append([lv, n, cum])
    wb.save(os.path.join(T, 'Rift.xlsx')); print('Rift.xlsx 유물', len(RELICS), '· 만렙 조각', cum)


def config():
    p = os.path.join(T, 'Config.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb['Global_Config']
    for r in range(ws.max_row, 1, -1):   # 2차 수정에서 없어진 줄
        if ws.cell(r, 1).value in ('AdRelic_Daily', 'Wave_Min_Gap'): ws.delete_rows(r)   # 11-20 밸런스: 제압 사격 충격파 없어짐
    have = {ws.cell(r, 1).value: r for r in range(2, ws.max_row + 1)}
    for row in CONFIG:
        if row[0] not in have: ws.append(list(row)); continue
        r = have[row[0]]
        for c, v in enumerate(row, 1):
            if ws.cell(r, c).value != v: ws.cell(r, c).value = v
    wb.save(p); print('Config', len(CONFIG), '줄')


INTRO = {   # 11-20 의견 "새 컨텐츠가 열리면 카피바라 얼굴 + 말풍선으로 귀엽게 설명" — Unlock_Roadmap Intro_Text 칸 (없으면 안 띄움)
    'challenge': '도전 던전이 열렸어! 60초 안에 좀비를 몽땅 잡으면 다이아를 줄게~',
    'weapon': '총알을 뽑아 보자! 같은 등급 두 개를 겹치면 더 센 총알이 돼. 장착 카드에 끌어다 놔~',
    'skin': '코스튬이 열렸어! 모으기만 해도 능력치가 쑥쑥 오른다구~',
    'shop': '상점이 열렸어! 광고를 보면 무료 다이아도 받을 수 있어~',
    'mission': '미션이 생겼어! 좀비 잡고 강화하면 다이아를 줄게!',
    'buff': '광고 한 편이면 공격력이랑 골드가 2배! 바쁠 때 켜 둬~',
    'eco': '절전모드! 화면을 어둡게 하고 배터리를 아끼면서 계속 싸워 줄게~',
    'mine': '비밀던전이 열렸어! 모든 공격이 1 피해야. 반짝이는 광석을 깨서 다이아를 캐자!',
    'supply': '보급품을 모으면 분대가 영원히 강해져! 다이아로 하나씩 모아 봐~',
    'boss_raid': '보스 던전이 열렸어! 하루 티켓으로 센 보스를 잡고 다이아를 왕창 받자!',
    'friend': '친구 던전이 열렸어! 보스 3마리를 잡으면 카피친구 카드를 줘. 친구들이 도와줄 거야~',
    'synergy': '분대 시너지! SSS 등급 총알 3칸의 탄종 조합으로 특별한 힘이 생겨~',
    'codex': '좀비 도감이랑 전술 연구소가 열렸어! 좀비를 잡을수록 연구 포인트가 쌓여~',
    'relic': '유물이 열렸어! 균열의 파편으로 소환해서 장착하면 신기한 힘이 생겨~',
    'rift': '차원 균열이 열렸어! 매일 바뀌는 변이를 이겨 내고 파편을 모으자!',
}


def unlock_intro():
    p = os.path.join(T, 'Unlock.xlsx')
    wb = openpyxl.load_workbook(p); ws = wb.active
    hd = [c.value for c in ws[1]]
    if 'Intro_Text' not in hd:
        ws.cell(1, len(hd) + 1).value = 'Intro_Text'; ws.cell(1, len(hd) + 1).font = Font(bold=True); ws.cell(1, len(hd) + 1).fill = FILL
        hd.append('Intro_Text')
    ci = hd.index('Intro_Text') + 1
    for r in range(2, ws.max_row + 1):
        k = ws.cell(r, 1).value
        if k in INTRO: ws.cell(r, ci).value = INTRO[k]
    wb.save(p); print('Unlock Intro_Text', len(INTRO))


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
        ws.cell(rows[zid], ci).value = 45 + k * 5
    wb.save(p); print('Zombie 판타지 12종 MinChapter 45~100')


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
    for r in range(ws.max_row, 1, -1):          # 1차 판 무료 유물 줄은 지움 (무료 파편으로 바뀜)
        if ws.cell(r, 2).value == 'free_relic_ad': ws.delete_rows(r)
    rows = {ws.cell(r, 2).value: r for r in range(2, ws.max_row + 1)}
    fb = rows.get('free_bullets_ad')
    tab, tabn = (ws.cell(fb, 11).value, ws.cell(fb, 12).value) if fb else (3, '무료')
    pk = rows.get('auto_upgrade')
    ptab, ptabn = (ws.cell(pk, 11).value, ws.cell(pk, 12).value) if pk else (2, '패키지')
    NEW = [
        [7, 'free_shards_ad', 'Ad_Shards', '무료 균열의 파편', '광고 1편 · 균열의 파편 40개 · 하루 3번 (유물이 열리면)', 'Ad', '광고', 0,
         'Shards+40 (Global_Config AdShards_Daily · AdShards_Amount)', '11-20 2차 수정 (무료 유물 소환 → 파편)', tab, tabn],
        [12, 'research_slot_2', 'IAP_Research', '연구 슬롯 2번째', '전술 연구소 장착 칸 +1 (영구)', 'KRW', 2900, 0, 'ResSlot:2', '11-20 2차 수정 · 앞 칸을 산 뒤에만 보임', ptab, ptabn],
        [13, 'research_slot_3', 'IAP_Research', '연구 슬롯 3번째', '전술 연구소 장착 칸 +1 (영구)', 'KRW', 3900, 0, 'ResSlot:3', '11-20 2차 수정', ptab, ptabn],
        [14, 'research_slot_4', 'IAP_Research', '연구 슬롯 4번째', '전술 연구소 장착 칸 +1 (영구)', 'KRW', 4900, 0, 'ResSlot:4', '11-20 2차 수정', ptab, ptabn],
        [15, 'research_slot_5', 'IAP_Research', '연구 슬롯 5번째', '전술 연구소 장착 칸 +1 (영구)', 'KRW', 5900, 0, 'ResSlot:5', '11-20 2차 수정', ptab, ptabn],
        [16, 'sss_random_bullet', 'IAP_Bullet', 'SSS 등급 랜덤 총알', 'SSS 등급 총알 1개 (종류 랜덤) · 최대 3번', 'KRW', 2900, 0, 'BulletRand:6', '11-20 2차 수정 · 계정당 Sss_Bullet_Limit 번 · 11-20 밸런스 의견 1900 → 2900원', ptab, ptabn],
    ]
    for R in NEW:
        if R[1] in rows:
            for c, v in enumerate(R, 1): ws.cell(rows[R[1]], c).value = v
        else: ws.append(R)
    wb.save(p); print('Shop: 무료 파편 · 연구 슬롯 4 · SSS 랜덤 총알')

# ---------------------------------------------------------------- 업데이트 내용 (본진 시스템.docx: 설정 › [업데이트 내용])
NOTES = [   # (Version, Date, 글) — 위가 새 판 · 게임은 맨 위 판을 "안 본 업데이트"로 셈 · 글은 String 표로 영어가 붙음
    ('1.0.19', '2026-11', '본진 등장! 카피바라 앞 덩굴 울타리를 지키세요 — 무너지면 앞 스테이지로 물러나 다시 준비합니다'),
    ('1.0.19', '2026-11', '분대 시너지 (Stage 15-1): SSS 등급 총알 3칸의 탄종 조합으로 10가지 효과'),
    ('1.0.19', '2026-11', '좀비 도감 · 전술 연구소 (Stage 25-1): 좀비를 잡아 다이아와 연구 포인트를 모으세요'),
    ('1.0.19', '2026-11', '차원 균열 · 유물 12종 (Stage 35-1): 매일 바뀌는 변이 · 균열의 파편으로 유물 소환'),
    ('1.0.19', '2026-11', '새 전투 효과: 치명타 · 연쇄 번개 · 빙결 · 하늘에서 떨어지는 화염구 · 환영 카피'),
    ('1.0.19', '2026-11', 'SS 등급 이상 단발 · 산탄 · 속사 · 관통 · 레이저 총알 공격력 상향'),
    ('1.0.19', '2026-11', '상점: 연구 슬롯 · SSS 등급 랜덤 총알 · 무료 균열의 파편'),
    ('1.0.19', '2026-11', '던전 소탕: 모든 광고 제거 패키지 보유 시 비밀던전 · 보스 · 친구 던전을 바로 소탕할 수 있어요'),
    ('1.0.19', '2026-11', '보스 체력은 화면 아래 막대로 · 업데이트 내용은 설정에서 다시 볼 수 있어요'),
]


def notes():
    wb = openpyxl.Workbook(); ws = wb.active; ws.title = 'Patch_Notes'
    head(ws, ['Version', 'Date', 'Order', 'Text', 'Note'])
    for i, (v, d, t) in enumerate(NOTES, 1): ws.append([v, d, i, t, '위가 새 판 · 맨 위 판 = 안 본 업데이트(설정 톱니 빨간 점) · 글은 String 표로 영어'])
    for c, w in zip('ABCDE', (9, 10, 6, 80, 50)): ws.column_dimensions[c].width = w
    wb.save(os.path.join(T, 'Notes.xlsx')); print('Notes.xlsx', len(NOTES))


if __name__ == '__main__':
    synergy_xlsx(); codex_xlsx(); rift_xlsx(); config(); unlock(); unlock_intro(); zombie(); speech(); shop(); notes()

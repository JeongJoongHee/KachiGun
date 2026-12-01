# -*- coding: utf-8 -*-
"""4차 업데이트 (12-01) 생존의 던전 표 만들기 — 기획 = 업데이트/4차 업데이트/생존의_던전_기획서.md + 사용자 의견(기획서 HTML 의견 칸)
  → Kachi_Gun/Table/Survival.xlsx (Survival_Concept · Survival_Stage · Survival_Buff · Survival_Gimmick · Survival_Exp)
    · Unlock.xlsx(survival 1줄) · Config.xlsx(Surv_* 줄) → 바뀐 csv 만 다시 씀 · 영어(EN)는 strings_collect.py 가 여기서 읽음
사용자 결정: 6버튼 · 하루 무료 2 + 광고 1 · 레벨업 즉시 멈춤 3택1 · 광고 공격 x2 미적용 · 1-1 = Ch.30 → 10-5 = Ch.200 · 영구 능력치 합 = 보급품의 70%
사용: PYTHONUTF8=1 python tools/survival_1201.py → PYTHONUTF8=1 python tools/strings_collect.py (csv 잡음은 git checkout)
주의: Config 의 Surv_* 값은 이미 있으면 그대로 둠 (손으로 고친 값 지킴). --force-config 면 다시 씀.
"""
import csv, io, os, sys
import openpyxl
from openpyxl.styles import Font, PatternFill

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'Kachi_Gun', 'Table')
TABLES = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Tables')
EN = {}


def t(ko, en):
    """한국어 글자를 그대로 돌려주며 영어를 적어 둠"""
    EN[ko] = en
    return ko


# ------------------------------------------------------------------ 구역 10 (메인 컨셉)
# id, 이름, 영어, 속성, 영어, 기믹, 맵, 색, 일반, 중갑, 엘리트, 보스
CONCEPTS = [
    (1, '부식의 늪', 'Corroded Swamp', '맹독', 'Poison', 'poison', 'side_map_waste', '#B9E08A', 'basic|hat|farmer|patient|mummy', 'bucketw|hazmat', 'fat|reaper', 'ogre'),
    (2, '혹한의 빙원', 'Frozen Plain', '냉기', 'Frost', 'cold', 'side_map_dead', '#A9DDF5', 'ski|student|tube|sport', 'padding|yetiz', 'armor|reaper', 'yeti'),
    (3, '폭주의 도로', 'Runaway Road', '질풍', 'Gale', 'wind', 'side_map_pine', '#F0DFA0', 'delivery|sport|biker|dog', 'helmet|bucketw', 'chainsaw|reaper', 'captain'),
    (4, '강철 요새', 'Iron Fortress', '철갑', 'Steel', 'steel', 'side_map', '#C3CAD3', 'miner|bucketw|helmet|basic', 'armor|hazmat', 'shield|golem', 'gasgiant'),
    (5, '작열의 사막', 'Scorching Desert', '화염', 'Fire', 'fire', 'side_map_pine', '#F6BE86', 'mummy|cowboy|suit|drum', 'firefighter|camper', 'werewolf|armor', 'pharaoh'),
    (6, '혈액의 실험실', 'Blood Laboratory', '재생', 'Regen', 'regen', 'side_map', '#E59AA8', 'scientist|patient|vampire|suit', 'hazmat|padding', 'werewolf|fat', 'jason'),
    (7, '망령의 묘지', 'Wraith Graveyard', '암흑', 'Dark', 'dark', 'side_map_dead', '#B49BDD', 'ghost|skeleton|jiangshi|mummy', 'padding|armor', 'vampire|reaper', 'minotaur'),
    (8, '폭풍의 첨탑', 'Storm Spire', '전격', 'Shock', 'shock', 'side_map_waste', '#9DB7F2', 'eyeball|flag|helmet|biker', 'shield|golem', 'cyclops|centaur', 'wyvern'),
    (9, '군단의 둥지', 'Legion Nest', '군단', 'Legion', 'swarm', 'side_map', '#E8897E', 'spider|dog|basic|student', 'kraken|bucketw', 'centaur|chainsaw', 'dragon'),
    (10, '종말의 균열', 'Rift of the End', '혼돈', 'Chaos', 'chaos', 'side_map_dead', '#C77A86', 'skeleton|werewolf|spider|vampire|eyeball', 'golem|yetiz', 'cyclops|shield', 'dragon|minotaur'),
]
SUB_NAMES = {
    1: [('늪지 입구', 'Swamp Gate'), ('맹독 떼의 습격', 'Toxic Swarm'), ('방호복 경비대', 'Hazmat Guards'), ('산성 안개 지대', 'Acid Fog Zone'), ('늪의 군주', 'Lord of the Swamp')],
    2: [('얼어붙은 길', 'Frozen Trail'), ('눈보라 떼', 'Blizzard Swarm'), ('털가죽 중갑대', 'Furred Heavies'), ('백야의 한기', 'Polar Chill'), ('설원의 거인', 'Giant of the Snow')],
    3: [('무너진 고속도로', 'Broken Highway'), ('폭주족 행렬', 'Biker Parade'), ('전기톱 돌격대', 'Chainsaw Raiders'), ('광란의 교차로', 'Frenzy Junction'), ('닻 선장의 부두', "Anchor Captain's Pier")],
    4: [('녹슨 성문', 'Rusty Gate'), ('양철 행진', 'Tin March'), ('방패 밀집대', 'Shield Phalanx'), ('압착 공장', 'Crusher Factory'), ('방독면 거인', 'Gas Mask Giant')],
    5: [('뜨거운 모래언덕', 'Hot Dunes'), ('자폭 대행진', 'Bomber Rush'), ('불길 속의 정예', 'Elites in Flame'), ('모래폭풍 협곡', 'Sandstorm Canyon'), ('파라오의 왕좌', "Pharaoh's Throne")],
    6: [('피 묻은 복도', 'Bloody Hallway'), ('실험체 탈출', 'Subject Breakout'), ('변이 강화병', 'Mutant Troopers'), ('수혈 탱크실', 'Transfusion Room'), ('하키 가면의 밤', 'Night of the Mask')],
    7: [('안개 낀 묘역', 'Misty Graves'), ('깨어난 망령들', 'Risen Wraiths'), ('저주받은 기사', 'Cursed Knights'), ('영혼의 소용돌이', 'Soul Vortex'), ('미궁의 주인', 'Master of the Maze')],
    8: [('번개 계단', 'Lightning Stairs'), ('전류 폭주', 'Current Surge'), ('외눈 파수꾼', 'One-Eyed Wardens'), ('자기장 감옥', 'Magnetic Prison'), ('폭풍의 와이번', 'Storm Wyvern')],
    9: [('꿈틀대는 굴', 'Wriggling Den'), ('끝없는 파도', 'Endless Tide'), ('군단장들의 행차', "Commanders' March"), ('여왕의 산란실', 'Brood Chamber'), ('둥지의 용', 'Dragon of the Nest')],
    10: [('균열의 문턱', 'Threshold of the Rift'), ('뒤섞인 파도', 'Mixed Waves'), ('종말의 선봉', 'Vanguard of the End'), ('무너지는 세계', 'Collapsing World'), ('최후의 두 지배자', 'The Last Two Rulers')],
}
# 서브 5: 유형, 웨이브, 웨이브마다 마릿수, 중갑 비율, 엘리트 비율, 체력 배율, 공성 배율, 서브 기믹
SUBS = [
    ('전초전', 'Outpost', 4, 78, 0.16, 0.030, 1.00, 1.0, ''),
    ('파도 방어', 'Wave Defense', 5, 88, 0.12, 0.015, 0.80, 0.8, ''),
    ('정예 돌파', 'Elite Breach', 4, 60, 0.34, 0.085, 1.00, 1.1, ''),
    ('복합 시련', 'Mixed Trial', 5, 66, 0.18, 0.035, 0.95, 1.0, 'sub'),
    ('지배자 결전', 'Ruler Battle', 4, 72, 0.18, 0.035, 0.85, 1.0, ''),
]
SUB_GIMMICK = {1: 'sub_fog', 2: 'sub_aura', 3: 'sub_siege', 4: 'sub_aura', 5: 'sub_fog', 6: 'sub_siege', 7: 'sub_aura', 8: 'sub_fog', 9: 'sub_siege', 10: 'sub_aura'}

# 기준 챕터: 1-1 = 30, 10-5 = 200 (사용자 의견) — 구역마다 +17.29 · 서브마다 +0/+3/+7/+10/+14 (기획의 +12 · +0/2/5/7/10 을 170챕터 폭으로 늘림)
def chapter(c, s):
    step = 170 / (9 + 10 / 12)
    return round(30 + step * (c - 1) + step * [0, 2, 5, 7, 10][s] / 12)


# ------------------------------------------------------------------ 영구 능력치 = 보급품 합 x 70%
SUPPLY = {'Atk': 2182.2, 'Spd': 350.0, 'Gold': 1309.4, 'Boss': 525.0}   # 상점 보급품 25종 합 (이벤트 상자 뺌 · Supply.xlsx 에서 다시 읽음)
RATIO = 0.70


def supply_sum():
    p = os.path.join(TABLES, 'Supply_Collection.csv')
    rows = [r for r in csv.DictReader(io.open(p, encoding='utf-8-sig')) if r['Acquire_Type'] != 'Event']
    g = lambda k: sum(float(r[k] or 0) for r in rows)
    return {'Atk': g('Atk_Bonus (%)'), 'Spd': g('Spd_Bonus (%)'), 'Gold': g('Gold_Bonus (%)'), 'Boss': g('Boss_Dmg_Bonus (%)')}


def spread(total, weights):
    """total 을 비중대로 나누되 소수 첫째 자리 · 합은 정확히"""
    s = sum(weights)
    v = [round(total * w / s, 1) for w in weights]
    v[-1] = round(v[-1] + total - sum(v), 1)
    return v


def stats():
    sup = supply_sum()
    geo = [1.39 ** i for i in range(10)]       # 보급품(한 개마다 x1.14)과 같은 오름 · 구역마다 x1.39
    lin = [i + 1 for i in range(10)]
    atk = sup['Atk'] * RATIO
    out = {
        'Atk': spread(round(atk * 0.6, 1), geo), 'ClearAtk': spread(round(atk - round(atk * 0.6, 1), 1), geo),
        'Gold': spread(round(sup['Gold'] * RATIO, 1), geo), 'Spd': spread(round(sup['Spd'] * RATIO, 1), lin), 'Boss': spread(round(sup['Boss'] * RATIO, 1), lin),
        'Crit': {1: 6, 3: 6, 5: 9, 7: 12, 9: 12}, 'Base': {2: 6, 4: 8, 6: 8, 8: 10, 10: 15},
    }
    return sup, out


FIRST_GEMS = [200] * 3 + [300] * 3 + [400] * 3 + [600]
CLEAR_GEMS = [300] * 3 + [400] * 3 + [500] * 3 + [1000]

# ------------------------------------------------------------------ 기믹 13 (메인 10 + 서브 3)
# id, 속성, 이름, 영어, 설명, 영어, 파훼1, 파훼2, P1, P2, P3, 추천 키워드, 영어
GIMMICKS = [
    ('poison', '맹독', '부식 독액', 'Corrosive Venom', '본진이 맞으면 3초 동안 독 피해를 입어요', 'When hit, the base takes poison damage for 3s', 'c_coat', 'c_purify', 0.8, 3, 0, '해독 · 넉백', 'Antidote · Knockback'),
    ('cold', '냉기', '동상 한파', 'Frostbite Wave', '10초마다 한파가 와서 4초 동안 공격속도가 느려지고, 좀비는 감속이 잘 안 통해요', 'Every 10s a cold wave slows your attacks for 4s; zombies resist slows', 'c_heat', 'c_ray', 30, 10, 4, '발열 · 화상', 'Heat · Burn'),
    ('wind', '질풍', '광란 질주', 'Mad Dash', '좀비가 45% 빠르고, 체력이 절반 아래면 본진으로 돌진해요', 'Zombies are 45% faster and dash at the base below half HP', 'c_cryo', 'c_field', 45, 1.8, 0, '감속 · 넉백', 'Slow · Knockback'),
    ('steel', '철갑', '중장갑 외피', 'Heavy Plating', '받는 피해가 55% 줄어요 (관통탄 · 레이저는 30%)', 'Takes 55% less damage (30% less from Pierce and Laser)', 'c_pen', 'c_break', 55, 30, 0, '관통 · 방어 분쇄', 'Pierce · Armor break'),
    ('fire', '화염', '자폭 소이체', 'Firebomb Bodies', '본진 가까이서 쓰러지면 터져서 본진이 다쳐요 · 사정거리 -20%', 'Zombies that die near the base explode on it · Range -20%', 'c_fwall', 'c_scope', 2.0, 20, 1.8, '사정거리 · 방화벽', 'Range · Firewall'),
    ('regen', '재생', '초고속 재생', 'Hyper Regen', '좀비와 보스가 매초 최대 체력의 3%씩 회복해요', 'Zombies and bosses recover 3% of max HP every second', 'c_block', 'c_reap', 3.0, 0, 0, '치유 억제 · 처형', 'Heal block · Execute'),
    ('dark', '암흑', '유령 회피 · 분열', 'Ghost Dodge & Split', '총알을 30% 확률로 피하고, 쓰러지면 작은 망령 둘로 나뉘어요', 'Dodges bullets 30% of the time and splits into two wraiths on death', 'c_holy', 'c_chain', 30, 2, 0.25, '필중 · 연쇄 폭발', 'True hit · Chain blast'),
    ('shock', '전격', '전자기 방어막', 'EM Shield', '8초마다 여러 번 맞아야 깨지는 방어막이 생기고, 본진 피해가 40% 커요', 'Gains a multi-hit shield every 8s and hits the base 40% harder', 'c_emp', 'c_rod', 8, 8, 40, '연사 · 방어막 파쇄', 'Rapid fire · Shield break'),
    ('swarm', '군단', '무한 증식 파도', 'Endless Swarm', '좀비가 1.8배 몰려오고, 지휘관 엘리트 주변 좀비가 빠르고 세져요', '1.8x zombies; those near commander elites are faster and stronger', 'c_snipe', 'c_spread', 1.8, 30, 2.5, '지휘관 저격 · 광역', 'Snipe leaders · Splash'),
    ('chaos', '혼돈', '혼돈 변이', 'Chaos Shift', '웨이브마다 다른 속성 기믹 2가지가 무작위로 겹쳐요', 'Each wave mixes two random gimmicks', 'c_adapt', 'c_over', 2, 0, 0, '만능 적응 · 궁극기', 'Adapt · Ultimates'),
    ('sub_fog', '안개', '산성 안개', 'Acid Fog', '15초마다 안개가 덮쳐 본진 체력이 깎여요', 'Every 15s a fog eats away at the base', '', '', 15, 6, 0, '본진 수리', 'Base repair'),
    ('sub_siege', '공성', '공성 강화', 'Siege Boost', '좀비가 본진을 50% 더 세게 때려요', 'Zombies hit the base 50% harder', '', '', 50, 0, 0, '본진 수비', 'Base defense'),
    ('sub_aura', '오라', '지휘관 오라', 'Commander Aura', '엘리트 주변 좀비가 25% 빨라져요', 'Zombies near elites are 25% faster', '', '', 25, 2.5, 0, '엘리트 처치', 'Kill elites'),
]
COUNTER_GIMMICK = {g[6]: g[0] for g in GIMMICKS if g[6]} | {g[7]: g[0] for g in GIMMICKS if g[7]}

# ------------------------------------------------------------------ 버프 67
# id, 분류, 탄종, 티어, 분기, 선행, 선행Lv, 캐릭터Lv, 최대Lv, 비중, 아이콘, 이름, 영어, 설명, 영어, V1, V1최대, V2, V2최대
B = []
def buff(*a): B.append(a)


def tree(tp, *rows): [buff(r[0], 'Bullet', tp, *r[1:]) for r in rows]


tree('single',
     ('s_aim', 1, '', '', 0, 1, 3, 10, 'aim', '정밀 조준', 'Precision Aim', '단발 치명타 확률 +{0}% · 피해 +{1}%', 'Single: crit chance +{0}% · damage +{1}%', 12, 36, 20, 60),
     ('s_cal', 1, '', '', 0, 1, 3, 10, 'shell', '대구경 탄두', 'Large Caliber', '단발 크기 +{0}% · 치명타 피해 +{1}%', 'Single: bullet size +{0}% · crit damage +{1}%', 20, 60, 35, 105),
     ('s_weak', 2, 'A', 's_aim', 1, 1, 3, 10, 'skull', '약점 저격', 'Weak Spot', '단발이 엘리트 · 보스에게 주는 피해 +{0}%', 'Single: damage to elites and bosses +{0}%', 40, 120, 0, 0),
     ('s_exec', 3, 'A', 's_weak', 2, 12, 1, 30, 'exec', '헤드샷 처형탄', 'Headshot Execution', '단발 치명타마다 충격파 · 체력 20% 아래 좀비 즉시 처치', 'Single crits release a shockwave and execute zombies below 20% HP', 60, 60, 20, 20),
     ('s_ric', 2, 'B', 's_cal', 1, 1, 3, 10, 'bounce', '분열 도탄', 'Split Ricochet', '단발이 가까운 적에게 {0}번 더 튕김', 'Single: ricochets {0} more time(s)', 1, 3, 0, 0),
     ('s_storm', 3, 'B', 's_ric', 2, 12, 1, 30, 'storm', '리코셰 스톰', 'Ricochet Storm', '도탄 5번 · 튕길 때마다 피해 +25%', '5 ricochets, +25% damage each bounce', 5, 5, 25, 25))
tree('shotgun',
     ('g_mag', 1, '', '', 0, 1, 3, 10, 'shell', '확장 탄창', 'Extended Mag', '산탄 알 +{0} · 피해 +{1}%', 'Shotgun: pellets +{0} · damage +{1}%', 2, 4, 15, 45),
     ('g_knock', 1, '', '', 0, 1, 3, 10, 'push', '충격 펠릿', 'Impact Pellets', '산탄 넉백 +{0}% · 사정거리 +{1}%', 'Shotgun: knockback +{0}% · range +{1}%', 40, 120, 15, 45),
     ('g_push', 2, 'A', 'g_knock', 1, 1, 3, 10, 'push', '밀어내기 폭풍', 'Push Storm', '산탄 넉백 +{0}% · 2초 동안 감속 {1}%', 'Shotgun: knockback +{0}% · slows {1}% for 2s', 40, 100, 35, 50),
     ('g_fort', 3, 'A', 'g_push', 2, 12, 1, 30, 'fort', '요새 충격포', 'Fortress Cannon', '5발마다 본진 앞 좀비를 크게 밀치고 본진 보호막 {0}%', 'Every 5 shots, blast back zombies at the base and gain a {0}% shield', 5, 5, 0, 0),
     ('g_burn', 2, 'B', 'g_mag', 1, 1, 3, 10, 'flame', '소이 펠릿', 'Incendiary Pellets', '산탄 명중 시 3초 화상 (피해의 {0}%)', 'Shotgun: burns for 3s ({0}% of damage)', 40, 100, 0, 0),
     ('g_dragon', 3, 'B', 'g_burn', 2, 12, 1, 30, 'dragon', '드래곤 브레스', 'Dragon Breath', '불꽃 탄 3발을 함께 뿜고, 화상 좀비가 쓰러지면 연쇄 폭발', 'Breathes 3 flame shots; burning zombies explode on death', 70, 70, 20, 20))
tree('fast',
     ('f_rate', 1, '', '', 0, 1, 3, 10, 'haste', '탄막 가속', 'Barrage Boost', '속사 연사 +{0}%', 'Rapid: fire rate +{0}%', 28, 84, 0, 0),
     ('f_twin', 1, '', '', 0, 1, 3, 10, 'multi', '쌍열 기관총', 'Twin Barrel', '속사 줄 +{0} (한 발 피해 {1}%)', 'Rapid: +{0} line(s) (each deals {1}%)', 1, 2, 85, 95),
     ('f_heat', 2, 'A', 'f_rate', 1, 1, 3, 10, 'flame', '가열 탄두', 'Heated Rounds', '계속 쏘면 초당 피해 +12% (최대 +{0}%)', 'Sustained fire: +12% damage per second (max +{0}%)', 60, 120, 0, 0),
     ('f_gat', 3, 'A', 'f_heat', 2, 12, 1, 30, 'gatling', '개틀링 오버드라이브', 'Gatling Overdrive', '속사 줄 +1 · 10발마다 폭발탄', '+1 line · every 10th shot explodes', 1, 1, 100, 100),
     ('f_shock', 2, 'B', 'f_twin', 1, 1, 3, 10, 'bolt', '감전 탄환', 'Shock Rounds', '속사 명중 시 {0}% 확률로 연쇄 번개', 'Rapid: {0}% chance of chain lightning', 15, 30, 60, 60),
     ('f_tesla', 3, 'B', 'f_shock', 2, 12, 1, 30, 'tesla', '테슬라 스톰', 'Tesla Storm', '번개가 6마리까지 튀고 맞은 좀비가 잠깐 마비', 'Lightning hits 6 zombies and stuns them briefly', 6, 6, 0.4, 0.4))
tree('pierce',
     ('p_drill', 1, '', '', 0, 1, 3, 10, 'drill', '초경량 드릴', 'Light Drill', '관통 +{0} · 탄속 +{1}%', 'Pierce: +{0} pierce · speed +{1}%', 2, 6, 20, 60),
     ('p_spin', 1, '', '', 0, 1, 3, 10, 'blade', '증폭 회전날', 'Amplified Blades', '꿰뚫을 때마다 피해 +{0}%', 'Pierce: +{0}% damage per zombie pierced', 15, 45, 0, 0),
     ('p_big', 2, 'A', 'p_drill', 1, 1, 3, 10, 'drill', '거대 드릴탄', 'Giant Drill', '드릴 크기 +{0}% · 피해 +{1}%', 'Pierce: drill size +{0}% · damage +{1}%', 40, 80, 25, 75),
     ('p_dim', 3, 'A', 'p_big', 2, 12, 1, 30, 'vortex', '차원 뚫기 드릴', 'Dimension Drill', '화면 끝까지 관통 · 지나간 자리에 2초 동안 회전 피해', 'Pierces everything and leaves spinning damage for 2s', 35, 35, 2, 2),
     ('p_frag', 2, 'B', 'p_spin', 1, 1, 3, 10, 'split', '파편 사출', 'Shard Eject', '꿰뚫을 때 위아래로 파편 2발 (피해 {0}%)', 'Pierce: ejects 2 shards on hit ({0}% damage)', 25, 55, 0, 0),
     ('p_blade', 3, 'B', 'p_frag', 2, 12, 1, 30, 'bladestorm', '블레이드 샤워', 'Blade Shower', '3발마다 파편 폭우 · 관통탄 치명타 확률 2배', 'Every 3rd shot rains shards · Pierce crit chance x2', 5, 5, 60, 60))
tree('laser',
     ('l_lens', 1, '', '', 0, 1, 3, 10, 'lens', '고출력 렌즈', 'Power Lens', '레이저 굵기 +{0}% · 피해 +{1}%', 'Laser: thickness +{0}% · damage +{1}%', 35, 105, 22, 66),
     ('l_scorch', 1, '', '', 0, 1, 3, 10, 'flame', '열선 조사', 'Heat Ray', '레이저 명중 시 1.5초 열상 (피해의 {0}%)', 'Laser: scorches for 1.5s ({0}% of damage)', 30, 90, 0, 0),
     ('l_prism', 2, 'A', 'l_lens', 1, 1, 3, 10, 'prism', '프리즘 굴절', 'Prism Split', '첫 명중 자리에서 보조 레이저 {0}갈래 (피해 {1}%)', 'Splits {0} extra beams on first hit ({1}% damage)', 2, 3, 35, 60),
     ('l_solar', 3, 'A', 'l_prism', 2, 12, 1, 30, 'solar', '솔라 매트릭스', 'Solar Matrix', '4갈래 교차 빔 + 맞은 좀비 화상', '4 crossing beams that burn zombies', 4, 4, 80, 80),
     ('l_focus', 2, 'B', 'l_scorch', 1, 1, 3, 10, 'aim', '열선 집중', 'Focused Ray', '같은 적을 계속 맞히면 피해가 쌓임 (최대 +{0}%)', 'Damage stacks on the same target (max +{0}%)', 60, 150, 0, 0),
     ('l_orbit', 3, 'B', 'l_focus', 2, 12, 1, 30, 'orbit', '오비탈 캐논', 'Orbital Cannon', '4초마다 가장 센 적 머리 위로 초대형 빔', 'Every 4s a giant beam hits the toughest enemy', 4, 4, 260, 260))
tree('missile',
     ('m_he', 1, '', '', 0, 1, 3, 10, 'bomb', '고폭 탄두', 'High Explosive', '폭발 반경 +{0}% · 피해 +{1}%', 'Missile: radius +{0}% · damage +{1}%', 28, 84, 20, 60),
     ('m_multi', 1, '', '', 0, 1, 3, 10, 'multi', '다연장 발사기', 'Multi Launcher', '미사일 +{0} (한 발 피해 {1}%)', 'Missile: +{0} (each deals {1}%)', 1, 2, 85, 95),
     ('m_sub', 2, 'A', 'm_he', 1, 1, 3, 10, 'cluster', '자탄 분리', 'Submunitions', '터질 때 작은 자탄 {0}발 (피해 {1}%)', 'Releases {0} bomblets ({1}% damage)', 2, 4, 30, 40),
     ('m_carpet', 3, 'A', 'm_sub', 2, 12, 1, 30, 'cluster', '융단 클러스터', 'Carpet Cluster', '자탄 6발 + 맞은 좀비 0.6초 기절', '6 bomblets that stun for 0.6s', 6, 6, 45, 45),
     ('m_track', 2, 'B', 'm_multi', 1, 1, 3, 10, 'track', '열추적 증폭', 'Heat Seeker', '엘리트 · 보스 피해 +{0}% · 터진 자리에 불길', 'Elite and boss damage +{0}% · leaves a fire', 45, 135, 25, 25),
     ('m_nuke', 3, 'B', 'm_track', 2, 12, 1, 30, 'nuke', '전술 네이팜 핵', 'Tactical Nuke', '4발마다 초대형 핵폭발 · 4초 불장판 위 좀비 방어력 -30%', 'Every 4th volley is a nuke; its 4s fire cuts defense by 30%', 300, 300, 30, 30))


def uni(i, *r): buff(i, r[0], '', 0, '', '', 0, 1, *r[1:])


uni('uni_atk', 'Uni', 5, 12, 'sword', '전원 화력 증폭', 'Squad Firepower', '모든 카피바라 공격력 +{0}%', 'All capybaras: attack +{0}%', 22, 110, 0, 0)
uni('uni_spd', 'Uni', 5, 12, 'haste', '전원 오버클럭', 'Squad Overclock', '모든 카피바라 공격속도 +{0}%', 'All capybaras: attack speed +{0}%', 20, 100, 0, 0)
uni('uni_crit', 'Uni', 4, 10, 'aim', '전원 약점 포착', 'Squad Weak Spot', '치명타 확률 +{0}% · 치명타 피해 +{1}%', 'Crit chance +{0}% · crit damage +{1}%', 10, 40, 35, 140)
uni('uni_multi', 'Uni', 2, 3, 'multi', '분대 멀티샷', 'Squad Multishot', '모든 카피바라 총알 +{0} (한 발 피해 {1}%)', 'All capybaras: +{0} shot(s) (each deals {1}%)', 1, 2, 85, 85)
uni('uni_boss', 'Uni', 4, 9, 'skull', '거인 사냥꾼', 'Giant Hunter', '엘리트 · 보스에게 주는 피해 +{0}%', 'Damage to elites and bosses +{0}%', 35, 140, 0, 0)
uni('uni_ghost', 'Uni', 3, 7, 'ghost', '환영 분대 지원', 'Phantom Support', '환영 카피가 함께 싸움 (리더 피해의 {0}%)', 'A phantom capybara joins ({0}% of leader damage)', 25, 65, 0, 0)
uni('base_repair', 'Base', 99, 10, 'repair', '긴급 목공 수리', 'Emergency Repair', '본진 체력 35% 회복 · 최대 체력 +10%', 'Restore 35% base HP · max HP +10%', 35, 35, 10, 10)
uni('base_fortify', 'Base', 4, 9, 'fort', '강철 덩굴 요새', 'Iron Vine Fort', '본진 최대 체력 +{0}% · 받는 피해 -{1}%', 'Base max HP +{0}% · damage taken -{1}%', 35, 140, 12, 40)
uni('base_thorns', 'Base', 3, 8, 'thorns', '가시 덩굴 반격', 'Thorn Vines', '본진을 때린 좀비에게 최대 체력의 {0}% 피해 · 공격 느려짐', 'Attackers take {0}% of their max HP and attack slower', 6, 15, 35, 35)
uni('base_regen', 'Base', 3, 8, 'drone', '자동 수리 드론', 'Repair Drone', '맞는 중에도 본진이 매초 {0}% 회복', 'Base recovers {0}% per second even under attack', 1.2, 3.5, 0, 0)
uni('base_pulse', 'Base', 2, 6, 'pulse', '위기 충격 방벽', 'Emergency Pulse', '본진 체력 50% · 25% 가 되면 모두 밀치고 {0}초 빙결', 'At 50% and 25% base HP, knock back and freeze all for {0}s', 2, 3, 0, 0)


def cnt(i, *r): buff(i, 'Counter', '', 0, '', '', 0, 1, 2, 12, *r)


cnt('c_coat', 'antidote', '해독 코팅', 'Antidote Coating', '본진 독 피해 -{0}% · 본진 회복 +50%', 'Base poison damage -{0}% · base recovery +50%', 65, 90, 50, 50)
cnt('c_purify', 'antidote', '정화 탄환', 'Purifying Rounds', '주는 피해 +{0}% · 넉백 +{1}%', 'Damage +{0}% · knockback +{1}%', 35, 65, 40, 40)
cnt('c_heat', 'flame', '발열 코어', 'Heat Core', '한파 공속 저하 -{0}% · 공격속도 +{1}%', 'Cold wave slow -{0}% · attack speed +{1}%', 60, 100, 15, 15)
cnt('c_ray', 'flame', '열선 탄두', 'Thermal Rounds', '주는 피해 +{0}% · 감속 저항 무시', 'Damage +{0}% · ignores slow resistance', 40, 75, 0, 0)
cnt('c_cryo', 'snow', '극저온 빙결탄', 'Cryo Rounds', '명중 시 이동속도 -{0}% · 돌진 취소', 'Hits slow by {0}% and cancel dashes', 45, 65, 0, 0)
cnt('c_field', 'push', '충격 넉백 필드', 'Repulsor Field', '넉백 x{0} · 본진 앞에 감속 지대', 'Knockback x{0} · slow field in front of the base', 1.8, 2.5, 50, 50)
cnt('c_pen', 'drill', '철갑 관통탄', 'AP Rounds', '중장갑 {0}% 무시 · 관통 +{1}', 'Ignores {0}% of plating · pierce +{1}', 60, 90, 1, 2)
cnt('c_break', 'armor', '장갑 분쇄기', 'Armor Crusher', '맞을 때마다 방어력 -8% (최대 -{0}%)', 'Each hit cuts defense by 8% (max -{0}%)', 50, 75, 0, 0)
cnt('c_fwall', 'firewall', '소화 방화벽', 'Firewall', '자폭 피해 -{0}% · 자폭이 주변 좀비를 다치게 함', 'Self-destruct damage -{0}% · blasts hurt zombies instead', 60, 85, 25, 25)
cnt('c_scope', 'scope', '장거리 조준경', 'Long Scope', '사정거리 감소 무시 · 사정거리 +{0}%', 'Ignores range penalty · range +{0}%', 25, 45, 0, 0)
cnt('c_block', 'healblock', '치유 억제탄', 'Anti-Heal Rounds', '4초 동안 체력 재생 -{0}%', 'Cuts regeneration by {0}% for 4s', 65, 90, 0, 0)
cnt('c_reap', 'exec', '사신의 처형', "Reaper's Verdict", '체력 {0}% 아래 좀비 즉시 처치 · 보스 피해 +{1}%', 'Executes zombies below {0}% HP · boss damage +{1}%', 25, 35, 35, 50)
cnt('c_holy', 'holy', '성광 필중탄', 'Holy Rounds', '유령 회피 무시 · 치명타 확률 +{0}%', 'Ignores dodge · crit chance +{0}%', 18, 30, 0, 0)
cnt('c_chain', 'bomb', '연쇄 정화 폭발', 'Purge Chain', '쓰러지면 주변 폭발 ({0}%) · 망령 분열 없음', 'Zombies explode on death ({0}%) and never split', 40, 60, 0, 0)
cnt('c_emp', 'emp', '고주파 파쇄탄', 'EMP Rounds', '방어막을 {0}배 빨리 깸 · 깨지면 주변 기절', 'Breaks shields {0}x faster and stuns nearby', 2, 3, 1.5, 1.5)
cnt('c_rod', 'rod', '피뢰침 장벽', 'Lightning Rod', '본진 피해 -{0}% · 맞으면 낙뢰로 되갚음', 'Base damage -{0}% · strikes back with lightning', 30, 45, 60, 60)
cnt('c_snipe', 'scope', '지휘관 저격', 'Leader Sniper', '엘리트 피해 +{0}% · 엘리트가 쓰러지면 주변이 물러남', 'Elite damage +{0}% · nearby zombies flee when one falls', 70, 120, 0, 0)
cnt('c_spread', 'bounce', '도탄 · 광역 확산', 'Ricochet Spread', '총알 도탄 +{0} · 폭발 · 레이저 범위 +{1}%', 'Ricochet +{0} · blast and beam size +{1}%', 1, 2, 25, 45)
cnt('c_adapt', 'adapt', '만능 적응 모듈', 'Adaptive Module', '지금 걸린 혼돈 기믹 효과 -{0}%', 'Active chaos gimmicks -{0}%', 50, 75, 0, 0)
cnt('c_over', 'over', '궁극 과부하', 'Ultimate Overload', '궁극 진화 피해 x{0}', 'Ultimate evolution damage x{0}', 1.35, 1.65, 0, 0)

EXP = [6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 32, 34, 36, 38, 40, 42]

CONFIG = [
    ['Surv_On', 1, '0/1', '12-01 1 = 생존의 던전 · 0 = 아래 [생존] 버튼도 숨김'],
    ['Surv_Tickets', 2, '번', '하루 무료 입장 (사용자 결정)'],
    ['Surv_Ad_Daily', 1, '번', '하루 광고 입장 (사용자 결정)'],
    ['Surv_Max_Lv', 20, 'Lv', '한 판 최대 레벨'],
    ['Surv_Reroll_Free', 1, '번', '한 판 무료 다시 뽑기'],
    ['Surv_Reroll_Ad', 1, '번', '한 판 광고 다시 뽑기'],
    ['Surv_Hp_Mul', 0.5, '배', '좀비 체력 = 기준 챕터 첫 스테이지 체력 x 이 값 x 스테이지 Hp_Mul x 웨이브 오름'],
    ['Surv_Wave_Start', 0.25, '배', '첫 웨이브 체력 배율'],
    ['Surv_Wave_End', 3.6, '배', '마지막 웨이브 체력 배율 (사이는 곱으로 고르게)'],
    ['Surv_Aoe_Mul', 0.22, '배', '폭발 · 레이저 · 관통으로 같이 맞는 두 번째 좀비부터의 피해 (생존에서만 · 1 = 줄이지 않음)'],
    ['Surv_Elite_Hp', 5, '배', '엘리트 체력'],
    ['Surv_Leader_Hp', 11, '배', '정예 리더 체력 (X-1 · X-3 마지막 웨이브)'],
    ['Surv_Boss_Hp', 45, '배', '지배자 보스 체력 = 일반 좀비 마지막 웨이브 체력 x 이 값'],
    ['Surv_Siege', 0.35, '배', '본진이 맞는 피해 배율 (스테이지 공성 배율과 곱)'],
    ['Surv_Alive_Max', 42, '마리', '화면 동시 최대'],
    ['Surv_Wave_Time', 18, '초', '한 웨이브가 다 나오는 시간'],
    ['Surv_Wave_Gap', 1.5, '초', '다음 웨이브까지'],
    ['Surv_Time_Max', 330, '초', '이 시간이 지나면 실패'],
    ['Surv_Slam_Gap', 9, '초', '보스 공성 충격파 간격'],
    ['Surv_Slam_Pct', 9, '%', '보스 공성 충격파 = 본진 최대 체력의 %'],
    ['Surv_Summon', 6, '마리', '보스가 충격파마다 부르는 호위 좀비'],
    ['Surv_Heavy_Exp', 2, 'EXP', '중갑 경험치 (일반 1)'],
    ['Surv_Elite_Exp', 5, 'EXP', '엘리트 경험치'],
    ['Surv_Leader_Exp', 15, 'EXP', '정예 리더 경험치'],
    ['Surv_T3_Lv', 12, 'Lv', '궁극 진화가 나오는 레벨 (표 Min_Char_Lv 와 같게)'],
    ['Surv_Rec_Mul', 1, '배', '권장 전투력 = 기준 챕터 보스 체력 ÷ 보스 시간 x 이 값'],
    ['Surv_Gimmick_Sub4', 1.25, '배', 'X-4 · X-5 메인 기믹 세기'],
    ['Speech_Recent', 10, '개', '12-01 최근에 나온 가끔 대사는 이만큼 지날 때까지 다시 안 나옴'],
]

UNLOCK = ['survival', t('생존의 던전', 'Survival Dungeon'), '하단 탭 6 [생존]', 'Stage', 145, '30-1', 145, t('Stage 30-1 에서 열립니다', 'Unlocks at Stage 30-1'),
          t('생존의 던전이 열렸습니다!', 'Survival Dungeon unlocked!'), t('생존의 던전이 열렸어! 좀비를 잡아 레벨을 올리고 버프를 골라 본진을 지켜 내자. 깨면 영원히 강해진다구~', 'Survival Dungeon is open! Level up by beating zombies, pick buffs and protect the base. Clearing makes us stronger forever~')]


def sheets():
    sup, st = stats()
    con = [['Concept_Id', 'Name', 'Element', 'Gimmick_Id', 'Map_Sprite', 'Tint_Hex', 'Normals', 'Heavies', 'Elites', 'Boss_Id', 'Clear_Atk_Pct', 'Clear_Gems', 'Note']]
    for i, c in enumerate(CONCEPTS):
        con.append([c[0], t(c[1], c[2]), t(c[3], c[4]), c[5], c[6], c[7], c[8], c[9], c[10], c[11], st['ClearAtk'][i], CLEAR_GEMS[i], '구역 5/5 정복 보상 = 공격력 + 다이아 (직접 받기)' if i == 0 else ''])
    stg = [['Stage_Id', 'Concept_Id', 'Sub_Idx', 'Sub_Type', 'Sub_Name', 'Base_Chapter', 'Waves', 'Per_Wave', 'Heavy_Pct', 'Elite_Pct', 'Hp_Mul', 'Siege_Mul', 'Sub_Gimmick', 'Stat_Type', 'Stat_Val', 'First_Gems']]
    for c in range(1, 11):
        for s in range(5):
            sb = SUBS[s]
            kind, val = [('Atk', st['Atk'][c - 1]), ('Gold', st['Gold'][c - 1]), ('Spd', st['Spd'][c - 1]),
                         ('Crit', st['Crit'][c]) if c % 2 else ('Base', st['Base'][c]), ('Boss', st['Boss'][c - 1])][s]
            nm = SUB_NAMES[c][s]
            stg.append([(c - 1) * 5 + s, c, s + 1, t(sb[0], sb[1]), t(nm[0], nm[1]), chapter(c, s), sb[2], sb[3], sb[4], sb[5], sb[6], sb[7], SUB_GIMMICK[c] if sb[8] else '', kind, val, FIRST_GEMS[c - 1] if s == 4 else 0])
    gm = [['Gimmick_Id', 'Element', 'Name', 'Desc', 'Counter_Id1', 'Counter_Id2', 'Param1', 'Param2', 'Param3', 'Hint']]
    for g in GIMMICKS:
        t(g[1], {'안개': 'Fog', '공성': 'Siege', '오라': 'Aura'}.get(g[1], EN.get(g[1], g[1])))
        gm.append([g[0], g[1], t(g[2], g[3]), t(g[4], g[5]), g[6], g[7], g[8], g[9], g[10], t(g[11], g[12])])
    bf = [['Id', 'Category', 'Bullet_Type', 'Tier', 'Branch', 'Req_Id', 'Req_Lv', 'Min_Char_Lv', 'Max_Lv', 'Weight', 'Icon', 'Name', 'Desc', 'V1', 'V1_Max', 'V2', 'V2_Max', 'Gimmick']]
    for b in B:
        # (id, cat, type, tier, branch, req, reqLv, minChar, maxLv, weight, icon, name, en, desc, en, v1, v1m, v2, v2m)
        bf.append(list(b[:11]) + [t(b[11], b[12]), t(b[13], b[14])] + list(b[15:19]) + [COUNTER_GIMMICK.get(b[0], '')])
    ex = [['Lv', 'Req_Exp', 'Cum_Exp']]
    cum = 0
    for i, e in enumerate(EXP, 1):
        cum += e
        ex.append([i, e, cum])
    ex.append([20, 0, cum])
    return sup, {'Survival_Concept': con, 'Survival_Stage': stg, 'Survival_Buff': bf, 'Survival_Gimmick': gm, 'Survival_Exp': ex}


def write_csv(book, sheet):
    import xlsx2csv
    wb = openpyxl.load_workbook(os.path.join(T, book), data_only=True)
    text = xlsx2csv.sheet_csv(wb[sheet])
    with io.open(os.path.join(TABLES, xlsx2csv.csv_name(sheet) + '.csv'), 'w', encoding='utf-8-sig', newline='') as fp: fp.write(text)


def main():
    sup, sh = sheets()
    wb = openpyxl.Workbook()
    wb.remove(wb.active)
    for name, rows in sh.items():
        ws = wb.create_sheet(name)
        for r in rows: ws.append(r)
        for c in ws[1]: c.font = Font(bold=True); c.fill = PatternFill('solid', fgColor='FFE9C9')
        ws.freeze_panes = 'A2'
    wb.save(os.path.join(T, 'Survival.xlsx'))
    for name in sh: write_csv('Survival.xlsx', name)

    p = os.path.join(T, 'Unlock.xlsx')
    wb = openpyxl.load_workbook(p)
    ws = wb.worksheets[0]
    hit = None
    for row in ws.iter_rows(min_row=2):
        if row[0].value == 'survival': hit = row[0].row
    r = hit or ws.max_row + 1
    for i, v in enumerate(UNLOCK, 1): ws.cell(r, i).value = v
    wb.save(p)
    write_csv('Unlock.xlsx', ws.title)

    p = os.path.join(T, 'Config.xlsx')
    wb = openpyxl.load_workbook(p)
    ws = wb['Global_Config']
    have = {str(row[0].value): row[0].row for row in ws.iter_rows(min_row=2) if row[0].value}
    n = 0
    for k, v, u, note in CONFIG:
        line = [k, v, u, '생존의 던전' if k.startswith('Surv') else '말풍선', 'Config.xlsx', note]
        if k not in have: ws.append(line); n += 1
        elif '--force-config' in sys.argv:
            for i, x in enumerate(line, 1): ws.cell(have[k], i).value = x
    wb.save(p)
    write_csv('Config.xlsx', 'Global_Config')

    stg = sh['Survival_Stage']
    tot = {}
    for r in stg[1:]: tot[r[13]] = round(tot.get(r[13], 0) + r[14], 1)
    tot['ClearAtk'] = round(sum(r[10] for r in sh['Survival_Concept'][1:]), 1)
    print('버프', len(B), {c: sum(1 for b in B if b[1] == c) for c in ('Bullet', 'Uni', 'Base', 'Counter')})
    print('보급품 합', sup, '→ 70%', {k: round(v * RATIO, 1) for k, v in sup.items()})
    print('생존 합', tot, '다이아', sum(r[15] for r in stg[1:]), '+', sum(CLEAR_GEMS))
    print('기준 챕터', [r[5] for r in stg[1:]])
    print('Config 새 줄', n)


sheets()   # EN 을 채움 (strings_collect 가 import)
if __name__ == '__main__':
    main()

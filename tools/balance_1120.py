# -*- coding: utf-8 -*-
"""11-20 밸런스 (업데이트/2차 업데이트/밸런스_검증.html 사용자 체크 · 의견) — 무기 · 골드 강화 · 스테이지 체력 · 도전 던전 표
사용: PYTHONUTF8=1 python tools/balance_1120.py            (적용 → 그 뒤 python tools/xlsx2csv.py)
      PYTHONUTF8=1 python tools/balance_1120.py --check    (쓰지 않고 바뀔 값만)

 1) Weapon.xlsx Weapon_Master  (#1 의견 "현재 총알을 너프할 수는 없으니 SS 등급을 기준으로 미사일 1 : 레이저 1 = 다른 총알 0.6")
      SS(5) ~ SSU(12) 등급마다: 미사일 단일 DPS(Atk x 발수 / 간격) = M → 레이저 = M · 단발 · 산탄 · 속사 · 관통 = 0.6 M
      늘 max(지금 값, 목표) — 어느 총알도 내려가지 않음. S 등급 이하는 그대로
 2) Player.xlsx Gold_Upgrade_1500  (#9 "추천대로": Bracket 4 = Lv.626~1222 공격·공속 성장 1.00489 → B4_GROWTH ·
      Bracket 5 = Lv.1223~ → B5_GROWTH (DPS 2배 비용 x10.9 벽 → x7.2 · x6.0 → x7.5 로 매끈하게). 골드 성장은 그대로
      ※ 어느 레벨에서도 지금보다 낮아지지 않음 (Lv.1500 x1.7)
 3) Stage.xlsx Stage_Table  (#3 "이대로 유지 — 다만 50 스테이지 이상 몬스터 HP 미세 상향(잠수함 패치)")
      Ch.50 부터 체력 x (1 + HP_EXTRA x 진행) — 진행 = Ch.50 0 → Ch.(50+HP_RAMP) 1 (그 뒤 그대로) · 보스 체력 · 필요 DPS 같이
      HP_EXTRA 는 update2_balance.py 로 "광고 다 봄 150챕터 날이 바꾸기 전(243일)과 비슷" 하게 고른 값
 4) Challenge.xlsx  (#4 "추천 조정안": 도착하자마자 깰 수 있게 Hp_Mul Ch.1~20 1.0 · 21~60 0.85 · 61~ 0.7 · 체력 = 새 스테이지 체력 기준 ·
      보상 30 다이아 + 10챕터마다 +15 (Ch.150 = 240, 광고 x2)
 원본 = Table/_backup_1120/*.xlsx (처음 실행 때 만듦) → 늘 원본에서 다시 계산 (두 번 돌려도 같음).
 ※ balance_noench_1105.py 를 다시 돌리면 Weapon.xlsx 를 11-05 원본으로 되돌림 → 그 뒤 이 도구를 다시 돌릴 것
"""
import math, os, shutil, sys
import openpyxl

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from balance_noench_1105 import sig3, fmt

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Kachi_Gun', 'Table')
BAK = os.path.join(ROOT, '_backup_1120')
FILES = ['Weapon.xlsx', 'Player.xlsx', 'Stage.xlsx', 'Challenge.xlsx']

OTHER_RATIO = float(os.environ.get('OTHER_RATIO', '0.6'))   # 미사일 대비 단발·산탄·속사·관통 (사용자 의견 0.6)
LASER_RATIO = 1.0
FROM_GRADE = 5             # SS
B4_GROWTH, B5_GROWTH = float(os.environ.get('B4', '1.0061')), float(os.environ.get('B5', '1.0046'))   # 지금 1.00489 · 1.00515
HP_FROM_CH, HP_RAMP = 50, 50
HP_EXTRA = float(os.environ.get('HP_EXTRA', '0.5'))   # update2_balance.py 로 고름 (환경 변수로 바꿔 재 볼 수 있음)


def backup():
    os.makedirs(BAK, exist_ok=True)
    for f in FILES:
        b = os.path.join(BAK, f)
        if not os.path.exists(b): shutil.copy2(os.path.join(ROOT, f), b); print('원본 백업', f)


def hdr(ws): return {c.value: i + 1 for i, c in enumerate(ws[1])}


def weapons(check):
    wb = openpyxl.load_workbook(os.path.join(BAK, 'Weapon.xlsx')); ws = wb['Weapon_Master']; h = hdr(ws)
    rows = {}
    for r in range(2, ws.max_row + 1):
        g = ws.cell(r, h['Grade_Idx']).value
        if g is None: continue
        rows.setdefault(g, {})[ws.cell(r, h['Type']).value] = r
    C = lambda r, k: ws.cell(r, h[k])
    dps = lambda r: C(r, 'Atk').value * C(r, 'Count (발수)').value / C(r, 'Interval (초)').value
    out = []
    for g in sorted(rows):
        if g < FROM_GRADE or 'missile' not in rows[g]: continue
        M = dps(rows[g]['missile'])
        for t, r in rows[g].items():
            if t == 'missile': continue
            want = M * (LASER_RATIO if t == 'laser' else OTHER_RATIO)
            old = C(r, 'Atk').value
            new = max(old, sig3(want * C(r, 'Interval (초)').value / C(r, 'Count (발수)').value))
            if new == old: continue
            s0, m0 = C(r, 'Single_Target_DPS').value, C(r, 'Multi_Target_Max_DPS').value
            C(r, 'Atk').value = new; C(r, 'Atk_표기').value = fmt(new)
            s1 = round(dps(r), 1)
            C(r, 'Single_Target_DPS').value = s1
            C(r, 'Multi_Target_Max_DPS').value = round(s1 * (m0 / s0 if s0 else 1), 1)
            C(r, 'DPS_표기').value = fmt(s1)
            note = C(r, 'Impl_Note').value or ''
            if '11-20' not in note: C(r, 'Impl_Note').value = note + ' · 11-20 미사일 x' + ('1' if t == 'laser' else str(OTHER_RATIO)) + ' 로 상향'
            out.append((g, t, old, new, new / old))
    # 등급 성장(보기용): 같은 종류 앞 등급 대비
    for g in sorted(rows):
        for t, r in rows[g].items():
            p = rows.get(g - 1, {}).get(t)
            if p and g >= FROM_GRADE: C(r, 'Atk_Growth_Rate').value = round(C(r, 'Atk').value / ws.cell(p, h['Atk']).value, 3)
    for g, t, a, b, k in out: print(f'  무기 {g} {t:8s} {fmt(a):>7s} → {fmt(b):>7s}  x{k:.2f}')
    if not check: wb.save(os.path.join(ROOT, 'Weapon.xlsx'))
    print('Weapon_Master', len(out), '줄 상향')


def gold(check):
    wb = openpyxl.load_workbook(os.path.join(BAK, 'Player.xlsx')); ws = wb['Gold_Upgrade_1500']; h = hdr(ws)
    prev = None
    for r in range(2, ws.max_row + 1):
        lv = ws.cell(r, h['Lv']).value
        if lv is None: continue
        if lv >= 626:
            gr = B4_GROWTH if lv <= 1222 else B5_GROWTH
            ws.cell(r, h['Stat_Growth_Rate']).value = gr; ws.cell(r, h['Spd_Growth_Rate']).value = gr
            ap = prev['ap'] * gr; sp = prev['sp'] * gr
            ws.cell(r, h['Atk_Power (%)']).value = round(ap, 4); ws.cell(r, h['Atk_Mul (배율)']).value = round(ap / 100, 6); ws.cell(r, h['Atk_표기']).value = fmt(ap)
            ws.cell(r, h['Atk_Speed (%)']).value = round(sp, 4); ws.cell(r, h['Spd_Mul (배율)']).value = round(sp / 100, 6)
        prev = dict(ap=ws.cell(r, h['Atk_Power (%)']).value, sp=ws.cell(r, h['Atk_Speed (%)']).value)
        if lv in (625, 1222, 1500):
            print(f'  강화 Lv.{lv}: 공격 {fmt(prev["ap"])}%')
    if not check: wb.save(os.path.join(ROOT, 'Player.xlsx'))
    print('Gold_Upgrade B4', B4_GROWTH, '· B5', B5_GROWTH)


def hp_mul(ch): return 1 + HP_EXTRA * min(1.0, max(0.0, (ch - HP_FROM_CH) / HP_RAMP)) if ch >= HP_FROM_CH else 1.0


def stage(check):
    wb = openpyxl.load_workbook(os.path.join(BAK, 'Stage.xlsx')); ws = wb['Stage_Table']; h = hdr(ws)
    n = 0
    for r in range(2, ws.max_row + 1):
        ch = ws.cell(r, h['Chapter']).value
        if ch is None: continue
        k = hp_mul(ch)
        if k == 1.0: continue
        hp = ws.cell(r, h['Base_Zombie_HP']).value * k
        ws.cell(r, h['Base_Zombie_HP']).value = hp; ws.cell(r, h['HP_표기']).value = fmt(hp)
        bh = ws.cell(r, h['Boss_HP']).value
        if bh: ws.cell(r, h['Boss_HP']).value = bh * k; ws.cell(r, h['Boss_HP_표기']).value = fmt(bh * k)
        rq = ws.cell(r, h['Required_Boss_DPS']).value
        if rq: ws.cell(r, h['Required_Boss_DPS']).value = rq * k; ws.cell(r, h['Required_DPS_표기']).value = fmt(rq * k)
        n += 1
    if not check: wb.save(os.path.join(ROOT, 'Stage.xlsx'))
    print(f'Stage_Table Ch.{HP_FROM_CH}~ 체력 x1 → x{1 + HP_EXTRA:.2f} (Ch.{HP_FROM_CH + HP_RAMP} 부터) · {n} 줄')
    return {ws.cell(r, h['Stage_Idx']).value: ws.cell(r, h['Base_Zombie_HP']).value for r in range(2, ws.max_row + 1)}


def challenge(check, hp_by_idx):
    wb = openpyxl.load_workbook(os.path.join(BAK, 'Challenge.xlsx')); ws = wb.active; h = hdr(ws)
    cum, prev_rw = 0, None
    for r in range(2, ws.max_row + 1):
        ch = ws.cell(r, h['Challenge_Chapter']).value
        if ch is None: continue
        mul = 1.0 if ch <= 20 else 0.85 if ch <= 60 else 0.7
        hp = hp_by_idx[(ch - 1) * 5] * mul
        cnt = ws.cell(r, h['Zombie_Count']).value; t = ws.cell(r, h['Time_Limit (초)']).value
        ws.cell(r, h['Hp_Mul_vs_ChStart']).value = mul
        ws.cell(r, h['Base_Zombie_HP']).value = round(hp, 2); ws.cell(r, h['Base_HP_표기']).value = fmt(hp)
        # 예전 식: 합 = 한 마리 x 마릿수 x 평균 좀비 체력 배율(약 1.15)
        avg = 1.15
        ws.cell(r, h['Est_Total_HP (24마리)']).value = round(hp * cnt * avg, 2); ws.cell(r, h['Total_HP_표기']).value = fmt(hp * cnt * avg)
        ws.cell(r, h['Required_DPS']).value = round(hp * cnt * avg / t, 2); ws.cell(r, h['Required_DPS_표기']).value = fmt(hp * cnt * avg / t)
        rw = 30 + 15 * ((ch - 1) // 10)
        ws.cell(r, h['Reward_Add_Gems']).value = 0 if prev_rw is None or rw == prev_rw else rw - prev_rw
        ws.cell(r, h['Reward_Gems (1회)']).value = rw; ws.cell(r, h['Reward_Ad_x2_Gems']).value = rw * 2
        cum += rw; ws.cell(r, h['Cum_Reward_Gems']).value = cum; prev_rw = rw
    if not check: wb.save(os.path.join(ROOT, 'Challenge.xlsx'))
    print('Challenge 체력 배율 1.0/0.85/0.7 · 보상 30 → 240 · 합', cum)


def main():
    check = '--check' in sys.argv
    backup()
    weapons(check); gold(check)
    hp = stage(check); challenge(check, hp)


if __name__ == '__main__':
    main()

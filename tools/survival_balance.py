# -*- coding: utf-8 -*-
"""12-01 4차 업데이트 생존의 던전이 성장 기간에 주는 영향 재기 — update2_balance.py(2차까지) 위에 생존의 던전 영구 능력치를 더함
사용: PYTHONUTF8=1 python tools/survival_balance.py  → 표 + tools/_survival_balance.json
가정: 30-1 부터 · 하루 무료 2 (+광고 1) · 다음 스테이지 권장(기준 챕터 보스를 30초에 잡는 초당 피해)의 WIN 배 이상이면 깸 (자동 플레이: 0.75배에서 절반쯤 이김)
      정복 보상은 바로 받음 · 치명타 피해/본진 체력은 안 셈
"""
import io, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balance_sim as B
import update2_balance as U

# 이벤트 상품(값 0)은 살 수 없으니 뺌 (11-24 부터 표에 들어와 시뮬레이터가 0 으로 나눴음)
B.SUP[:] = [r for r in B.SUP if r.get('Acquire_Type') != 'Event']
B.SKIN[:] = [r for r in B.SKIN if r.get('Acquire_Type') != 'Event']
ST = B.rd('Survival_Stage')
CON = {int(c['Concept_Id']): c for c in B.rd('Survival_Concept')}


class S3(U.U2):
    def __init__(s, surv=True, win=0.75, **kw):
        super().__init__(on=True, **kw)
        s.surv, s.win, s.sv = surv, win, 0
        s.sv_log = {}

    def sv_sum(s, k):
        v = sum(r['Stat_Val'] for r in ST[:s.sv] if r['Stat_Type'] == k)
        if k == 'Atk': v += sum(c['Clear_Atk_Pct'] for i, c in CON.items() if s.sv >= i * 5)
        return v / 100

    def atkmul(s): return super().atkmul() * (1 + s.sv_sum('Atk'))
    def goldmul(s): return super().goldmul() * (1 + s.sv_sum('Gold'))
    def dps(s, boss=False): return super().dps(boss) * (1 + s.sv_sum('Spd')) * ((1 + s.sv_sum('Boss')) if boss else 1)

    def daily(s):
        super().daily()
        if not s.surv or s.stage < 145: return
        for _ in range(int(B.cfg('Surv_Tickets', 2)) + (int(B.cfg('Surv_Ad_Daily', 1)) if s.ads else 0)):
            if s.sv >= len(ST): break
            r = ST[s.sv]
            ch = int(r['Base_Chapter'])
            b = s.stage_row((ch - 1) * 5 + 4) if ch <= 150 else None
            if b is None:
                last = s.stage_row(749)
                hp = last['Boss_HP'] * last['Hp_Growth_Rate'] ** ((ch - 150) * 5)
            else: hp = b['Boss_HP']
            if s.dps(True) < hp / 30 * s.win: break
            s.sv += 1
            s.gems += r['First_Gems']
            if s.sv % 5 == 0: s.gems += CON[s.sv // 5]['Clear_Gems']
            s.sv_log[s.sv] = s.day


def run(surv, ads, win=0.75, days=2500):
    p = S3(surv=surv, win=win, ads=ads, slots=1)
    log = p.run(max_days=days, until=750)
    c = lambda n: next((v['day'] for k, v in sorted(log.items()) if k >= n), None)
    return dict(ch30=c(30), ch60=c(60), ch100=c(100), ch150=c(150), cleared=p.sv, at={k: p.sv_log.get(k) for k in (5, 15, 30, 50)})


def main():
    out = {}
    for ads in (True, False):
        for surv in (False, True):
            k = ('광고 다 봄' if ads else '광고 안 봄') + (' · 생존 없음 (지금)' if not surv else ' · 생존의 던전')
            out[k] = run(surv, ads)
            print(k, out[k])
    json.dump(out, io.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '_survival_balance.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)


if __name__ == '__main__':
    main()

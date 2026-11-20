# -*- coding: utf-8 -*-
"""11-20 2차 업데이트 밸런스 재기 — friend_balance.py(1차 업데이트까지) 위에 2차 시스템을 [대략] 더해 150챕터 날 · 연구 전부 끝나는 날을 잼
사용: PYTHONUTF8=1 python tools/update2_balance.py              → 표 출력 + tools/_update2_balance.json
      PYTHONUTF8=1 python tools/update2_balance.py --tune-res   → "광고 다 봄 · 연구 전부 = 300일" 이 되는 연구 비용 배율 (→ update2_1120.py RES_COST_MUL)

11-20 2차 수정(수정.docx · 기획서 의견) 기준 가정:
 - 해금: 시너지 15-1 · 도감·연구소 25-1 · 균열·유물 45-1 (Unlock 표에서 읽음)
 - 시너지: 장착 3칸이 모두 SSS(6) 이상일 때만 · 전술 분대 공격력 +10% 로 셈 (왕관 x배)
 - 도감: 일반 좀비는 그날 처치(Kills_Quota x Horde_Mul)를 그 챕터까지 나온 일반 종류에 고르게 · 보스는 하루 보스 처치를 9종에 고르게 · RP 는 25-1 부터 받음
 - 연구: 가장 싼 것부터 올림 · 효과는 장착 칸(무과금 1칸 · 슬롯 다 산 사람 5칸)에 낀 것만 — 이득이 큰 순서로 낌
         치명타 평균 · 연쇄 번개(일반 +확률 x 1.0 x 10마리) · 보스 처형(마지막 20%) · 빙결(+10% x 빙결된 몫) · 연쇄 폭발(+확률 x 0.1 x 2마리)
 - 균열: 하루 무료 2 (+광고 3 · 광고 파편 x2) · 이길 수 있는 가장 높은 단계 · 광고 무료 파편 40 x 3 · 소환 100 파편 · 희귀 80 / 영웅 19 / 전설 1% (천장 100회 포함 약 1.6%)
 - 유물: 조각 기댓값으로 레벨 · 보유 효과 Lv 합 x 2% · 장착 칸 중 이득이 큰 것
"""
import io, json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balance_sim as B
import friend_balance as FB

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
HORDE = B.cfg('Horde_Mul', 3.5)
ZM = B.rd('Zombie_Master'); RES = {r['Id']: r for r in B.rd('Research_Tree')}; REL = B.rd('Relic_Master')
CODEX = B.rd('Zombie_Codex'); UNL = {r['Content_Id']: int(r['Unlock_Stage_Idx']) for r in B.rd('Unlock_Roadmap')}
NORMAL = [z for z in ZM if z['Role'] != '보스전용']
TIER = {t: [r for r in CODEX if r['Role_Type'] == t] for t in ('Normal', 'Boss')}
RNEED = [0] + [int(r['Need_Pieces']) for r in sorted(B.rd('Relic_Level'), key=lambda r: r['Lv'])][1:]
PITY, RL = B.cfg('Relic_Pity', 100), B.cfg('Relic_Rate_Legend', 1) / 100
LEG = (RL / (1 - (1 - RL) ** PITY)) if RL > 0 else 1 / PITY          # 천장 포함 전설 비율
RARE = B.cfg('Relic_Rate_Rare', 80) / (B.cfg('Relic_Rate_Rare', 80) + B.cfg('Relic_Rate_Epic', 19)) * (1 - LEG)
GRATE = {'Rare': RARE, 'Epic': 1 - LEG - RARE, 'Legend': LEG}
MING = int(B.cfg('Synergy_Min_Grade', 6))


def rcost(r, lv, mul=1.0): return max(1, round((r['Cost_Base'] + (r['Cost_Max'] - r['Cost_Base']) * (lv - 1) / max(1, r['Max_Lv'] - 1)) * mul))
def rval(r, lv): return 0 if lv <= 0 else r['Val_Base'] + r['Val_Per_Lv'] * (lv - 1)
def lvl(r, lv, which=1):
    if lv <= 0: return 0
    a, b = (r['Val_Lv1'], r['Val_Lv10']) if which == 1 else (r['Val2_Lv1'], r['Val2_Lv10'])
    return a + (b - a) * (lv - 1) / 9


class U2(FB.FP):
    def __init__(s, on=True, slots=1, cmul=1.0, **kw):
        super().__init__(*FB.friends_table(), **kw)
        s.on, s.rslots, s.cmul = on, slots, cmul
        s.zk = {z['Id']: 0.0 for z in ZM}; s.zc = {z['Id']: 0 for z in ZM}
        s.rp = 0; s.res = {k: 0 for k in RES}; s.res_done = None
        s.rift = 0; s.shards = 0.0; s.copies = {r['Id']: 0.0 for r in REL}
        s.kill0 = 0.0; s.boss0 = 0

    def rlv(s, rid):
        c = s.copies[rid]
        if c < 1: return 0
        lv, p = 1, c - 1
        while lv < 10 and p + 1e-9 >= RNEED[lv]: p -= RNEED[lv]; lv += 1
        return lv

    def equipped(s):
        """장착 칸(2~4)에 이득이 큰 유물 — 11-20 밸런스 새 효과 (화력에 닿는 것만 셈: 송곳니 · 화약통 · 뿔 · 용 · 시계 · 왕관 · 환영)"""
        n = 2 + (s.rift >= 5) + (s.rift >= 15)
        cand = []
        lv = {r['Effect_Key']: s.rlv(r['Id']) for r in REL}
        val = {r['Effect_Key']: (lvl(r, lv[r['Effect_Key']]), lvl(r, lv[r['Effect_Key']], 2)) for r in REL}
        for k, l in lv.items():
            if l <= 0: continue
            v, w = val[k]
            gain = {'Fang': w / 100 * (0.5 + v / 100), 'Keg': v / 100 * 0.8, 'Horn': v / 100 * 0.2, 'Dragon': v / 100 / B.cfg('Dragon_Gap', 10),
                    'Crown': (1 + v / 100) ** 2 * (1 + w / 100 * 0.5) - 1, 'Phantom': v / 100 * B.cfg('Phantom_Time', 5) / B.cfg('Phantom_Gap', 15) / 3}.get(k, 0)
            if k == 'Clock' and lv.get('Dragon', 0) > 0: gain = val['Dragon'][0] / 100 / B.cfg('Dragon_Gap', 10) * v / 100
            cand.append((gain, k, v, w))
        cand.sort(reverse=True)
        return {k: (v, w) for g, k, v, w in cand[:n] if g > 0}

    def res_gain(s, k, boss):
        r = RES[k]; v = rval(r, s.res[k]) / 100
        if k == 'res_crit_rate': return v * 0.5
        if k == 'res_crit_dmg': return (r['Val2_Base'] + r['Val2_Per_Lv'] * (s.res[k] - 1)) / 100 * (0.5 + v) if s.res[k] > 0 else 0
        if k == 'res_chain': return v * B.cfg('Chain_Mul', 1) * (1 if boss else 1 + 0.5 * B.cfg('Chain_Targets', 6))
        if k == 'res_exec': ex = B.cfg('Exec_Hp', 25) / 100; return (1 / ((1 - ex) + ex / (1 + v)) - 1) if boss else 0
        if k == 'res_corpse': return 0 if boss else v * B.cfg('Corpse_Hp_Pct', 15) / 100 * 2
        if k == 'res_frost': return min(1.0, v * 40 * B.cfg('Frost_Time', 1.5)) * B.cfg('Frost_Dmg_Bonus', 12) / 100
        return 0

    def eq_res(s, boss):
        g = sorted(((s.res_gain(k, boss), k) for k in RES if s.res[k] > 0), reverse=True)
        return [k for _, k in g[:s.rslots]]

    def u2mul(s, boss=False):
        if not s.on: return 1.0
        m = 1.0
        eq = s.equipped() if s.stage >= UNL.get('relic', UNL['rift']) else {}
        if s.stage >= UNL['synergy'] and all(g >= MING for g in s.slot):
            m *= 1.20                     # 11-20 밸런스: 시너지 10종 = 각자 DPS +20% 쯤
        m *= 1 + B.cfg('Relic_Own_Atk', 2) / 100 * sum(s.rlv(r['Id']) for r in REL)
        for k in s.eq_res(boss): m *= 1 + s.res_gain(k, boss)
        for k, (v, w) in eq.items():
            if k == 'Horn' and not boss: continue
            if k == 'Keg' and boss: continue
            g = {'Fang': w / 100 * (0.5 + v / 100), 'Keg': v / 100, 'Horn': v / 100, 'Dragon': v / 100 / B.cfg('Dragon_Gap', 10),
                 'Crown': (1 + v / 100) ** 2 * (1 + w / 100 * 0.5) - 1, 'Phantom': v / 100 * B.cfg('Phantom_Time', 5) / B.cfg('Phantom_Gap', 15) / 3}.get(k, 0)
            if k == 'Clock' and 'Dragon' in eq: g = eq['Dragon'][0] / 100 / B.cfg('Dragon_Gap', 10) * v / 100
            m *= 1 + g
        return m

    def dps(s, boss=False): return super().dps(boss) * s.u2mul(boss)

    def daily(s):
        super().daily()
        if not s.on: return
        ch = s.stage // 5 + 1
        kills = (s.stat['kill'] - s.kill0) * HORDE; s.kill0 = s.stat['kill']
        avail = [z for z in NORMAL if z['MinChapter'] <= ch]
        for z in avail: s.zk[z['Id']] += kills / len(avail)
        bk = (s.stat['boss'] - s.boss0) + (int(B.cfg('FriendDgn_Tickets', 2)) + (3 if s.ads else 0)) * 3 * (s.stage >= 5) + (s.stage >= UNL['rift']) * (2 + 3 * s.ads)
        s.boss0 = s.stat['boss']
        for z in ZM:
            if z['Role'] == '보스전용': s.zk[z['Id']] += bk / 9
        if s.stage >= UNL['codex']:
            for z in ZM:
                t = TIER['Boss' if z['Role'] == '보스전용' else 'Normal']
                while s.zc[z['Id']] < len(t) and s.zk[z['Id']] >= t[s.zc[z['Id']]]['Kill_Target']:
                    s.rp += t[s.zc[z['Id']]]['Reward_RP']; s.gems += t[s.zc[z['Id']]]['Reward_Gems']; s.zc[z['Id']] += 1
            while True:
                best = None
                for k, r in RES.items():
                    if s.res[k] >= r['Max_Lv']: continue
                    c = rcost(r, s.res[k] + 1, s.cmul)
                    if best is None or c < best[1]: best = (k, c)
                if best is None:
                    if s.res_done is None: s.res_done = s.day
                    break
                if s.rp < best[1]: break
                s.rp -= best[1]; s.res[best[0]] += 1
        if s.stage >= UNL['rift']:
            runs = int(B.cfg('Rift_Tickets', 2)) + (int(B.cfg('Rift_Ad_Daily', 3)) if s.ads else 0)
            for _ in range(runs):
                L = s.rift + 1
                idx = (int(B.cfg('Rift_Ch_Base', 43)) + 2 * L - 1) * 5
                hp = s.stage_row(idx)['Base_Zombie_HP']; br = s.stage_row(idx // 5 * 5 + 4)
                rh = B.cfg('Rift_Hp_Mul', 1)
                need = 20 * hp * rh + 5 * hp * rh * B.cfg('Rift_Elite_Hp', 4) + hp * (br['Boss_HP'] / br['Base_Zombie_HP']) * B.cfg('Rift_Boss_Hp_Mul', 1)
                if s.dps(False) * 60 * 0.85 >= need:
                    s.rift = L
                    if L % 5 == 0: s.shards += 900; s.gems += 300
                else: L = s.rift
                if L > 0: s.shards += (B.cfg('Rift_Shards', 60) + B.cfg('Rift_Shards_Add', 10) * (L - 1)) * (2 if s.ads else 1)
            if s.ads: s.shards += B.cfg('AdShards_Daily', 3) * B.cfg('AdShards_Amount', 40)
            pulls = int(s.shards // 100); s.shards -= pulls * 100
            for r in REL:
                n = sum(1 for x in REL if x['Grade'] == r['Grade'])
                s.copies[r['Id']] += pulls * GRATE[r['Grade']] / n


def run(on, ads, slots=1, cmul=1.0, days=2500):
    p = U2(on=on, ads=ads, slots=slots, cmul=cmul)
    log = p.run(max_days=days, until=750)
    kd, bd = p.stat['kill'] / max(1, p.day), p.stat['boss'] / max(1, p.day)   # 150챕터 뒤에도 같은 속도로 사냥한다고 봄
    while on and p.res_done is None and p.day < days:   # 스테이지가 끝나도 도감·연구는 날을 넘기며
        p.stat['kill'] += kd; p.stat['boss'] += bd
        p.advance(p.hours * 3600)
    c = lambda n: next((v['day'] for k, v in sorted(log.items()) if k >= n), None)
    return p, dict(ch30=c(30), ch60=c(60), ch100=c(100), ch150=c(150), res_done=p.res_done)


def set_kill_mul(km):
    for t in ('Normal', 'Boss'):
        for r in TIER[t]: r['Kill_Target'] = r['_base'] * km


for t in ('Normal', 'Boss'):
    for r in TIER[t]: r['_base'] = r['Kill_Target']


def tune_res(target=300, cmul=None):
    """연구 비용 = 도감 RP 거의 전부(cmul) 로 두고, 도감 처치 목표 배율을 찾아 '광고 다 봄 · 연구 전부' 가 target 일이 되게"""
    lo, hi = 0.3, 40.0
    for _ in range(18):
        m = (lo + hi) / 2
        set_kill_mul(m)
        p, d = run(True, True, 1, cmul, days=2000)
        rd = d['res_done'] or 10 ** 6
        if rd > target: hi = m
        else: lo = m
    m = (lo + hi) / 2; set_kill_mul(m)
    p, d = run(True, True, 1, cmul, days=2000)
    return m, d['res_done']


def main():
    if '--tune-res' in sys.argv:
        cm = 1.27   # 연구 전부 ≈ 도감 RP 590 의 97%
        km, d = tune_res(300, cm)
        tot = sum(rcost(r, lv, cm) for r in RES.values() for lv in range(1, int(r['Max_Lv']) + 1))
        print(f'연구 비용 배율 x{cm} (연구 전부 RP {tot}) · 도감 처치 목표 x{km:.3f} → 광고 다 봄 연구 전부 {d}일')
        return
    out = {}
    for ads in (True, False):
        for on, slots in ((False, 1), (True, 1), (True, 5)):
            p, d = run(on, ads, slots)
            key = ('광고 다 봄' if ads else '광고 안 봄') + (' · 2차 없음 (1.0.18)' if not on else f' · 2차 (연구 칸 {slots})')
            d.update(rift=p.rift, mul=round(p.u2mul(), 3), bmul=round(p.u2mul(True), 3), relics=sum(p.rlv(r['Id']) for r in REL))
            out[key] = d
            print(f"{key}: 30챕터 {d['ch30']}일 · 60챕터 {d['ch60']}일 · 100챕터 {d['ch100']}일 · 150챕터 {d['ch150']}일"
                  + (f" · 연구 전부 {d['res_done']}일 · 끝 화력 x{d['mul']:.2f} (보스 x{d['bmul']:.2f}) · 균열 Lv.{p.rift} · 유물 Lv 합 {d['relics']}" if on else ''))
    json.dump(out, io.open(os.path.join(ROOT, 'tools', '_update2_balance.json'), 'w', encoding='utf-8'), ensure_ascii=False, default=float, indent=1)


if __name__ == '__main__':
    main()

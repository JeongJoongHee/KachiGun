# -*- coding: utf-8 -*-
"""11-20 2차 업데이트 밸런스 영향 재기 (조정 안 함 — 사용자 규칙: 시스템 먼저, 밸런스는 마지막)
friend_balance.py(1차 업데이트까지) 위에 시너지 · 도감 RP → 연구 · 차원 균열 파편 → 유물을 [대략] 더해 150챕터 날을 비교.
사용: PYTHONUTF8=1 python tools/update2_balance.py      → 표 출력 + tools/_update2_balance.json

가정 ([대략] — 게임 코드 식을 줄인 것):
 - 시너지(8-1~): 전술 분대 공격력 +15% (아무 탄종 3개 · 왕관이 있으면 x배율)
 - 도감: 일반 좀비는 그날 처치(Kills_Quota x Horde_Mul)를 그 챕터까지 나온 일반 종류에 똑같이 나눔 · 보스는 보스 처치(스테이지 · 친구 던전 · 보스 던전 · 균열)를 9종에 나눔
         단계를 넘으면 RP (15-1 부터 받음) → 치명타 훈련 · 치명타 증폭 → 연쇄 번개 → 보스 처형 → 연쇄 폭발 순으로 가장 싼 것부터
 - 연구 효과: 치명타 평균 배율 · 연쇄 번개 = 일반 좀비에 +확률 x 0.8 x 3마리 · 보스 처형 = 보스 마지막 15% 를 빠르게 · 연쇄 폭발 = 일반 +확률 x 0.15 x 2마리
 - 차원 균열(30-1~): 하루 무료 2 (+광고 2 · 광고 파편 x2) · 이길 수 있는 가장 높은 단계 (잡졸 20 + 엘리트 5 x4 + 보스 체력 ≤ 분대 DPS x 60초 x 0.85)
         파편 = 60 + 10 x (단계-1) · 5단계마다 첫 돌파 900 · 유물 소환 100 파편 (전설 확률은 천장 30회 포함 약 10.4%)
 - 유물: 조각 기댓값으로 레벨 · 보유 효과 Lv 합 x 2% · 장착(2/3/4칸)은 무한의 탄창 · 용의 심장 · 송곳니 · 왕관 · 광전사의 뿔 중 이득이 큰 것
"""
import io, json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balance_sim as B
import friend_balance as FB

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
HORDE = B.cfg('Horde_Mul', 3.5)
ZM = B.rd('Zombie_Master'); RES = {r['Id']: r for r in B.rd('Research_Tree')}; REL = B.rd('Relic_Master')
CODEX = B.rd('Zombie_Codex')
NORMAL = [z for z in ZM if z['Role'] != '보스전용']
TIER = {t: [r for r in CODEX if r['Role_Type'] == t] for t in ('Normal', 'Boss')}
RNEED = [0] + [int(r['Need_Pieces']) for r in sorted(B.rd('Relic_Level'), key=lambda r: r['Lv'])][1:]
GRATE = {'Rare': 0.6 - 0.004, 'Epic': 0.3, 'Legend': 0.104}   # 천장 포함 전설 약 10.4%


def rcost(r, lv): return round(r['Cost_Base'] + (r['Cost_Max'] - r['Cost_Base']) * (lv - 1) / max(1, r['Max_Lv'] - 1))
def rval(r, lv): return 0 if lv <= 0 else r['Val_Base'] + r['Val_Per_Lv'] * (lv - 1)
def lvl(r, lv, which=1):
    if lv <= 0: return 0
    a, b = (r['Val_Lv1'], r['Val_Lv10']) if which == 1 else (r['Val2_Lv1'], r['Val2_Lv10'])
    return a + (b - a) * (lv - 1) / 9


class U2(FB.FP):
    def __init__(s, on=True, **kw):
        super().__init__(*FB.friends_table(), **kw)
        s.on = on
        s.zk = {z['Id']: 0.0 for z in ZM}; s.zc = {z['Id']: 0 for z in ZM}
        s.rp = 0; s.res = {k: 0 for k in RES}
        s.rift = 0; s.shards = 0.0; s.copies = {r['Id']: 0.0 for r in REL}
        s.kill0 = 0.0; s.boss0 = 0
        s.u2log = []

    # ---------- 합친 배율 ----------
    def rlv(s, rid):
        c = s.copies[rid]
        if c < 1: return 0
        lv, p = 1, c - 1
        while lv < 10 and p + 1e-9 >= RNEED[lv]: p -= RNEED[lv]; lv += 1
        return lv

    def equipped(s):
        n = 2 + (s.rift >= 5) + (s.rift >= 15)
        cand = []
        for r in REL:
            lv = s.rlv(r['Id'])
            if lv <= 0: continue
            k = r['Effect_Key']; v = lvl(r, lv)
            gain = {'Mag': 1 / max(1, round(v)), 'Dragon': v / 100 / 8, 'Crit': v / 100 * 1.0, 'Crown': 0.15 * (v - 1) / 1.15, 'Horn': 0.25 * v / 100}.get(k, 0)
            cand.append((gain, k, v))
        cand.sort(reverse=True)
        return {k: v for g, k, v in cand[:n] if g > 0}

    def u2mul(s, boss=False):
        if not s.on or s.stage < 35: return 1.0
        eq = s.equipped()
        syn = 1 + 0.15 * eq.get('Crown', 1)
        own = 1 + 0.02 * sum(s.rlv(r['Id']) for r in REL)
        cc = min(1, (rval(RES['res_crit_rate'], s.res['res_crit_rate']) + eq.get('Crit', 0)) / 100)
        cm = (150 + rval(RES['res_crit_dmg'], s.res['res_crit_dmg'])) / 100
        m = syn * own * (1 + cc * (cm - 1))
        m *= 1 + 1 / max(1, round(eq['Mag'])) if 'Mag' in eq else 1
        m *= 1 + eq.get('Dragon', 0) / 100 / 8
        if boss:
            e = rval(RES['res_exec'], s.res['res_exec']) / 100
            m *= 1 / (0.85 + 0.15 / (1 + e))
            m *= 1 + eq.get('Horn', 0) / 100 * 0.5
        else:
            m *= 1 + rval(RES['res_chain'], s.res['res_chain']) / 100 * 0.8 * 3 + rval(RES['res_corpse'], s.res['res_corpse']) / 100 * 0.15 * 2
        return m

    def dps(s, boss=False): return super().dps(boss) * s.u2mul(boss)

    # ---------- 하루 ----------
    def daily(s):
        super().daily()
        if not s.on: return
        ch = s.stage // 5 + 1
        kills = (s.stat['kill'] - s.kill0) * HORDE; s.kill0 = s.stat['kill']
        avail = [z for z in NORMAL if z['MinChapter'] <= ch]
        for z in avail: s.zk[z['Id']] += kills / len(avail)
        bk = (s.stat['boss'] - s.boss0) + (int(B.cfg('FriendDgn_Tickets', 2)) + (3 if s.ads else 0)) * 3 * (s.stage >= 5) + (s.stage >= 145) * (2 + 2 * s.ads)
        s.boss0 = s.stat['boss']
        for z in ZM:
            if z['Role'] == '보스전용': s.zk[z['Id']] += bk / 9
        if s.stage >= 70:
            for z in ZM:
                t = TIER['Boss' if z['Role'] == '보스전용' else 'Normal']
                while s.zc[z['Id']] < len(t) and s.zk[z['Id']] >= t[s.zc[z['Id']]]['Kill_Target']:
                    s.rp += t[s.zc[z['Id']]]['Reward_RP']; s.gems += t[s.zc[z['Id']]]['Reward_Gems']; s.zc[z['Id']] += 1
            order = ['res_crit_rate', 'res_crit_dmg', 'res_chain', 'res_exec', 'res_corpse']
            while True:
                best = None
                for k in order:
                    r = RES[k]
                    if s.res[k] >= r['Max_Lv']: continue
                    c = rcost(r, s.res[k] + 1)
                    if best is None or c < best[1]: best = (k, c)
                if best is None or s.rp < best[1]: break
                s.rp -= best[1]; s.res[best[0]] += 1
        if s.stage >= 145:
            runs = 2 + (2 if s.ads else 0)
            for _ in range(runs):
                L = s.rift + 1
                idx = (int(B.cfg('Rift_Ch_Base', 28)) + 2 * L - 1) * 5
                hp = s.stage_row(idx)['Base_Zombie_HP']; br = s.stage_row(idx // 5 * 5 + 4)
                bhp = hp * (br['Boss_HP'] / br['Base_Zombie_HP'])
                need = 20 * hp + 5 * hp * 4 + bhp
                if s.dps(False) * 60 * 0.85 >= need:
                    s.rift = L
                    if L % 5 == 0: s.shards += 900; s.gems += 300
                else: L = s.rift
                if L > 0: s.shards += (60 + 10 * (L - 1)) * (2 if s.ads else 1)
            pulls = int(s.shards // 100); s.shards -= pulls * 100
            for r in REL:
                n = sum(1 for x in REL if x['Grade'] == r['Grade'])
                s.copies[r['Id']] += pulls * GRATE[r['Grade']] / n
        s.u2log.append((s.day, ch, s.rp, dict(s.res), s.rift, round(s.u2mul(), 3), round(s.u2mul(True), 3)))


def run(on, ads):
    p = U2(on=on, ads=ads)
    log = p.run(max_days=2500, until=750)
    c = lambda n: next((v['day'] for k, v in sorted(log.items()) if k >= n), None)
    return p, dict(ch30=c(30), ch60=c(60), ch100=c(100), ch150=c(150))


def main():
    out = {}
    for ads in (True, False):
        for on in (False, True):
            p, d = run(on, ads)
            key = ('광고 다 봄' if ads else '광고 안 봄') + (' · 2차 있음' if on else ' · 2차 없음 (1.0.18)')
            d.update(rift=p.rift, rp=p.rp, res=p.res, mul=p.u2mul(), bmul=p.u2mul(True), relics=sum(p.rlv(r['Id']) for r in REL))
            out[key] = d
            print(f"{key}: 30챕터 {d['ch30']}일 · 60챕터 {d['ch60']}일 · 100챕터 {d['ch100']}일 · 150챕터 {d['ch150']}일"
                  + (f" · 끝 화력 x{d['mul']:.2f} (보스 x{d['bmul']:.2f}) · 균열 Lv.{p.rift} · 유물 Lv 합 {d['relics']}" if on else ''))
    json.dump(out, io.open(os.path.join(ROOT, 'tools', '_update2_balance.json'), 'w', encoding='utf-8'), ensure_ascii=False, default=float, indent=1)


if __name__ == '__main__':
    main()

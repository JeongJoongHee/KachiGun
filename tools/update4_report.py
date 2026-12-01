# -*- coding: utf-8 -*-
"""12-01 4차 업데이트 적용 보고 → 4차_업데이트_적용.html (키 kachigun-update4-1201 · 캡처 4차_업데이트_적용_그림/)
사용: PYTHONUTF8=1 python tools/update4_report.py <캡처 폴더(Logs/PlayTest)> <밸런스 로그(SURV 줄)>"""
import html, io, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
import survival_1201 as S, speech_1201 as SP

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMG = os.path.join(ROOT, '4차_업데이트_적용_그림')
E = html.escape
SHOTS = [('30a_surv_lobby', '로비 (아래 6버튼 [생존])'), ('30c_surv_battle', '전투 · 위쪽 표시'), ('30d_surv_buff', '레벨업 3택1 (멈춤)'), ('30e_surv_build', '내 빌드 · 기믹 설명'), ('30f_surv_allbuffs_1', '궁극 진화 (레이저 · 관통 · 미사일)'),
         ('30i_surv_boss', '지배자 공성 충격파'), ('30g_surv_win', '돌파 → 영구 능력치'), ('30k_surv_conquer', '구역 5/5 정복 보상'), ('30l_surv_lose', '본진 붕괴'), ('en/01d_surv_lobby', '영어 로비'), ('en/01f_surv_buff', '영어 레벨업')]


def fb(i, label): return f'<ul class="todo sec-fb"><li data-id="sec-{i}"><label><input type="checkbox"><span><span class="t">{label}</span></span></label></li></ul>'


def item(i, t, m): return f'<li data-id="{i}"><label><input type="checkbox"><span><span class="t">{t}</span><div class="meta">{m}</div></span></label></li>'


def main():
    src, log = sys.argv[1], sys.argv[2]
    os.makedirs(IMG, exist_ok=True)
    figs = ''
    for n, cap in SHOTS:
        p = os.path.join(src, n + '.png')
        if not os.path.exists(p): print('없음', p); continue
        o = n.replace('/', '_') + '.jpg'
        Image.open(p).convert('RGB').resize((540, 1170), Image.LANCZOS).save(os.path.join(IMG, o), quality=86)
        figs += f'<figure><a href="4차_업데이트_적용_그림/{o}" target="_blank"><img src="4차_업데이트_적용_그림/{o}" alt=""></a><figcaption>{cap}</figcaption></figure>'
    # 밸런스
    rows = {}
    for l in io.open(log, encoding='utf-8', errors='ignore'):
        m = re.match(r'\[SURV\] (\S+) (\S+) x(\S+) (\w+) win (\d+)/(\d+) lv (\S+) time (\S+) base', l)
        if m: rows.setdefault((m[1], m[2]), {})[(m[3], m[4])] = (int(m[5]), int(m[6]), float(m[7]), float(m[8]))
    KO = {'missile': '미사일', 'laser': '레이저', 'pierce': '관통', 'single': '단발', 'fast': '속사', 'shotgun': '산탄'}
    bal, total = '', {}
    for (st, ld), d in rows.items():
        c = ''
        for r in ('1.20', '0.75', '0.45'):
            for pol in ('smart', 'random'):
                v = d.get((r, pol))
                c += f'<td>{v[0]}/{v[1]}<div class="mut">Lv.{v[2]:.0f} · {v[3]:.0f}초</div></td>' if v else '<td>-</td>'
                if v: t = total.setdefault((r, pol), [0, 0]); t[0] += v[0]; t[1] += v[1]
        bal += f'<tr><td>{st}</td><td>{" · ".join(KO[x] for x in ld.split("|"))}</td>{c}</tr>'
    bal += '<tr><th colspan="2">이긴 비율</th>' + ''.join(f'<th>{100 * total[(r, p)][0] / max(1, total[(r, p)][1]):.0f}%</th>' if (r, p) in total else '<th>-</th>' for r in ('1.20', '0.75', '0.45') for p in ('smart', 'random')) + '</tr>'
    sup, st = S.stats()
    supt = ''.join(f'<tr><td>{n}</td><td>{sup[k]:.1f}%</td><td>{sup[k] * .7:.1f}%</td></tr>' for k, n in (('Atk', '공격력'), ('Spd', '공격속도'), ('Gold', '골드 획득량'), ('Boss', '보스 피해')))
    zone = ''
    for i, c in enumerate(S.CONCEPTS):
        g = next(x for x in S.GIMMICKS if x[0] == c[5])
        zone += (f'<tr><td>{c[0]}</td><td class="l"><b>{c[1]}</b> ({c[3]})</td><td>{S.chapter(c[0], 0)} ~ {S.chapter(c[0], 4)}</td><td class="l">{E(g[2])} — {E(g[4])}</td>'
                 f'<td>+{st["Atk"][i]}</td><td>+{st["Gold"][i]}</td><td>+{st["Spd"][i]}</td><td>{"치피 +%d" % st["Crit"][c[0]] if c[0] % 2 else "본진 +%d" % st["Base"][c[0]]}</td><td>+{st["Boss"][i]}</td><td>+{st["ClearAtk"][i]} · 다이아 {S.CLEAR_GEMS[i]}</td></tr>')
    sp = ''
    for i, (name, talks) in enumerate(SP.CONCEPTS, 1):
        def line(talk):
            rest = talk[1:]
            if rest and isinstance(rest[0], list): return E(talk[0][0]) + ' → ' + ' / '.join(E(c[0][0]) for c in rest)
            return ' → '.join(E(x[0]) for x in talk)
        sp += item(f'sp-{i:02d}', f'{i}. {name}', '<br>'.join(line(t) for t in talks))
    css = re.search(r'<style>(.*?)</style>', io.open(os.path.join(ROOT, '전투력_균열소탕_적용.html'), encoding='utf-8').read(), re.S).group(1)
    js = io.open(os.path.join(ROOT, '전투력_균열소탕_적용.html'), encoding='utf-8').read()
    js = js[js.index("// 저장 형식"):js.rindex('</script>')].replace('kachigun-power-1130', 'kachigun-update4-1201').replace('전투력_균열소탕_적용.html', '4차_업데이트_적용.html')
    doc = f'''<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>4차 업데이트 적용</title><style>{css}
.sec-fb li{{padding:8px 12px!important}} .sec-fb .t{{font-size:14px;font-weight:400}} summary{{cursor:pointer;font-weight:700}}</style></head><body><main>
<h1>4차 업데이트 적용 — 생존의 던전 · 빨간 점 · 던전 좀비 · 대사 30컨셉</h1>
<p class="mut">2026-12-01 · 카치건 · 기획서(생존의_던전_기획서)와 의견 칸 7개 반영 · 자동 시험 595줄 오류 0 · 영어 화면 오류 0 · AAB 는 아직 안 구움</p>
<div class="box warn"><b>제 해석 (다르면 의견 칸에)</b><ul>
<li><b>"보급품의 70%"</b> = 상점 보급품 25종을 다 모은 능력치 합의 70% (공격력 · 공속 · 골드 · 보스 피해 각각). 치명타 피해 +45% · 본진 체력 +47% 는 보급품에 없어 기획서 값 그대로.</li>
<li><b>"하루 최대 2회 + 광고 1회"</b> = 무료 2 + 광고 1, 모두 3번. 지거나 포기해도 안 돌아옴(다른 던전과 같음). 이미 깬 스테이지도 입장을 쓰므로 들어가기 전에 한 번 물어봄.</li>
<li><b>"10-5 = 200 정도"</b> = 10-5 기준 챕터 200. 구역마다 +17챕터쯤, 서브마다 +0/3/7/10/14.</li>
<li><b>레드닷</b> = 창을 열면 그 점이 꺼지고, 새 까닭(다음 날 입장 · 새 보상)이 생기면 다시 켜짐. 탭 점은 그 탭을 봐야 꺼짐. 기록은 기기에만 저장.</li>
<li><b>대사 전체 수정</b> = 카피바라가 먼저 하는 말과 받아치기를 모두 새로. 보스가 하는 말과 직접 정해 주신 8줄(껄껄껄! · 우닫다다다닫 · 배고프당! · 고되다. 고돼! · 카피바라는 귀엽다!! · 조금 더 힘을 내! · ㅇㅋ 기달! · 좀비다! 잠시 멈춰!)은 남김.</li>
<li><b>분기 하나만</b>: 한 탄종에서 Tier 2 A 를 고르면 그 판엔 B 가 안 나옴.</li>
<li><b>기획서에 없던 것 하나</b>: 폭발 · 레이저 · 관통으로 같이 맞는 두 번째 좀비부터 피해 x0.22 (<code>Surv_Aoe_Mul</code>, 생존에서만). 자동 플레이에서 미사일 · 레이저가 있으면 권장의 45% 로 아무거나 골라도 거의 다 이겨서 넣었습니다. 1 로 바꾸면 꺼집니다.</li>
</ul></div>
<div id="bar"><span id="stat" class="mut"></span></div>
<h2>1. 생존의 던전 화면</h2><div class="shots">{figs}</div>{fb('shots', '화면 확인')}
<h2>2. 구역 10 · 스테이지 50</h2>
<div class="tw"><table><tr><th>구역</th><th>이름 (속성)</th><th>기준 챕터</th><th>기믹</th><th>X-1 공격%</th><th>X-2 골드%</th><th>X-3 공속%</th><th>X-4</th><th>X-5 보스%</th><th>5/5 정복 (공격%)</th></tr>{zone}</table></div>
<p class="mut">X-5 첫 돌파 다이아 200~600 (합 3,300) · 정복 보상 다이아 합 4,600 · 해금 30-1 · 버프 67종(탄종 36 · 공용 6 · 본진 5 · 파훼 20)</p>
<div class="tw"><table><tr><th>영구 능력치</th><th>보급품 25종 합</th><th>생존 다 깨면 (70%)</th></tr>{supt}</table></div>{fb('stage', '구역 · 영구 능력치 확인')}
<h2>3. 밸런스 재 본 값 (조정은 마지막에)</h2>
<div class="box warn"><b>성장 기간이 짧아집니다</b> (시뮬레이터, 150챕터 도착):
<div class="tw"><table><tr><th></th><th>지금</th><th>생존의 던전 넣은 뒤</th><th>그때 깬 스테이지</th></tr><tr><td>광고 다 봄</td><td>94일</td><td><b>69일</b></td><td>35 / 50</td></tr><tr><td>광고 안 봄</td><td>399일</td><td><b>287일</b></td><td>35 / 50</td></tr></table></div>
보급품의 70% 는 공격 · 공속 · 보스를 곱하면 보스 피해가 약 x260 이라 큽니다(기획서 값은 x7.8). 이 폭이 크면 아래 결정 칸에 적어 주세요.</div>
<p>자동 플레이: 권장 전투력의 120% · 75% · 45% 로 맞추고, 카드를 잘 고른 판(파훼 · 궁극 먼저) / 아무거나 고른 판. 칸 = 이긴 판 / 한 판 (평균 레벨 · 시간). 적은 판수라 흐름만 보는 값입니다.</p>
<div class="box warn"><b>아직 안 맞는 것</b>: 범위 총알 조합(미사일 · 레이저 · 관통)은 카드를 잘 고르면 권장의 45% 로도 이깁니다 (기획 15~35%). 한 마리씩 맞히는 조합(단발 · 속사 · 산탄)은 권장의 120% 로도 지는 판이 있습니다 (기획 100%). 10구역은 예전 값으로만 쟀고(한 마리 조합이 첫 웨이브에 자주 짐) 마지막 값으로는 다시 안 쟀습니다. 밸런스는 시스템 확인 뒤 마지막에 조정하는 게 좋습니다.</div>
<div class="tw"><table><tr><th rowspan="2">스테이지</th><th rowspan="2">장착</th><th colspan="2">120%</th><th colspan="2">75%</th><th colspan="2">45%</th></tr><tr><th>잘 고름</th><th>아무거나</th><th>잘 고름</th><th>아무거나</th><th>잘 고름</th><th>아무거나</th></tr>{bal}</table></div>
<p class="mut">조절하는 곳(Config): <code>Surv_Hp_Mul</code> 전체 체력 · <code>Surv_Wave_Start</code>/<code>End</code> 첫·마지막 웨이브 · <code>Surv_Boss_Hp</code> · <code>Surv_Siege</code> 본진 피해 · <code>Surv_Aoe_Mul</code></p>{fb('balance', '밸런스 확인')}
<h2>4. 빨간 점 · 던전 좀비</h2><div class="box"><ul>
<li>빨간 점: 미션 · 상점(무료 탭) · 도전 · 총알(유물 탭) · 컬렉션(카피친구 · 도감 탭) · 던전(친구 · 균열 탭) · 보스 · 비밀던전 · 생존 · 이벤트(뽑기 · 미션 탭 · 일차) · 설정 모두 같은 규칙.</li>
<li>던전 좀비: 화면에 들어온 뒤엔 왼쪽 · 오른쪽 끝 안에 머묾 (도전 · 보스 · 친구 · 균열 · 생존 모두, 큰 보스는 몸 너비만큼 더 안쪽). 밀치기 60번 · 화면 밖에 놓기 시험 통과.</li></ul></div>{fb('dots', '빨간 점 · 좀비 확인')}
<h2>5. 카피바라 대사 — 컨셉 30개 (가끔 하는 말 60 + 받아치기)</h2>
<p class="mut">바꿀 컨셉은 의견 칸에. 최근에 나온 10개는 다시 안 나옵니다(<code>Speech_Recent</code>). 클리어 6 · 보스 등장 6 · 멈춤 4줄과 보스 말에 받아치기도 새로 썼습니다.</p>
<ul class="todo">{sp}</ul>
<h2>6. 확인 · 결정</h2><ul class="todo">
{item('u4-play', '에디터에서 직접 해 보기', '카치건 > 치트 창: [이 챕터로] 30 → [생존의 던전] 입장 +10 · 깬 것 +5 · 전투 중 [경험치 (레벨 업)]')}
{item('u4-stat', '영구 능력치 크기 (보급품의 70%)', '추천: 하루 3번 제한으로 50개를 다 깨는 데 최소 17일이 걸리니 일단 이대로 두고, 성장 기간(94 → 69일)이 너무 짧으면 비율을 낮춤. 도구의 RATIO 하나로 바뀜')}
{item('u4-aoe', '범위 피해 줄이기 (Surv_Aoe_Mul 0.22)', '추천: 유지. 빼면 미사일 · 레이저가 있을 때 거의 지지 않음')}
{item('u4-aab', '다음 AAB (24번 · 1.0.24)', '추천: 위 확인 뒤 업데이트 내용 4줄을 넣어 굽기. 세이브 판이 7 로 올라가 옛 판 앱은 클라우드에서 업데이트 안내를 받음')}
</ul></main><script>
(function(){{
  {js}</script></body></html>'''
    io.open(os.path.join(ROOT, '4차_업데이트_적용.html'), 'w', encoding='utf-8').write(doc)
    print('씀', len(rows), '줄 밸런스')


if __name__ == '__main__':
    main()

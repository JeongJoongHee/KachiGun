# -*- coding: utf-8 -*-
"""이벤트 1차 적용 결과 문서 → 이벤트/이벤트_1차_적용.html + 이벤트/적용_캡처/*.jpg
사용: PYTHONUTF8=1 python tools/event_1st_report.py <자동 시험 OK 줄 수> [캡처 폴더]
의견 읽기: PYTHONUTF8=1 python tools/todo_checks.py 이벤트/이벤트_1차_적용.html"""
import io, os, re, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAN = os.path.join(ROOT, '이벤트', '이벤트_1차_기획서.html')
OUT = os.path.join(ROOT, '이벤트', '이벤트_1차_적용.html')
CAP = os.path.join(ROOT, '이벤트', '적용_캡처')
KEY = 'kachigun-event1apply-1124b'   # 1차 의견(1124)을 반영한 판 — 체크·의견 칸을 비움
SHOTS = [
    ('50_event_hud', '전투 화면: 990원 · 폭탄 · SSS 랜덤 총알'), ('50b_event_hud_bossfarm', '반복 사냥 중 (보스 도전 버튼과 안 겹침)'), ('51_event_missions', '이벤트 미션 (누적)'), ('52_event_gacha', '뽑기통'),
    ('55_event_result10', '10회 뽑기 결과'), ('56_event_santa', '산타클로스 착용'), ('57_event_collection', '컬렉션: 이벤트 획득'),
    ('58_event_settle', '종료 정산'), ('en/11_event_rates', '확률 정보 (영어 화면)'),
    ('@tools/_preview/event_rewards', '보상 아이콘: 위 = 전 · 아래 = 새 그림'),
]


def shots(log):
    os.makedirs(CAP, exist_ok=True)
    out = []
    for name, cap in SHOTS:
        src = os.path.join(ROOT, name[1:] + '.png') if name.startswith('@') else os.path.join(log, name + '.png')   # @ = 프로젝트 기준 경로
        im = Image.open(src).convert('RGB')
        wide = name.startswith('@'); W = 1100 if wide else 432   # 미리보기 판은 한 줄 전체로
        im = im.resize((W, round(im.height * W / im.width)), Image.LANCZOS)
        fn = name.lstrip('@').replace('/', '_') + '.jpg'
        im.save(os.path.join(CAP, fn), quality=86, optimize=True)
        st = ' style="grid-column:1/-1"' if wide else ''
        out.append(f'<figure{st}><img src="적용_캡처/{fn}" alt="{cap}" loading="lazy"><figcaption>{cap}</figcaption></figure>')
    return '\n'.join(out)


def fb(i, title):
    return f'<ul class="todo sec-fb"><li data-id="sec-{i}"><label><input type="checkbox"><span>✎ [{title}] 확인 / 의견</span></label></li></ul>'


def main(ok, log):
    src = io.open(PLAN, encoding='utf-8').read()
    style = re.search(r'<style>(.*?)</style>', src, re.S).group(1)
    script = re.findall(r'<script>(.*?)</script>', src, re.S)[-1]
    script = script.replace('kachigun-event1-1124', KEY).replace('이벤트/이벤트_1차_기획서.html', '이벤트/이벤트_1차_적용.html')
    extra = '''
.shots{display:grid;grid-template-columns:repeat(auto-fill,minmax(200px,1fr));gap:14px;margin:12px 0}
.shots figure{margin:0;background:#fff;border:1px solid var(--line);border-radius:10px;padding:6px}
.shots img{width:100%;display:block;border-radius:6px}
.shots figcaption{font-size:13px;text-align:center;padding:6px 2px 2px;color:var(--acc2);font-weight:700}
.t{width:100%;border-collapse:collapse;background:#fff;font-size:14px;margin:10px 0}
.t th,.t td{border:1px solid var(--line);padding:7px 9px;text-align:left;vertical-align:top}
.t th{background:var(--soft);white-space:nowrap}
.rec{display:block;margin-top:3px;color:var(--mint);font-weight:700}
details{background:#fff;border:1px solid var(--line);border-radius:10px;padding:10px 14px;margin:14px 0}
summary{cursor:pointer;font-weight:700;color:var(--acc2)}
'''
    body = f'''
<header>
<h1>이벤트 1차 적용 결과: 크리스마스 산타 뽑기 (2차 의견 + 11-24 추가 요청 반영)</h1>
<p>추가 요청 3개(SSS 랜덤 총알 아이콘 · 산타/선물 상자 칸 제거 · 보상 아이콘 퀄업)까지 넣었습니다. 자동 시험 {ok}줄을 오류 없이 통과했고, 아직 폰과 스토어에는 나가지 않았습니다.</p>
<p><b>Unity에서 보는 법:</b> 재생하면 시작 전이어도 이벤트가 보입니다. <code>카치건 &gt; 치트 창</code> 아래쪽에서 이벤트 날짜를 넘기고 코인을 더할 수 있습니다. 이 미리 보기는 빌드에 들어가지 않습니다.</p>
</header>
<div id="bar"><span id="stat">체크 0 / 0 · 의견 0</span></div>

<h2>1. 확인할 것</h2>
<ul class="todo">
<li data-id="d2-period"><label><input type="checkbox"><span><b class="it">기간을 11-26 00:00 ~ 12-17 00:00으로 잡았습니다</b>"하루 당겨서"를 시작과 끝을 함께 당겨 21일을 유지하는 것으로 해석했습니다. 스토어 검토 시간을 생각하면 내일(11-25) 전에 제출해야 시작일에 맞출 가능성이 큽니다.<span class="rec">추천: 이 기간 유지 · 오늘 22번 AAB 제출</span></span></label></li>
<li data-id="d2-mine"><label><input type="checkbox"><span><b class="it">비밀던전 42번은 21일 하루도 빠짐없이 해야 채워집니다</b>비밀던전 티켓은 하루 2장이라 21일 동안 최대 42번입니다. 하루라도 빠지면 14일차 비밀던전 미션은 달성할 수 없습니다. 보스(하루 3장)와 친구 던전(무료 2 + 광고 3)은 여유가 있습니다.<span class="rec">추천: 비밀던전만 일차당 2번 (14일차 28번)</span></span></label></li>
</ul>

<h2>2. 게임 화면</h2>
<div class="shots">{shots(log)}</div>
{fb('screens2', '게임 화면')}

<h2>3. 이번에 바뀐 내용</h2>
<table class="t">
<tr><th>SSS 랜덤 총알 아이콘 (추가)</th><td>다이아 폭탄 오른쪽에 990원 아이콘과 같은 모양으로 넣었습니다. 아래 두 줄은 "SSS 랜덤 총알" · "2,900원"이고, 누르면 상점의 같은 상품(계정당 3번)을 바로 삽니다. 3번을 다 사면 아이콘이 사라집니다. 반복 사냥 중 [보스 도전] 버튼과 겹치지 않게 리본 대신 별 딱지("N번 남음")를 붙였고, 버튼이 보일 때만 조금 내려갑니다.</td></tr>
<tr><th>산타 · 선물 상자 칸 (추가)</th><td>미션 아래 두 칸을 뺐습니다. 상품은 이벤트 창의 대박 카드와 누적 보상에서 그대로 보입니다.</td></tr>
<tr><th>보상 아이콘 (추가)</th><td>뽑기 결과 · 누적 보상 · 대박 카드의 그림을 새로 그렸습니다. 골드 주머니/골드 상자 · 다이아 3알/다이아 주머니 · 파편 무더기 · 친구 카드(받은 친구 얼굴을 카드에 얹음) · 탄약 상자(랜덤 총알, 등급 글자) · 정해진 총알은 등급 색 메달 위에 총알 그림.</td></tr>
<tr><th>기간</th><td>한국 시간 2026-11-26 00:00 ~ 2026-12-17 00:00 (21일)</td></tr>
<tr><th>일차 열림</th><td>앞 일차를 다 깨지 않아도 하루에 한 일차씩 열립니다. 지난 일차의 미션은 언제든 받을 수 있습니다.</td></tr>
<tr><th>접속</th><td>이벤트 기간에 접속한 날 수로 셉니다. 3일을 접속했으면 1~3일차 접속 미션이 달성됩니다.</td></tr>
<tr><th>좀비 처치</th><td>일차당 2,000마리이고 열린 일차만큼만 쌓입니다. 늦게 시작해도 1일차부터 채웁니다.</td></tr>
<tr><th>던전 3종</th><td>누적 방식으로 1일차 3번, 2일차 6번, 3일차 9번 … 14일차 42번입니다. 나중에 던전이 열려도 1일차부터 달성됩니다.</td></tr>
<tr><th>뽑기</th><td>일반 캡슐의 총알을 <b>D등급</b> 16%로 고쳤습니다. 희귀 캡슐은 C등급 8% 그대로입니다.</td></tr>
<tr><th>코인 교환 한도</th><td>300개</td></tr>
<tr><th>아이콘</th><td>이벤트 = 자동강화 아래 · 990원과 다이아 폭탄 = 미션 오른쪽 가로</td></tr>
</table>
{fb('changes2', '바뀐 내용')}

<h2>4. 전체 의견</h2>
<ul class="todo"><li data-id="d2-etc"><label><input type="checkbox"><span><b class="it">추가로 고칠 점</b>화면 · 연출 · 수치에 대한 의견을 적어 주세요.</span></label></li></ul>

<details><summary>정해진 값 (지난 의견)</summary>
<table class="t">
<tr><th>코인</th><td>미션당 1개 · 광고 하루 1개 · 다이아 100 = 코인 1개 · 종료 때 남은 코인 1개 = 다이아 30</td></tr>
<tr><th>산타클로스</th><td>공격력 +80% · 공격속도 +40% · 금전 +20%</td></tr>
<tr><th>크리스마스 선물 상자</th><td>공격력 +10% · 속도 +2.5% · 금전 +5% · 보스 +2.5%</td></tr>
<tr><th>뽑기 확률</th><td>산타 0.5 · 상자 1.0 · 다이아 150 4.5 · 파편 60 6.0 · C 총알 8.0 · 다이아 40 18.0 · 친구 카드 2장 16.0 · D 총알 16.0 · 골드 상자 10.0 · 골드 주머니 20.0 (%)</td></tr>
<tr><th>누적 보상</th><td>30회 A 기본 · 70회 S 기본 · 150회 SS 기본 · 250회 SS 레이저 · 300회 산타 + 선물 상자</td></tr>
<tr><th>상품 칸</th><td>미션 아래 산타 · 선물 상자 칸 = 제거 (11-24 사용자 요청)</td></tr>
<tr><th>종료 뒤</th><td>안 가진 사람의 컬렉션은 이전 모양 · 달성하고 안 받은 미션과 누적 보상은 자동 지급</td></tr>
</table>
</details>
'''
    html = f'''<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>이벤트 1차 적용 결과</title>
<style>{style}{extra}</style></head>
<body><main>{body}
<script>{script}</script>
</main></body></html>
'''
    io.open(OUT, 'w', encoding='utf-8').write(html)
    print('문서:', OUT)


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else '?',
         sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, 'Kachi_Gun', 'Logs', 'PlayTest'))

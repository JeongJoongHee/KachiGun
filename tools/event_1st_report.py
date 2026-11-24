# -*- coding: utf-8 -*-
"""이벤트 1차 적용 결과 문서 → 이벤트/이벤트_1차_적용.html + 이벤트/적용_캡처/*.jpg
사용: PYTHONUTF8=1 python tools/event_1st_report.py <자동 시험 OK 줄 수>
의견 읽기: PYTHONUTF8=1 python tools/todo_checks.py 이벤트/이벤트_1차_적용.html"""
import io, os, re, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAN = os.path.join(ROOT, '이벤트', '이벤트_1차_기획서.html')
OUT = os.path.join(ROOT, '이벤트', '이벤트_1차_적용.html')
CAP = os.path.join(ROOT, '이벤트', '적용_캡처')
LOG = os.path.join(ROOT, 'Kachi_Gun', 'Logs', 'PlayTest')
KEY = 'kachigun-event1apply-1124'
SHOTS = [
    ('50_event_hud', '전투 화면: 미션 아래 가로 줄'), ('52_event_gacha', '뽑기통'), ('51_event_missions', '이벤트 미션'),
    ('55_event_result10', '10회 뽑기 결과'), ('56_event_santa', '산타클로스 착용'), ('57_event_collection', '컬렉션: 이벤트 획득'),
    ('58_event_settle', '종료 정산'), ('en/11_event_rates', '확률 정보 (영어 화면)'),
]


def shots():
    os.makedirs(CAP, exist_ok=True)
    out = []
    for name, cap in SHOTS:
        im = Image.open(os.path.join(LOG, name + '.png')).convert('RGB')
        im = im.resize((432, round(im.height * 432 / im.width)), Image.LANCZOS)
        fn = name.replace('/', '_') + '.jpg'
        im.save(os.path.join(CAP, fn), quality=86, optimize=True)
        out.append(f'<figure><img src="적용_캡처/{fn}" alt="{cap}" loading="lazy"><figcaption>{cap}</figcaption></figure>')
    return '\n'.join(out)


def fb(i, title):
    return f'<ul class="todo sec-fb"><li data-id="sec-{i}"><label><input type="checkbox"><span>✎ [{title}] 확인 / 의견</span></label></li></ul>'


def main(ok):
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
'''
    body = f'''
<header>
<h1>이벤트 1차 적용 결과: 크리스마스 산타 뽑기</h1>
<p>기획서와 의견 15개를 게임에 넣었습니다. 자동 시험 {ok}줄을 오류 없이 통과했고, 아직 폰과 스토어에는 나가지 않았습니다.</p>
</header>
<div id="bar"><span id="stat">체크 0 / 0 · 의견 0</span></div>

<h2>1. 먼저 정할 것</h2>
<ul class="todo">
<li data-id="d-release"><label><input type="checkbox"><span><b class="it">언제 출시할까요? (이벤트 시작 11-27 00:00)</b>이벤트는 앱 안에 들어 있어 22번 빌드가 스토어에 나가야 보입니다. 구글 검토가 늦으면 시작일에 못 볼 수 있고, 종료일(12-18 00:00)은 그대로입니다.<span class="rec">추천: 오늘 22번 AAB를 굽고 내부 테스트 후 바로 프로덕션 제출</span></span></label></li>
<li data-id="d-lock"><label><input type="checkbox"><span><b class="it">던전이 안 열린 유저의 미션은 어떻게 할까요?</b>지금은 5개를 다 받아야 다음 일차가 열립니다. 친구 던전 2-1, 비밀던전 4-1, 보스 던전 10-1 전의 유저는 1일차에서 멈춥니다.<span class="rec">추천: 아직 안 열린 던전 미션은 달성으로 처리</span></span></label></li>
<li data-id="d-bullet"><label><input type="checkbox"><span><b class="it">일반 캡슐 B 총알 16% · 희귀 캡슐 C 총알 8%가 맞나요?</b>의견대로 넣었습니다. 게임에서는 B가 C보다 높은 등급이라, 일반 캡슐이 희귀 캡슐보다 좋은 총알을 더 자주 줍니다.<span class="rec">추천: 의도한 값이면 그대로, 아니면 표의 두 줄만 바꿈</span></span></label></li>
<li data-id="d-limit"><label><input type="checkbox"><span><b class="it">다이아 → 코인 교환 한도 250개로 둘까요?</b>의견에 한도가 없어 기획서의 250개를 넣었습니다. 미션 70 + 광고 21 = 무료 91코인이고, 300회까지 남은 209코인은 다이아 20,900입니다.<span class="rec">추천: 250개 유지 (0으로 바꾸면 제한 없음)</span></span></label></li>
</ul>

<h2>2. 게임 화면</h2>
<div class="shots">{shots()}</div>
{fb('screens', '게임 화면')}

<h2>3. 적용한 값</h2>
<table class="t">
<tr><th>기간</th><td>한국 시간 2026-11-27 00:00 ~ 2026-12-18 00:00 (21일)</td></tr>
<tr><th>미션</th><td>1~14일차, 하루 5개 · 접속 / 좀비 2,000마리 / 비밀던전 2회 / 보스 던전 2회 / 친구 던전 2회 · 미션당 코인 1개</td></tr>
<tr><th>코인</th><td>광고 하루 1개 · 다이아 100 = 코인 1개 · 종료 때 남은 코인 1개 = 다이아 30</td></tr>
<tr><th>산타클로스</th><td>공격력 +80% · 공격속도 +40% · 금전 +20%</td></tr>
<tr><th>크리스마스 선물 상자</th><td>공격력 +10% · 속도 +2.5% · 금전 +5% · 보스 +2.5%</td></tr>
<tr><th>뽑기 확률</th><td>산타 0.5 · 상자 1.0 · 다이아 150 4.5 · 파편 60 6.0 · C 총알 8.0 · 다이아 40 18.0 · 친구 카드 2장 16.0 · B 총알 16.0 · 골드 상자 10.0 · 골드 주머니 20.0 (%)</td></tr>
<tr><th>누적 보상</th><td>30회 A 기본 · 70회 S 기본 · 150회 SS 기본 · 250회 SS 레이저 · 300회 산타 + 선물 상자</td></tr>
</table>
<p>값은 <code>Kachi_Gun/Table/Event.xlsx</code>에서 바꿀 수 있습니다.</p>
{fb('values', '적용한 값')}

<h2>4. 의견을 이렇게 해석했습니다</h2>
<table class="t">
<tr><th>미션 아이콘 밑 이벤트 상품 가로 배치</th><td>미션 아래 한 줄에 [이벤트] [산타클로스] [선물 상자]를 놓았습니다. 어느 것을 눌러도 이벤트 창이 열립니다.</td></tr>
<tr><th>코스튬 UI는 이벤트 기간만</th><td>기간 중에는 "이벤트 획득"으로 보입니다. 끝나면 안 가진 사람의 목록에서 사라지고, 가진 사람은 그대로 보유합니다.</td></tr>
<tr><th>개봉 효과</th><td>시안의 방사형 줄무늬 빛은 욱일기처럼 보일 수 있어 둥근 빛으로 바꿨습니다.</td></tr>
<tr><th>종료 때 안 받은 보상</th><td>달성하고 안 받은 미션과 누적 보상은 자동으로 넣어 줍니다. 미션 코인은 다이아 30으로 정산됩니다.</td></tr>
</table>
{fb('reading', '해석')}

<h2>5. 전체 의견</h2>
<ul class="todo"><li data-id="d-etc"><label><input type="checkbox"><span><b class="it">추가로 고칠 점</b>화면 · 연출 · 수치에 대한 의견을 적어 주세요.</span></label></li></ul>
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
    main(sys.argv[1] if len(sys.argv) > 1 else '?')

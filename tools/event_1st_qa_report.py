# -*- coding: utf-8 -*-
"""이벤트 1차 결함 검증 문서 → 이벤트/이벤트_1차_결함검증.html + 이벤트/결함검증_캡처/*.jpg
사용: PYTHONUTF8=1 python tools/event_1st_qa_report.py <자동 시험 OK 줄 수> [캡처 폴더]
의견 읽기: PYTHONUTF8=1 python tools/todo_checks.py 이벤트/이벤트_1차_결함검증.html"""
import io, os, re, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAN = os.path.join(ROOT, '이벤트', '이벤트_1차_기획서.html')
OUT = os.path.join(ROOT, '이벤트', '이벤트_1차_결함검증.html')
CAP = os.path.join(ROOT, '이벤트', '결함검증_캡처')
KEY = 'kachigun-event1qa-1124'
SHOTS = [
    ('54_event_result1', '1회 뽑기 결과 (커밋 뒤 바뀐 결과 창)'), ('55_event_result10', '10회 뽑기 결과'),
    ('58_event_settle', '끝난 뒤 정산 안내'), ('en/11_event_rates', '확률 정보 (영어 화면)'),
]

# (검사, 결과) — 코드를 읽고 시험으로 확인한 것
CHECKED = [
    ('기간', '한국 시간 11-25 00:00 ~ 12-16 00:00 (21일, 11-24 밤 하루 당김). 폰의 시간대 설정과 상관없이 같은 순간에 열리고 닫힙니다. 시작 1초 전 · 시작 순간 · 끝 1초 전 · 끝을 시험으로 확인했습니다.'),
    ('뽑기 확률', '표 10줄의 합이 정확히 100%이고, 2,000칸으로 나눠 뽑으면 표와 같은 수가 나옵니다. 경계값 0과 1.0(Unity 난수의 최댓값)도 오류 없이 첫 줄 · 마지막 줄로 갑니다.'),
    ('보상 먼저 저장', '코인을 빼고 보상을 넣은 뒤 바로 저장하고, 연출은 보여 주기만 합니다. 연출 중에 창을 닫거나 앱이 꺼져도 받은 것은 남습니다.'),
    ('미션 5종', '접속(접속한 날 수) · 처치(열린 일차 x 2,000까지만) · 던전 3종(입장 · 소탕 모두 +1, 누적)이 모두 맞게 쌓입니다. 같은 미션은 두 번 못 받고, 안 열린 일차는 못 받습니다.'),
    ('누적 보상', '30 · 70 · 150 · 250 · 300회 보상은 한 번씩만 받습니다. 300회 산타 · 선물 상자를 이미 가졌으면 다이아 1,500 · 1,000으로 바뀝니다.'),
    ('코인 수급', '광고 코인 하루 1번(다음 날 다시) · 다이아 100 = 코인 1 · 교환 한도 300개 · 다이아가 모자라면 교환 안 됨.'),
    ('꽉 찬 인벤토리', '장착 칸과 인벤토리가 모두 차 있어도 뽑은 총알은 기다림 칸에 들어가고, 빈 칸이 생기면 들어갑니다 (잃지 않음).'),
    ('안 열린 콘텐츠', '1-2에서 시작한 사람처럼 유물 · 친구 던전이 아직 잠겨 있으면 파편은 다이아 80, 친구 카드는 다이아 50으로 바뀝니다.'),
    ('끝난 뒤 정산', '달성하고 안 받은 미션 → 코인, 안 받은 누적 보상 → 지급, 남은 코인 1개 = 다이아 30. 한 번만 하고, 안내 창은 전투 화면으로 돌아왔을 때 뜹니다.'),
    ('끝난 뒤 처음 설치', '이벤트가 끝난 뒤 처음 켠 사람에게는 이벤트 칸도 정산 창도 생기지 않습니다.'),
    ('컬렉션', '진행 중에는 산타 · 선물 상자가 "이벤트 획득"으로 보이고 다이아로는 못 삽니다. 끝난 뒤엔 가진 사람에게만 보입니다.'),
    ('세이브', '옛 세이브(이벤트 칸 없음)를 읽을 수 있고, 저장 · 읽기 뒤에도 값이 같습니다. 미션 줄 수가 바뀌어도 칸 길이를 맞춥니다.'),
    ('홈 화면', '이벤트 아이콘 = 자동강화 아래 · 990원 → 폭탄 → SSS 한 줄 · [보스 도전] 버튼과 안 겹침 · SSS 3번 사면 숨김.'),
    ('그림 · 글자', '이벤트 그림 파일이 모두 있고, 결과 창 글자(일반 · 희귀 · 대박 등)는 영어 번역이 있습니다. 영어 화면 시험도 오류 0입니다.'),
    ('던전 안', '던전 안에서는 이벤트 아이콘과 메뉴 줄이 숨겨져, 이벤트 창의 [바로가기]로 던전을 겹쳐 여는 길이 없습니다.'),
]


def shots(log):
    os.makedirs(CAP, exist_ok=True)
    out = []
    for name, cap in SHOTS:
        src = os.path.join(log, name + '.png')
        if not os.path.exists(src):
            continue
        im = Image.open(src).convert('RGB')
        W = 432
        im = im.resize((W, round(im.height * W / im.width)), Image.LANCZOS)
        fn = name.replace('/', '_') + '.jpg'
        im.save(os.path.join(CAP, fn), quality=86, optimize=True)
        out.append(f'<figure><img src="결함검증_캡처/{fn}" alt="{cap}" loading="lazy"><figcaption>{cap}</figcaption></figure>')
    return '\n'.join(out)


def fb(i, title):
    return f'<ul class="todo sec-fb"><li data-id="sec-{i}"><label><input type="checkbox"><span>✎ [{title}] 확인 / 의견</span></label></li></ul>'


def main(ok, log):
    src = io.open(PLAN, encoding='utf-8').read()
    style = re.search(r'<style>(.*?)</style>', src, re.S).group(1)
    script = re.findall(r'<script>(.*?)</script>', src, re.S)[-1]
    script = script.replace('kachigun-event1-1124', KEY).replace('이벤트/이벤트_1차_기획서.html', '이벤트/이벤트_1차_결함검증.html')
    extra = '''
.shots{display:grid;grid-template-columns:repeat(auto-fill,minmax(200px,1fr));gap:14px;margin:12px 0}
.shots figure{margin:0;background:#fff;border:1px solid var(--line);border-radius:10px;padding:6px}
.shots img{width:100%;display:block;border-radius:6px}
.shots figcaption{font-size:13px;text-align:center;padding:6px 2px 2px;color:var(--acc2);font-weight:700}
.t{width:100%;border-collapse:collapse;background:#fff;font-size:14px;margin:10px 0}
.t th,.t td{border:1px solid var(--line);padding:7px 9px;text-align:left;vertical-align:top}
.t th{background:var(--soft);white-space:nowrap}
.rec{display:block;margin-top:3px;color:var(--mint);font-weight:700}
.ok{color:#3f7d3a;font-weight:700}
details{background:#fff;border:1px solid var(--line);border-radius:10px;padding:10px 14px;margin:14px 0}
summary{cursor:pointer;font-weight:700;color:var(--acc2)}
'''
    rows = '\n'.join(f'<tr><th>{a}</th><td><span class="ok">통과</span> · {b}</td></tr>' for a, b in CHECKED)
    body = f'''
<header>
<h1>이벤트 1차 결함 검증: 크리스마스 산타 뽑기</h1>
<p>이벤트 코드 전체(기간 · 미션 · 뽑기 · 코인 · 누적 보상 · 정산 · 세이브 · 홈 화면)를 읽고 자동 시험으로 확인했습니다. <b>이벤트 결함 2개를 찾아 고쳤고</b>, 제보받은 도전 던전 결함(좀비가 화면 밖으로 나감)도 같이 고쳤습니다. 시험에 검사 6줄을 더해 자동 시험 {ok}줄이 모두 통과했고 영어 화면 시험도 실패 0입니다 (오류 칸에 잡힌 2줄은 시험용 복사본의 Unity 시작 메시지 — 셰이더 파일을 늦게 읽음 · 게임과 무관). 도전 던전 검사는 고치기 전 코드에서는 실패(화면 끝 밖 5.67)하는 것도 확인했습니다. 폰에서는 아직 확인하지 않았습니다.</p>
<p><b>먼저 정할 것:</b> 아래 1번입니다. 이벤트가 <b>11-25 00:00</b> 시작으로 당겨졌는데 22번 빌드는 그 시각까지 스토어에 나갈 수 없어서, 지금 값 그대로면 <b>14일차 비밀던전 42번은 아무도 달성할 수 없습니다.</b></p>
</header>
<div id="bar"><span id="stat">체크 0 / 0 · 의견 0</span></div>

<h2>1. 정할 것</h2>
<ul class="todo">
<li data-id="q-mine"><label><input type="checkbox"><span><b class="it">비밀던전 42번 = 여유 0일 · 22번이 11-25 00:00 뒤에 나가므로 지금은 아무도 못 채움</b>비밀던전 티켓은 하루 2장이라 21일 동안 딱 42번입니다. 이벤트는 11-25 00:00 에 시작하는데 22번 빌드는 스토어 검토 뒤에야 받을 수 있어서, 첫날 티켓 2장을 모두가 놓칩니다. 그러면 14일차 비밀던전 미션은 누구도 달성할 수 없습니다. 보스(하루 3장 · 여유 7일)와 친구 던전(하루 최대 5번)은 괜찮습니다.<span class="rec">추천: 비밀던전만 일차당 2번 (14일차 28번 · 여유 7일) — 표 Event_Mission 의 Target 칸 하나 · 22번을 올리기 전에 정하면 같은 번호로 다시 구워 드림</span></span></label></li>
<li data-id="q-build"><label><input type="checkbox"><span><b class="it">22번 AAB (1.0.22) 를 구웠습니다 · 기간 11-25 ~ 12-16 00:00</b>"11월 25일 시작"을 지난번처럼 21일을 유지하는 것으로 보고 끝도 12-16 00:00 (마지막 날 12-15)으로 당겼습니다. 이벤트는 표의 날짜에 열리므로, 빌드가 늦게 나가도 일차는 11-25부터 셉니다. 늦게 받은 사람도 처치 · 접속 · 보스 · 친구 미션은 따라잡을 수 있습니다.<span class="rec">끝을 12-17 00:00 으로 두고 싶으면(22일) 말씀해 주세요 — 표 한 칸 · 같은 번호로 다시 구움</span></span></label></li>
<li data-id="q-clock"><label><input type="checkbox"><span><b class="it">이벤트 시간은 폰 시계 기준입니다</b>폰 시계를 12-17 뒤로 돌리면 그 자리에서 정산되고, 시계를 되돌려도 다시 열리지 않습니다(지난번에 정한 동작이며 시험 줄도 있음). 시계를 앞으로 돌려 미션 일차를 미리 여는 것은 막지 않습니다. 던전 티켓 · 출석 같은 하루 단위 기능도 같은 방식이고, 게임에 서버 시간이 없습니다.<span class="rec">추천: 그대로 둠 (손해는 시계를 바꾼 본인만 · 다른 기능과 같은 방식)</span></span></label></li>
<li data-id="q-prob"><label><input type="checkbox"><span><b class="it">확률 정보에 "어떤 총알 · 어떤 친구"가 나오는 확률은 없습니다</b>다이아로 코인을 살 수 있어서 이 뽑기는 유료 확률형 상품입니다. 확률 정보 창에는 10가지 상품의 확률이 다 나오지만, "C등급 랜덤 총알"의 종류(6가지)와 "카피친구 랜덤 카드"의 친구별 확률은 나오지 않습니다. 상점의 SSS 랜덤 총알(2,900원)도 종류별 확률 창이 없습니다. 이것까지 표시해야 하는지는 법 조문을 공식 문서로 확인하지 못했습니다.<span class="rec">추천: 이벤트 확률 정보 창 아래와 상점 SSS 랜덤 총알에 "총알 종류별" 표를 더함 (친구 카드는 친구 던전 단계마다 달라서 "지금 단계 기준"으로) — 원하면 바로 넣겠습니다</span></span></label></li>
<li data-id="q-commit"><label><input type="checkbox"><span><b class="it">커밋 뒤(21:17~21:22)에 결과 창 모양과 보상 그림 9장이 다시 바뀌어 있습니다</b>제가 한 변경이 아닙니다(EventPopup.cs 결과 창 · tools/event_rewards_art.py · Art/Event/reward_*.png). 이번 시험과 <b>22번 AAB 는 이 바뀐 상태 그대로</b> 돌리고 구웠습니다(시험 통과). 그 변경은 커밋하지 않고 그대로 두어서, 지금 git 기록만으로는 22번과 똑같은 판을 다시 만들 수 없습니다.<span class="rec">추천: 직접 하신 변경이 맞으면 "커밋해 줘"라고 적어 주세요 — 22번과 git 기록이 맞게</span></span></label></li>
</ul>

<h2>2. 찾아서 고친 결함</h2>
<table class="t">
<tr><th>① 다이아로 바뀐 상품 그림</th><td><b>문제:</b> 유물 · 친구 던전이 아직 잠긴 사람(1-2에서 시작한 사람 대부분)이 파편 · 친구 카드를 뽑으면 다이아 80 · 50으로 바뀌는데, 그림은 늘 큰 다이아 주머니(1,000 기준)였습니다. 다이아 40은 알 3개, 다이아 50은 큰 주머니로 보여 앞뒤가 맞지 않았습니다. 친구 카드 16% · 파편 6%라 초반 사람은 자주 봅니다.<br><b>고침:</b> 실제로 받은 다이아 양으로 그림을 고릅니다. 80 · 50 = 다이아 알, 산타 겹침 1,500 · 선물 상자 겹침 1,000 = 주머니.</td></tr>
<tr><th>② 표에서 이벤트를 끄면 정산이 안 됨</th><td><b>문제:</b> 다음 빌드에서 Event_Config 의 Enabled 를 0 으로 바꾸면, 이벤트에 참여한 사람의 남은 코인 · 안 받은 미션 · 누적 보상이 정산되지 않고 다음 이벤트까지 묶였습니다. 다음 이벤트가 시작될 때도 코인만 다이아로 바뀌고 미션 · 누적 보상은 사라졌습니다.<br><b>고침:</b> 이벤트를 꺼도 참여한 세이브는 끝 시각이 지나면 똑같이 정산합니다. 아직 남는 주의점이 하나 있습니다. 다음 이벤트 때 Event_Config 줄을 <b>통째로 다른 이벤트로 바꾸면</b> 이번 이벤트를 정산하지 못한 사람은 코인만 다이아로 받습니다. 그래서 12-17 뒤 한동안은 이 줄을 그대로 두는 것이 안전합니다.</td></tr>
<tr><th>③ 도전 던전 좀비가 화면 밖으로 나감 (사용자 제보)</th><td><b>문제:</b> 도전 던전 좀비는 제자리에 서 있고 총에 맞을 때마다 오른쪽으로 조금씩 밀립니다. 밀릴 수 있는 오른쪽 한계가 일반 전투용 "좀비가 나오는 화면 밖 자리"(화면 끝 + 1.6칸)라서, 계속 맞으면 화면 밖까지 밀려 나갔습니다. 일반 전투 좀비는 다시 걸어 들어오지만, 던전 좀비는 걷지 않아 밖에 남았습니다. 쓰러질 때 미끄러지는 것도 같았습니다.<br><b>고침:</b> 제자리 좀비(도전 좀비 · 보스 던전 · 친구 던전 · 균열의 보스)는 화면 오른쪽 끝 0.8칸 안쪽(던전 좀비를 놓는 가장 먼 자리)에서 멈춥니다. 일반 전투의 나오는 자리와 후퇴 연출은 그대로입니다. 시험: 오른쪽 끝에 세운 도전 좀비를 40번 연달아 밀어도 화면 안에 있음.</td></tr>
</table>
{fb('fixed', '고친 결함')}

<h2>22번 출시 노트 (Play Console › 버전 › 이번 버전의 새로운 기능)</h2>
<pre id="rn" style="background:#fff;border:1px solid var(--line);border-radius:10px;padding:12px;white-space:pre-wrap;font-size:14px">&lt;ko-KR&gt;
- 크리스마스 이벤트 (11-25 ~ 12-15): 미션으로 코인을 모아 산타 뽑기! 산타클로스 코스튬 · 크리스마스 선물 상자
- 홈 화면에서 SSS 등급 랜덤 총알을 바로 살 수 있어요
- 도전 던전에서 좀비가 화면 밖으로 밀려나던 문제를 고쳤어요
&lt;/ko-KR&gt;
&lt;en-US&gt;
- Christmas Event (11/25 - 12/15): Collect coins from missions and pull the Santa gacha! Santa Claus costume · Christmas Gift Box
- Buy Random SSS Ammo right from the home screen
- Fixed zombies being pushed off screen in the Challenge dungeon
&lt;/en-US&gt;</pre>
<p><button onclick="navigator.clipboard.writeText(document.getElementById('rn').innerText);this.textContent='복사됨'">[복사]</button> · 파일: <code>Kachi_Gun/Builds/kachizombie-1.0.22-22.aab</code> (점검 통과 · versionCode 22)</p>
{fb('build22', '22번 빌드')}

<h2>3. 확인한 것 (문제 없음)</h2>
<table class="t">
{rows}
</table>
{fb('checked', '확인한 것')}

<h2>4. 화면</h2>
<div class="shots">{shots(log)}</div>
{fb('screens', '화면')}

<h2>5. 전체 의견</h2>
<ul class="todo"><li data-id="q-etc"><label><input type="checkbox"><span><b class="it">추가로 볼 점</b>폰에서 해 보고 이상한 점이 있으면 적어 주세요.</span></label></li></ul>

<details><summary>고치지 않은 작은 점 (영향이 아주 작음)</summary>
<table class="t">
<tr><th>끝나는 순간의 광고</th><td>12-17 00:00 직전에 광고 코인을 누르고 광고를 보는 사이 이벤트가 끝나면 코인을 주지 않습니다 (끝난 이벤트에 코인을 넣지 않으려고).</td></tr>
<tr><th>정산 뒤 기간 연장</th><td>이미 정산한 사람은 나중에 빌드에서 끝 날짜를 늘려도 다시 열리지 않습니다. 연장하려면 12-17 전에 나가는 빌드에서 바꿔야 합니다.</td></tr>
<tr><th>이벤트 아이콘 빨간 점</th><td>광고 코인이 남아 있으면 빨간 점이 켜져서, 하루 한 번 광고를 보기 전까지는 늘 켜져 있습니다 (지금까지의 설계 그대로).</td></tr>
<tr><th>뽑은 총알 · 무기 메뉴</th><td>총알 메뉴가 아직 잠긴 사람이 총알을 뽑으면 총알 메뉴가 열립니다. 상점에서 총알을 살 때와 같은 동작입니다.</td></tr>
</table>
</details>
'''
    html = f'''<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>이벤트 1차 결함 검증</title>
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

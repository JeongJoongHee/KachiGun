# -*- coding: utf-8 -*-
"""12-01 4차 의견 "카피바라 대사 전체 수정 - 컨셉 30개 정도로" → Speech.xlsx 를 새로 씀 (다시 돌려도 같음)
  컨셉 30개 x 대화 2개(가끔 대사 60 + 받아치기) · 스테이지 클리어 · 보스 등장 · 멈춤 · 보스 말에 받아치기도 새로
  그대로 둔 것: 보스가 하는 말(BossIntro · BossTaunt · BossHurt · BossDie · BossWin) · 사용자가 직접 정한 말(껄껄껄! · 우닫다다다닫 · 배고프당! · 고되다. 고돼! ·
    카피바라는 귀엽다!! · 조금 더 힘을 내! · ㅇㅋ 기달! · 좀비다! 잠시 멈춰!)은 어울리는 컨셉 안에 넣고 답만 새로
사용: PYTHONUTF8=1 python tools/speech_1201.py → PYTHONUTF8=1 python tools/strings_collect.py
  ※ 이 뒤로 Speech.xlsx 를 직접 고쳤으면 여기(LINES)에 먼저 옮길 것. 예전 도구 speech_add_1111.py 는 옛 대사를 되살리니 돌리지 말 것
"""
import io, os, sys
import openpyxl
from openpyxl.styles import Font, PatternFill

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'Kachi_Gun', 'Table')
TABLES = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Tables')
EN = {}

# 컨셉: (이름, [대화, 대화]) · 대화 = [(한국어, 영어), 답(다른 동료), 다시(처음 동료)] — 답이 여럿이면 [[답1], [답2]] 로
CONCEPTS = [
    ('먹보', [[('배고프당!', "I'm hungry~!"), ('방금 먹었잖아.', 'You just ate.'), ('그건 간식이었어.', 'That was a snack.')],
             [('저 좀비, 수박 닮았다.', 'That zombie looks like melon.'), ('먹지 마!', "Don't eat it!")]]),
    ('온천', [[('이 일 끝나면 온천이다.', 'Hot spring after this.'), ('몇 시간짜리?', 'For how long?'), ('내일까지.', 'Until tomorrow.')],
             [('어깨가 뭉쳤어...', 'My shoulders ache...'), ('좀비가 더 뻣뻣해.', 'Zombies are stiffer.')]]),
    ('잠꾸러기', [[('눈 감고 쏘는 중.', 'Shooting with eyes shut.'), ('그래서 안 맞는구나!', "So that's why you miss!")],
                [('5분만 더...', 'Five more minutes...'), ('전투 중이야!', "We're in battle!"), ('그럼 4분.', 'Four, then.')]]),
    ('철학자', [[('좀비는 왜 걷는가.', 'Why do zombies walk?'), ('차가 없어서.', 'No car.')],
              [('고되다. 고돼!', 'So tiring. So tiring!'), ('인생이 그런 거야.', "That's life.")]]),
    ('아재 개그', [[('좀비가 타는 버스는?', 'What bus do zombies ride?'), ('몰라, 뭔데?', 'No idea. Which?'), ('좀비싼 버스!', 'The dead-end line!')],
                [('껄껄껄!', 'Hahaha!'), [('아직 말도 안 했어.', "I haven't said it yet.")], [('뭐가 그렇게 웃겨?', "What's so funny?")]]]),
    ('허세왕', [[('한 손으로도 이겨.', 'I can win one-handed.'), ('총이 두 손이잖아.', "It's a two-handed gun.")],
              [('나 보러 몰려온 거야.', 'They came to see me.'), ('그럼 사인해 줘.', 'Then sign for them.')]]),
    ('겁쟁이', [[('나 떨고 있어?', 'Am I shaking?'), ('땅이 울리는데?', 'The ground is rattling.'), ('그거 나야.', "That's me.")],
              [('눈 마주치면 지는 거야.', "Don't make eye contact."), ('이미 윙크했어.', 'I already winked.')]]),
    ('군인', [[('전원 위치로!', 'Everyone, positions!'), ('이미 서 있어!', 'Already standing!')],
             [('보고한다. 풀 부족!', 'Report: low on grass!'), ('그게 작전이야?', 'Is that a mission?')]]),
    ('탐정', [[('범인은 이 안에 있다.', 'The culprit is here.'), ('다 좀비인데?', "They're all zombies."), ('그럼 다 범인이야.', 'All guilty, then.')],
             [('발자국이 수상해.', 'Suspicious footprints.'), ('그거 네 거야.', 'Those are yours.')]]),
    ('요리사', [[('오늘의 요리, 좀비 구이!', 'Today: grilled zombie!'), ('주문 취소요.', 'Cancel my order.')],
              [('불 조절이 중요해.', 'Heat control is key.'), ('그거 총알이야.', "That's a bullet.")]]),
    ('아이돌', [[('팬들이 너무 많아!', 'So many fans!'), ('표정이 안 좋은데?', 'They look upset.'), ('앙코르를 안 해서 그래.', 'No encore, that is why.')],
              [('카피바라는 귀엽다!!', 'Capybaras are cute!!'), ('본인 입으로?', 'You said it yourself?')]]),
    ('회사원', [[('퇴근하고 싶다...', 'I want to clock out...'), ('출근한 지 5분 됐어.', "It's been 5 minutes.")],
              [('부장님, 좀비입니다.', "Sir, it's a zombie."), ('결재 올려.', 'File the paperwork.')]]),
    ('캠핑', [[('불멍하기 좋은 날이네.', 'Nice day for a campfire.'), ('저 불은 폭발이야.', "That's an explosion.")],
             [('텐트 누가 챙겼어?', 'Who packed the tent?'), ('네 차례였잖아!', 'It was your turn!')]]),
    ('수영', [[('물속이면 내가 무적인데.', "In water, I'm unbeatable."), ('여긴 흙길이야.', 'This is a dirt road.'), ('비 오면 보자.', 'Wait till it rains.')],
             [('접영 보여 줄까?', 'Want to see butterfly?'), ('땅에서?', 'On land?')]]),
    ('낚시꾼', [[('큰 놈 걸렸다!', 'Got a big one!'), ('그거 좀비야.', "That's a zombie."), ('방생하자.', 'Let it go, then.')],
              [('미끼가 필요해.', 'We need bait.'), ('나 보지 마.', "Don't look at me.")]]),
    ('과학자', [[('내 계산은 완벽해.', 'My math is perfect.'), ('3 더하기 4는?', '3 plus 4?'), ('많이.', 'A lot.')],
              [('좀비는 중력에 약해.', 'Zombies fear gravity.'), ('우리도 그래.', 'So do we.')]]),
    ('사극', [[('네 이놈, 멈추거라!', 'Halt, you scoundrel!'), ('말이 안 통하옵니다.', "They won't listen, sire.")],
             [('과인은 배가 고프다.', 'We are royally hungry.'), ('전하, 풀이옵니다.', 'Grass, Your Majesty.')]]),
    ('낭만파', [[('오늘 노을 참 예쁘다.', 'What a lovely sunset.'), ('지금 대낮이야.', "It's noon.")],
              [('첫눈에 반했어.', 'Love at first sight.'), ('좀비한테?', 'With a zombie?'), ('총알한테.', 'With this bullet.')]]),
    ('래퍼', [[('우닫다다다닫', 'Ratatatatat!'), ('그거 랩이야?', 'Is that rap?'), ('총소리야.', 'Gun noise.')],
             [('내 박자에 쓰러져!', 'Fall to my beat!'), ('음 이탈했어.', "You're off-key.")]]),
    ('게이머', [[('이거 난이도 뭐야?', 'What difficulty is this?'), ('쉬움인데?', 'Easy mode.')],
              [('저장했어?', 'Did you save?'), ('자동 저장이야.', "It's autosaved.")]]),
    ('방송인', [[('구독 눌러 주세요!', 'Hit subscribe!'), ('누구한테 말해?', 'Who are you talking to?'), ('저 뒤 좀비한테.', 'That zombie back there.')],
              [('오늘은 좀비 먹방!', 'Today: zombie feast!'), ('우리가 먹히겠어.', "We'd be the meal.")]]),
    ('점쟁이', [[('오늘 운세, 좀비 조심.', 'Fortune: avoid zombies.'), ('매일 똑같잖아!', 'Same every day!')],
              [('앞날이 보인다...', 'I see the future...'), ('뭐가 보여?', 'What is it?'), ('더 많은 좀비.', 'More zombies.')]]),
    ('운동광', [[('하체 하는 날이야.', "It's leg day."), ('다리가 짧은데?', 'Your legs are short.')],
              [('조금 더 힘을 내!', 'Just a little more!'), ('세 개만 더!', 'Three more reps!')]]),
    ('멋쟁이', [[('저 좀비 옷 어디 거지?', "Where's that outfit from?"), ('무덤 거.', 'The grave.')],
              [('내 모자 삐뚤어졌어?', 'Is my hat crooked?'), ('원래 그래.', 'It always is.')]]),
    ('청소왕', [[('또 어질러졌네.', 'What a mess again.'), ('누가 치워?', 'Who cleans up?'), ('가위바위보.', 'Rock paper scissors.')],
              [('발 닦고 들어와!', 'Wipe your feet!'), ('좀비가 듣겠니?', 'Will zombies listen?')]]),
    ('시인', [[('바람이 분다. 쏴라.', 'Wind blows. Fire.'), ('좀 멋있는데?', 'Kinda cool.')],
             [('별 하나에 총알 하나.', 'One star, one bullet.'), ('총알값 비싸.', 'Bullets cost a lot.')]]),
    ('막내', [[('나 쉬 마려워.', 'I need to pee.'), ('출발 전에 갔어야지!', "You should've gone!")],
             [('언제 도착해?', 'Are we there yet?'), ('열 번째 물었어.', 'Tenth time asking.')]]),
    ('할아버지', [[('나 젊을 땐 말이야...', 'Back in my day...'), ('또 시작이다.', 'Here we go again.')],
                [('아이고 허리야.', 'Oh, my back.'), ('몇 살인데?', 'How old are you?'), ('세 살.', 'Three.')]]),
    ('외계인', [[('삐빅. 지구인 발견.', 'Beep. Earthling found.'), ('나 카피바라야.', "I'm a capybara.")],
              [('본부, 응답하라.', 'HQ, come in.'), ('바나나 들고 뭐 해?', 'Why the banana?')]]),
    ('평온 카피', [[('모든 게 평온해.', 'All is calm.'), ('뒤에 좀비 백 마리.', '100 zombies behind you.'), ('그래도 평온해.', 'Still calm.')],
                [('머리에 새가 앉았어.', 'A bird sat on my head.'), ('움직이지 마, 귀여워.', "Don't move, so cute.")]]),
]

# 그 밖: (Id, Trigger, Reply_To, Who, Weight, 한국어, 영어)
OTHER = [
    ('clear_1', 'Clear', '', 'Leader', 2, '스테이지 클리어!', 'Stage clear!'),
    ('clear_2', 'Clear', '', 'Leader', 1, '이 정도면 산책이지.', 'That was just a stroll.'),
    ('clear_3', 'Clear', '', 'Leader', 1, '풀 한 접시 벌었다!', 'Earned a plate of grass!'),
    ('clear_4', 'Clear', '', 'Leader', 1, '다들 다친 데 없지?', 'Everyone okay?'),
    ('clear_5', 'Clear', '', 'Leader', 1, '오늘 할 일 끝!', 'Done for today!'),
    ('clear_6', 'Clear', '', 'Leader', 1, '꼬리 흔들어! 이겼다!', 'Wag your tails! We won!'),
    ('re_cl1', 'Reply', 'clear_1', 'Other', 1, '수고했어, 다음!', 'Nice work, next!'),
    ('re_cl2', 'Reply', 'clear_2', 'Other', 1, '너 숨차 보이는데?', "You're out of breath."),
    ('re_cl4', 'Reply', 'clear_4', 'Other', 1, '배만 고파.', 'Just hungry.'),
    ('re_cl5', 'Reply', 'clear_5', 'Other', 1, '다음 스테이지 있는데.', "There's a next stage."),
    ('re_cl5b', 'Reply', 're_cl5', 'Back', 1, '...못 들은 걸로.', "...didn't hear that."),
    ('re_cl6', 'Reply', 'clear_6', 'Other', 1, '우리 꼬리 없잖아.', "We don't have tails."),
    ('boss_1', 'Boss', '', 'Leader', 2, '큰일 났다. 큰 놈이다!', "Big trouble. It's a big one!"),
    ('boss_2', 'Boss', '', 'Leader', 1, '저 덩치, 월세는 내나?', 'Does that one pay rent?'),
    ('boss_3', 'Boss', '', 'Leader', 1, '보스님, 예약하셨어요?', 'Boss, got a reservation?'),
    ('boss_4', 'Boss', '', 'Leader', 1, '다들 내 뒤로 숨어!', 'Everyone, hide behind me!'),
    ('boss_5', 'Boss', '', 'Leader', 1, '심호흡하고, 조준!', 'Deep breath, and aim!'),
    ('boss_6', 'Boss', '', 'Leader', 1, '저건 몇 인분이야?', 'How many servings is that?'),
    ('re_bo1', 'Reply', 'boss_1', 'Other', 1, '말장난할 때야?', 'Is this pun time?'),
    ('re_bo3', 'Reply', 'boss_3', 'Other', 1, '그냥 들어오셨어.', 'It just walked in.'),
    ('re_bo4', 'Reply', 'boss_4', 'Other', 1, '네 뒤가 제일 좁아.', 'Your back is too narrow.'),
    ('re_bo6', 'Reply', 'boss_6', 'Other', 1, '먹지 말라니까!', "I said don't eat it!"),
    ('halt_1', 'Halt', '', 'Leader', 3, '좀비다! 잠시 멈춰!', 'Zombies! Hold up!'),
    ('halt_2', 'Halt', '', 'Leader', 1, '쉿, 앞에 누가 있어.', "Shh, someone's ahead."),
    ('halt_3', 'Halt', '', 'Leader', 1, '여기가 오늘 방어선!', "Today's line is here!"),
    ('halt_4', 'Halt', '', 'Leader', 1, '빨간불! 멈춤!', 'Red light! Stop!'),
    ('rift_open_1', 'RiftOpen', '', 'Leader', 1, '차원문이 열렸다! 2부 시작이야!', 'A rift opened! Part 2 begins!'),
    ('rift_open_2', 'RiftOpen', '', 'Leader', 1, '저 너머, 공기가 달라.', 'The air feels different there.'),
    # 보스가 하는 말 (그대로)
    ('bin_1', 'BossIntro', '', 'Boss', 1, '여긴 내 구역이다!', ''), ('bin_2', 'BossIntro', '', 'Boss', 1, '킁킁... 맛있는 냄새!', ''), ('bin_3', 'BossIntro', '', 'Boss', 1, '감히 여기까지 와?', ''),
    ('bin_4', 'BossIntro', '', 'Boss', 1, '털뭉치들이 겁도 없군!', ''), ('bin_5', 'BossIntro', '', 'Boss', 1, '배고프다... 아주 배고프다!', ''),
    ('btn_1', 'BossTaunt', '', 'Boss', 1, '그게 다냐?', ''), ('btn_2', 'BossTaunt', '', 'Boss', 1, '간지럽다, 간지러워!', ''),
    ('bht_1', 'BossHurt', '', 'Boss', 1, '으윽... 제법인데?', ''), ('bht_2', 'BossHurt', '', 'Boss', 1, '아야! 그건 아프다!', ''),
    ('bdi_2', 'BossDie', '', 'Boss', 1, '이따 또 만나!', ''), ('bdi_3', 'BossDie', '', 'Boss', 1, '엄마... 보고 싶어...', ''),
    ('bwn_1', 'BossWin', '', 'Boss', 1, '크하하! 더 강해져서 와라!', ''),
    # 보스 말에 받아치기 (카피바라 = 새로 · 보스의 되받기 = 그대로)
    ('re_bin1', 'Reply', 'bin_1', 'Any', 1, '등기부 등본 보여 줘.', 'Show us the deed.'),
    ('re_bin2', 'Reply', 'bin_2', 'Any', 1, '샴푸 바꿨거든!', 'We changed shampoo!'),
    ('re_bin2b', 'Reply', 're_bin2', 'Boss', 1, '...무슨 샴푸 쓰냐?', ''),
    ('re_bin3', 'Reply', 'bin_3', 'Any', 1, '길이 하나뿐이던데?', 'There was only one road.'),
    ('re_bin4', 'Reply', 'bin_4', 'Any', 1, '털은 네가 더 많아!', "You're the hairy one!"),
    ('re_bin5', 'Reply', 'bin_5', 'Any', 1, '풀 반만 줄게.', "I'll share half my grass."),
    ('re_bin5b', 'Reply', 're_bin5', 'Boss', 1, '...풀은 됐다.', ''),
    ('re_btn1', 'Reply', 'btn_1', 'Any', 1, '이제 2절이야!', "Verse two's coming!"),
    ('re_btn2', 'Reply', 'btn_2', 'Any', 1, '긁어 줄까?', 'Want a scratch?'),
    ('re_bht1', 'Reply', 'bht_1', 'Any', 1, '칭찬 고마워!', 'Thanks for that!'),
    ('re_bht2', 'Reply', 'bht_2', 'Any', 1, '반창고 있어!', 'We have bandages!'),
    ('re_bwn1', 'Reply', 'bwn_1', 'Any', 1, 'ㅇㅋ 기달!', ''),
]


def rows():
    out = []
    for i, (name, talks) in enumerate(CONCEPTS, 1):
        for k, talk in enumerate(talks):
            cid = f'c{i:02d}{"ab"[k]}'
            out.append([cid, 'Random', '', 'Any', 1, talk[0][0], name])
            EN[talk[0][0]] = talk[0][1]
            rest = talk[1:]
            chains = rest if rest and isinstance(rest[0], list) else [rest]
            for j, chain in enumerate(chains):
                prev = cid
                for d, (ko, en) in enumerate(chain):
                    rid = f're_{cid}{"" if j == 0 else j + 1}_{d + 1}'
                    out.append([rid, 'Reply', prev, 'Other' if d == 0 else 'Back', 1, ko, name])
                    EN[ko] = en
                    prev = rid
    for o in OTHER:
        out.append(list(o[:6]) + [''])
        if o[6]: EN[o[5]] = o[6]
    return out


NOTE = 'Trigger: Clear 스테이지 클리어 · Boss 보스 등장(카피바라) · Halt 좀비를 만나 멈춤 · Random 싸우는 중 가끔 · Reply 받아치기(Reply_To = 받아칠 대사 Id) · Boss… 보스가 말함 / Who: Leader 리더 · Any 아무나 · Other 다른 동료 · Back 처음 말한 동료 · Boss 보스 / 영어는 String 표'


def main():
    rs = rows()
    ids = [r[0] for r in rs]
    assert len(set(ids)) == len(ids), [i for i in ids if ids.count(i) > 1]
    assert all(not r[2] or r[2] in ids for r in rs)
    from fontTools.ttLib import TTFont
    cmap = TTFont(os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Font', 'Jua-Regular.ttf')).getBestCmap()
    bad = [(r[0], ch) for r in rs for ch in r[5] if ch != ' ' and ord(ch) not in cmap]
    assert not bad, bad
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = 'Speech_Lines'
    ws.append(['Id', 'Trigger', 'Reply_To', 'Who', 'Weight', 'Text', 'Concept', 'Note'])
    for i, r in enumerate(rs): ws.append(r + ([NOTE] if i == 0 else []))
    for c in ws[1]: c.font = Font(bold=True); c.fill = PatternFill('solid', fgColor='FFE9C9')
    for k, w in zip('ABCDEFGH', (14, 12, 14, 9, 8, 34, 12, 60)): ws.column_dimensions[k].width = w
    ws.freeze_panes = 'A2'
    wb.save(os.path.join(T, 'Speech.xlsx'))
    import xlsx2csv
    wb = openpyxl.load_workbook(os.path.join(T, 'Speech.xlsx'), data_only=True)
    with io.open(os.path.join(TABLES, 'Speech_Lines.csv'), 'w', encoding='utf-8-sig', newline='') as fp: fp.write(xlsx2csv.sheet_csv(wb['Speech_Lines']))
    n = lambda t: sum(1 for r in rs if r[1] == t)
    print('컨셉', len(CONCEPTS), '· 가끔', n('Random'), '· 답', n('Reply'), '· 클리어', n('Clear'), '· 보스', n('Boss'), '· 멈춤', n('Halt'), '· 가장 긴 글', max((len(r[5]), r[5]) for r in rs))


rows()
if __name__ == '__main__':
    main()

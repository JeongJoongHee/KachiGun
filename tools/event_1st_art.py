# -*- coding: utf-8 -*-
"""이벤트 1차(크리스마스 산타 뽑기 대축제) 이미지 리소스 생성기 — 밝은 낙서풍(카치건 화풍 100% 일치).

생성 결과:
  1) 게임 투입용 (Kachi_Gun/Assets/Resources/Art/):
     - Char/skin_18.png (1440x1440, 4x4 시트, 산타클로스 코스튬)
     - Char/gun_18.png (260x130, 카피바라 앞발 포함 총)
     - Char/face_angry_18.png (150x106, 화난 표정 얼굴 패치)
     - Rig/c_18.txt (SpriteSkin 리깅 데이터)
     - Supply/supply_event_01.png (256x256, 이벤트 보급품: 크리스마스 선물 상자)
     - Event/icon_event.png (256x256, HUD 이벤트 아이콘 — 미니 산타 뽑기통)
     - Event/event_coin.png (256x256, 이벤트 코인 — 크리스마스 코인)
     - Event/gacha_machine.png (512x640, 뽑기통 본체 — 산타/크리스마스 테마)
     - Event/gacha_handle.png (160x160, 뽑기통 회전 다이얼)
     - Event/gacha_balls.png (360x260, 뽑기통 내부 구슬 레이어)
     - Event/capsule_{common,rare,jackpot}{,_top,_bot}.png (256x256, 3등급 캡슐 닫힘/상단/하단)
     - Event/capsule_glow.png (256x256, 캡슐 개봉 광선 이펙트)
     - Event/event_banner.png (880x180, 이벤트 상단 장식 배너)
  2) 기획서/검수용 (이벤트/리소스/):
     - 위 리소스 사본 + 산타클로스 합체 미리보기(preview_skin_18.png / preview_skin_18_angry.png)
     - 전체 검수 시트(event_1st_sheet.png)

사용: PowerShell에서  python tools/event_1st_art.py
"""
import os, sys, math, shutil
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from doodle_art import (
    render, P, L, C, E, F, INK, ART, ROOT,
    CS, CX0, CY0, CAPY_SW, CAPY_INK, CAPY_WOB, GUN_WOB,
    CAPY_BODY, CAPY_DARK, CAPY_BELLY, CAPY_FAR,
    GPX, GPY, FACE_RECT, capy_body_svg, capy_gun_svg, shade,
)
import rig_gen

DARK = '#1c110a'
SW = 5.4
WOB = 0.45

# 카치건 파스텔 크리스마스 팔레트 (화풍_가이드.html 기준 — 채도 낮춘 파스텔 + 굵은 진갈색 선)
CREAM, CREAM2 = '#fff4dc', '#fffaf0'
SNOW, SNOW_SH = '#fffaf4', '#ebe2d5'
GOLD, GOLD2, GOLD_HI = '#ffd56b', '#e0a722', '#fff2b8'
SANTA_R, SANTA_R2, SANTA_HI = '#df6254', '#bf473b', '#f28b7e'
RED, RED2, PINK = '#e8735f', '#c95544', '#f7b7c2'
PINE, PINE2, MINT = '#6db36e', '#4b8f50', '#b9e8c0'
BLUE, BLUE2, SKY = '#8fd6ff', '#5fb0f0', '#dff4ff'
ICE, ICE_HI = '#b8ebff', '#eefaff'
PURP, PURP2, LAV = '#c49eff', '#7c58b8', '#efe4ff'
BOOT, BELT = '#473632', '#3a2d2b'
SACK, SACK2 = '#d9a466', '#b88246'
WHITE = '#ffffff'

EVENT_ART = os.path.join(ART, 'Event')
EVENT_RES = os.path.join(ROOT, '이벤트', '리소스')


def star(cx, cy, r, fill, sw=SW * 0.75, n=5, k=0.46, rot=-90):
    pts = []
    for i in range(n * 2):
        a = math.radians(rot) + i * math.pi / n
        rr_ = r if i % 2 == 0 else r * k
        pts.append(f'{cx + rr_ * math.cos(a):.1f} {cy + rr_ * math.sin(a):.1f}')
    return P('M' + ' L'.join(pts) + ' Z', fill, sw)


def sparkle(cx, cy, r, fill=WHITE, sw=3.2):
    return star(cx, cy, r, fill, sw=sw, n=4, k=0.32, rot=-90)


def holly(cx, cy, s=1.0, sw=2.6):
    """귀여운 호랑가시나무 잎 2장 + 빨간 열매 2알"""
    return (
        f'<g transform="translate({cx},{cy}) scale({s})">'
        + P('M0 0 Q-10 -8 -16 -2 Q-12 6 -2 4 Z', PINE, sw)
        + P('M0 0 Q10 -8 16 -2 Q12 6 2 4 Z', PINE2, sw)
        + C(-3, 2, 3.6, SANTA_R, sw * 0.75)
        + C(3.5, 2.5, 3.6, SANTA_R, sw * 0.75)
        + '</g>'
    )


def rr(x, y, w, h, r, fill, sw=SW):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{DARK}" stroke-width="{sw}" stroke-linejoin="round"/>'


def render_svg(svg, w, h, view_w=100, view_h=100, wob=WOB, freq=0.035):
    sx = w / view_w
    sy = h / view_h
    svg_ink = svg.replace(INK, DARK)
    im = render(f'<g transform="scale({sx:.4f},{sy:.4f})">{svg_ink}</g>', w, h, wob=wob, freq=freq)
    return Image.fromarray(im)


# =====================================================================
# 1. 산타클로스 코스튬 (skin_18 · gun_18 · face_angry_18 · Rig/c_18.txt)
# =====================================================================
def santa_costume():
    """산타클로스 카피바라:
    - 등 뒤: 빵빵한 산타 선물 보따리 + 삐죽 나온 초록 선물 상자
    - 몸통: 빨간 산타 코트 + 검정 벨트/황금 버클 + 복슬복슬 하얀 털 트리밍 + 검정 부츠
    - 머리: 왼쪽으로 살짝 처진 빨간 산타 모자 + 하얀 폼폼/털 테두리 + 호랑가시 장식
    - 턱 아래: 복슬복슬한 하얀 산타 수염 (카피바라 주둥이·화난 입 y<=74.5 와 겹치지 않게 정렬)
    화난 표정은 capy_body_svg 의 기본 angry(눈썹 + 찡그린 코/입)가 FACE_RECT 안에서 100% 깔끔하게 작동!
    """
    sw = CAPY_SW

    # 등 뒤: 산타 선물 보따리 (x -6 ~ 44, y 54 ~ 142 — 360px 캔버스 안전 여유 확보)
    back = (
        # 보따리에서 살짝 고개 내민 초록 선물 상자 + 금색 리본
        P('M6 70 L20 58 L34 70 L20 84 Z', PINE, sw * 0.85)
        + L('M13 64 L27 77 M27 64 L13 77', 2.8, GOLD)
        # 보따리 본체 (따뜻한 베이지-브라운 포대 + 빨간 리본 매듭)
        + P('M10 74 Q-8 92 -6 122 Q-4 142 18 144 Q38 144 40 124 L38 78 Q24 70 10 74 Z', SACK, sw)
        + F('M2 118 Q18 134 36 124 Q36 140 18 141 Q0 140 2 118 Z', SACK2)
        + P('M8 76 Q22 72 36 78 L34 86 Q22 82 10 86 Z', SANTA_R, sw * 0.8)
    )

    # 몸통: 빨간 산타 코트 + 하얀 앞단/밑단 털 + 검정 벨트 & 황금 버클
    front = (
        # 빨간 산타 코트 몸통
        P('M24 94 Q68 82 114 86 Q124 122 108 154 Q84 166 50 162 Q28 156 24 130 Z', SANTA_R, sw)
        # 하얀 중앙 세로 털 여밈
        + P('M72 86 L86 86 L85 158 L70 158 Z', SNOW, sw * 0.8)
        # 검정 산타 벨트 (코트 허리 가로질러)
        + P('M24 122 Q72 128 118 122 L117 136 Q72 142 25 136 Z', BELT, sw * 0.85)
        # 황금 벨트 버클
        + f'<rect x="68" y="122" width="22" height="19" rx="4" fill="{GOLD}" stroke="{INK}" stroke-width="{sw * 0.85}"/>'
        + f'<rect x="74" y="127" width="10" height="9" rx="2" fill="{BELT}" stroke="{INK}" stroke-width="2.0"/>'
        # 코트 아랫단 복슬복슬 하얀 털 트리밍
        + P('M28 146 Q42 152 56 150 Q72 154 88 150 Q102 152 110 146 Q112 158 102 162 Q72 168 42 162 Q28 158 28 146 Z', SNOW, sw * 0.85)
        # 목둘레 하얀 털 칼라 (오른팔 아래로 자연스럽게 깔림)
        + P('M28 88 Q50 98 76 96 Q100 96 116 86 Q114 78 102 82 Q74 88 38 80 Q28 82 28 88 Z', SNOW, sw * 0.85)
        # 턱 아래 복슬복슬 하얀 산타 수염 (입 y<=74.5 아래 y=76~104 배치!)
        + P('M94 78 Q100 76 108 79 Q118 82 128 77 Q134 84 126 92 Q122 100 112 100 Q104 103 97 96 Q89 92 94 78 Z', SNOW, sw * 0.85)
        + F('M98 92 Q110 98 122 90 Q117 98 108 98 Q101 98 98 92 Z', SNOW_SH)
    )

    # 맨 위 레이어: 산타 모자 + 소매 끝 하얀 털 커프스
    top = (
        # 소매 끝 둥근 하얀 털 커프스 (손가락과 겹치지 않게 팔뚝 끝 x 56~65에 깔끔하게 정렬)
        P('M58 90 Q62 89 65 93 L67 112 Q63 116 58 114 Q55 103 58 90 Z', SNOW, sw * 0.8)
        # 빨간 산타 모자 본체 (머리 위에서 왼쪽 뒤로 자연스럽게 축 처짐)
        + P('M40 28 Q52 -16 96 -10 Q120 -6 126 22 Q86 14 40 28 Z', SANTA_R, sw)
        # 모자 꼬리 (왼쪽으로 늘어진 부분)
        + P('M48 10 Q24 6 18 32 Q24 38 34 34 Q38 22 50 22 Z', SANTA_R, sw)
        + F('M64 -2 Q94 -8 114 4 Q92 0 64 6 Z', SANTA_HI)
        # 하얀 폼폼 방울
        + C(18, 36, 10.5, SNOW, sw * 0.9)
        + F('M13 31 Q17 27 22 30 Q18 33 13 31 Z', WHITE)
        # 모자 앞 복슬복슬 하얀 털 테두리 (눈 y=40.2 및 화난 눈썹 y=30~35.6 위로 여유 있게 y<=27 유지!)
        + P('M34 26 Q42 16 58 18 Q74 12 92 14 Q112 12 128 20 Q134 28 124 30 Q106 24 86 24 Q60 25 38 34 Q30 34 34 26 Z', SNOW, sw * 0.9)
        # 모자 오른쪽 작은 호랑가시나무 잎 & 열매 포인트
        + holly(114, 18, s=0.82, sw=2.6)
    )

    # 귀는 모자 밑으로 살짝 가려 깔끔하게 (오른쪽 귀만 살짝 숨김)
    return dict(
        body=CAPY_BODY,
        dark=BOOT,          # 발을 따뜻한 검정 산타 부츠로!
        belly=CAPY_BELLY,
        arm=SANTA_R,        # 빨간 산타 소매
        paw=CAPY_BODY,      # 카피바라 본연의 귀여운 앞발
        ears='',            # 산타 모자 아래 깔끔하게 숨김
        back=back,
        front=front,
        top=top,
    )


def build_santa_skin():
    skin = 18
    cos = santa_costume()
    ink = lambda svg: svg.replace(INK, CAPY_INK)

    body = render(ink(f'<g transform="translate({CX0},{CY0}) scale({CS})">{capy_body_svg(CAPY_SW, cos=cos)}</g>'), 360, 360, wob=CAPY_WOB)
    angry = render(ink(f'<g transform="translate({CX0},{CY0}) scale({CS})">{capy_body_svg(CAPY_SW, cos=dict(cos, angry=1))}</g>'), 360, 360, wob=CAPY_WOB)

    x0, y0, x1, y1 = FACE_RECT
    diff = np.abs(body.astype(int) - angry.astype(int)).sum(axis=2) > 24
    outside = diff.copy()
    outside[y0:y1, x0:x1] = False
    if outside.sum() > 40:
        print('  [주의] 화난 얼굴 diff outside FACE_RECT:', int(outside.sum()))
    face_img = Image.fromarray(angry[y0:y1, x0:x1])

    gx, gy = 90 - GPX * CS, 55 - GPY * CS
    paw = cos['paw']
    far = CAPY_FAR
    gun = render(ink(f'<g transform="translate({gx:.2f},{gy:.2f}) scale({CS})">{capy_gun_svg(CAPY_SW, paw=paw, far=far)}</g>'), 260, 130, wob=GUN_WOB)
    gun_img = Image.fromarray(gun)

    # 4x4 시트 (1440x1440)
    sheet = Image.new('RGBA', (1440, 1440), (0, 0, 0, 0))
    b = Image.fromarray(body)
    lying = b.rotate(90, resample=Image.BICUBIC, expand=False, center=(160, 300))
    ys, xs = np.nonzero(np.array(lying)[..., 3] > 0)
    if len(ys):
        lying = lying.transform(lying.size, Image.AFFINE, (1, 0, 0, 0, 1, -(352 - ys.max())), resample=Image.BICUBIC)
    for i in range(16):
        sheet.alpha_composite(lying if i >= 12 else b, ((i % 4) * 360, (i // 4) * 360))

    # Unity Art 폴더 저장
    char_dir = os.path.join(ART, 'Char')
    os.makedirs(char_dir, exist_ok=True)
    sheet.save(os.path.join(char_dir, f'skin_{skin:02d}.png'))
    gun_img.save(os.path.join(char_dir, f'gun_{skin:02d}.png'))
    face_img.save(os.path.join(char_dir, f'face_angry_{skin:02d}.png'))

    # Rig 생성 (Kachi_Gun/Assets/Resources/Art/Rig/c_18.txt)
    rig_gen.CAPY_BY_SKIN[skin] = dict(neck=212, hip=288, crotch=326, split=160)
    rig_gen.capy_rig(skin)

    # 미리보기(몸+총) — 평소 / 화난 표정
    px, py = CX0 + GPX * CS, CY0 + GPY * CS
    pv_norm = Image.new('RGBA', (360, 360), (0, 0, 0, 0))
    pv_norm.alpha_composite(b)
    pv_norm.alpha_composite(gun_img, (int(round(px - 90)), int(round(py - 55))))

    pv_angry = Image.new('RGBA', (360, 360), (0, 0, 0, 0))
    pv_angry.alpha_composite(Image.fromarray(angry))
    pv_angry.alpha_composite(gun_img, (int(round(px - 90)), int(round(py - 55))))

    # 이벤트/리소스 폴더에도 사본 + 미리보기 저장
    os.makedirs(os.path.join(EVENT_RES, 'Char'), exist_ok=True)
    os.makedirs(os.path.join(EVENT_RES, 'Rig'), exist_ok=True)
    sheet.save(os.path.join(EVENT_RES, 'Char', f'skin_{skin:02d}.png'))
    gun_img.save(os.path.join(EVENT_RES, 'Char', f'gun_{skin:02d}.png'))
    face_img.save(os.path.join(EVENT_RES, 'Char', f'face_angry_{skin:02d}.png'))
    shutil.copy2(os.path.join(ART, 'Rig', f'c_{skin:02d}.txt'), os.path.join(EVENT_RES, 'Rig', f'c_{skin:02d}.txt'))
    pv_norm.save(os.path.join(EVENT_RES, 'preview_skin_18.png'))
    pv_angry.save(os.path.join(EVENT_RES, 'preview_skin_18_angry.png'))
    print(f'[OK] skin_18(산타클로스) + gun_18 + face_angry_18 + Rig/c_18.txt (gun pivot {round(px)},{round(py)})')
    return pv_norm, pv_angry


# =====================================================================
# 2. 이벤트 보급품 (supply_event_01.png — 크리스마스 선물 상자)
# =====================================================================
def svg_supply_event_01():
    return ''.join([
        # 뒤쪽에서 삐죽 나온 빨간 줄무늬 지팡이 사탕 (오른쪽 상단)
        L('M66 36 L76 18 Q82 10 88 18', SW * 1.65, DARK),
        L('M66 36 L76 18 Q82 10 88 18', SW * 0.72, SNOW),
        L('M69 31 L73 24 M78 16 L84 14', SW * 0.65, SANTA_R),
        # 선물 상자 본체 (따뜻한 크리스마스 레드)
        rr(20, 44, 60, 42, 7, SANTA_R, SW),
        F('M23 76 L77 76 L77 83 L23 83 Z', SANTA_R2),
        # 본체 세로/가로 황금 리본
        rr(43, 44, 14, 42, 2, GOLD, SW * 0.75),
        rr(20, 61, 60, 11, 2, GOLD, SW * 0.75),
        # 선물 상자 뚜껑 (살짝 넓은 초록+레드 포인트)
        rr(15, 32, 70, 16, 6, PINE, SW),
        rr(43, 32, 14, 16, 2, GOLD, SW * 0.75),
        # 뚜껑 위 풍성한 황금 리본 매듭
        P('M50 32 Q32 10 26 22 Q24 32 46 33 Z', GOLD, SW * 0.85),
        P('M50 32 Q68 10 74 22 Q76 32 54 33 Z', GOLD, SW * 0.85),
        C(50, 31, 6.5, GOLD_HI, SW * 0.75),
        # 호랑가시 장식 & 반짝이 눈꽃
        holly(32, 46, s=0.68, sw=2.4),
        sparkle(16, 20, 8.5, GOLD, sw=2.4),
        sparkle(86, 42, 7.0, ICE, sw=2.2),
    ])


# =====================================================================
# 3. 이벤트 HUD 아이콘 (icon_event.png — 미니 산타 뽑기통 + 별)
# =====================================================================
def svg_icon_event():
    return ''.join([
        # 유리 돔
        C(50, 40, 27, SKY, SW),
        # 돔 내부 알록달록 크리스마스 구슬 4개
        C(38, 46, 9.0, SANTA_R, SW * 0.65),
        C(56, 48, 9.0, GOLD, SW * 0.65),
        C(48, 34, 8.6, PINE, SW * 0.65),
        C(62, 36, 8.0, ICE, SW * 0.65),
        # 유리 돔 반사
        L('M29 32 Q33 20 45 17', 4.5, WHITE),
        # 꼭대기 미니 산타 모자 뚜껑 + 하얀 폼폼!
        P('M32 18 Q48 2 68 18 L64 23 L36 23 Z', SANTA_R, SW * 0.85),
        C(48, 7, 5.5, SNOW, SW * 0.65),
        rr(31, 16, 38, 7, 3.5, SNOW, SW * 0.7),
        # 본체 하단 (크리스마스 레드)
        P('M24 58 L76 58 L82 88 Q82 93 74 93 L26 93 Q18 93 18 88 Z', SANTA_R, SW),
        F('M22 82 L78 82 L80 90 L20 90 Z', SANTA_R2),
        # 목 테두리 (초록 + 황금)
        rr(21, 53, 58, 10, 5, PINE, SW * 0.85),
        # 중앙 다이얼
        C(50, 75, 11, CREAM, SW * 0.8),
        rr(40, 72.5, 20, 5, 2.5, GOLD, SW * 0.65),
        # 반짝이 별 & 눈꽃
        star(83, 18, 12, GOLD, sw=SW * 0.65),
        sparkle(16, 24, 7.5, ICE, sw=2.4),
    ])


# =====================================================================
# 4. 이벤트 코인 (event_coin.png — 크리스마스 트리 코인)
# =====================================================================
def svg_event_coin():
    return ''.join([
        # 바깥 황금 코인
        C(50, 50, 42, GOLD, SW),
        # 안쪽 크리스마스 레드 링 (일반 금화와 즉시 구분!)
        C(50, 50, 33, SANTA_R, SW * 0.8),
        C(50, 50, 26, CREAM2, SW * 0.75),
        # 가운데 귀여운 크리스마스 트리 엠블럼
        rr(46, 61, 8, 9, 2, SACK2, SW * 0.5),
        P('M50 30 L35 50 L42 50 L32 63 L68 63 L58 50 L65 50 Z', PINE, SW * 0.75),
        # 트리 위 황금 별 + 빨간/금색 오너먼트 볼
        star(50, 29, 7.2, GOLD, sw=2.2),
        C(46, 47, 2.7, SANTA_R, 1.4),
        C(55, 55, 2.7, GOLD, 1.4),
        C(43, 57, 2.5, ICE, 1.4),
        # 하이라이트 + 반짝이
        L('M24 26 Q34 15 48 13', 4.0, GOLD_HI),
        sparkle(84, 18, 9.5, WHITE, sw=2.6),
        sparkle(18, 82, 6.5, ICE, sw=2.2),
    ])


# =====================================================================
# 5. 뽑기통 본체 · 회전 다이얼 · 내부 구슬 레이어 (크리스마스 산타 테마)
# =====================================================================
def svg_gacha_machine():
    # viewBox 0 0 256 320 -> rendered at 512x640
    sw = 5.0
    return ''.join([
        # 유리 돔 바탕 (투명도 0.34 — 안쪽 구슬이 또렷하게 보이게)
        f'<circle cx="128" cy="112" r="82" fill="{SKY}" fill-opacity="0.34" stroke="{DARK}" stroke-width="{sw}"/>',
        # 유리 돔 광택 반사 + 작은 눈송이 반짝이
        L('M66 86 Q76 50 112 42', 7.5, WHITE),
        C(62, 102, 4.5, WHITE, 0),
        sparkle(216, 24, 9.5, GOLD, sw=2.4),
        sparkle(26, 82, 6.5, ICE, sw=2.0),
        # 뚜껑 (빨간 산타 모자 뚜껑 + 왼쪽 폼폼 + 하얀 털 테두리!)
        P('M70 48 Q98 6 146 14 Q174 20 184 48 Z', SANTA_R, sw),
        # 왼쪽으로 처진 산타 모자 꼬리 + 폼폼
        P('M94 22 Q58 14 48 44 Q58 50 68 44 Q74 34 88 34 Z', SANTA_R, sw * 0.9),
        C(48, 48, 12.5, SNOW, sw * 0.9),
        F('M108 24 Q142 18 164 36 Q138 30 108 32 Z', SANTA_HI),
        # 하얀 털 테두리 밴드
        rr(66, 42, 124, 18, 9, SNOW, sw * 0.95),
        # 뚜껑 오른쪽 호랑가시 장식
        holly(174, 48, s=1.05, sw=2.8),
        # 본체 하단 사다리꼴 (따뜻한 크리스마스 레드 머신)
        P('M54 178 L202 178 L216 284 Q218 296 204 296 L52 296 Q38 296 40 284 Z', SANTA_R, sw),
        F('M44 274 L212 274 L214 292 L42 292 Z', SANTA_R2),
        # 본체 왼쪽 광택 띠
        F('M62 194 L72 194 L64 270 L54 270 Z', SANTA_HI),
        # 돔 아래 연결 링 (황금 테두리 + 눈꽃 장식 느낌)
        rr(46, 168, 164, 22, 10, GOLD, sw),
        F('M56 173 L200 173 L200 178 L56 178 Z', GOLD_HI),
        # 하단 받침대 (크리스마스 트리 그린)
        rr(34, 290, 188, 20, 10, PINE, sw),
        # 중앙 다이얼 받침판 (gacha_handle 중심: 128, 229 → 512x640 기준 256, 458)
        rr(82, 198, 92, 62, 16, CREAM, sw * 0.9),
        C(128, 229, 25, CREAM2, sw * 0.8),
        # 오른쪽 코인 투입구 (코인 슬라이드 타겟: 192, 223 → 512x640 기준 384, 446)
        rr(180, 202, 24, 42, 6, GOLD, sw * 0.75),
        rr(189, 210, 6, 26, 3, DARK, 0),
        # 왼쪽 상품 배출구 (캡슐 배출 시작: 79, 262 → 512x640 기준 158, 524)
        rr(52, 242, 54, 44, 10, PINE2, sw * 0.85),
        rr(58, 248, 42, 24, 6, '#264a2c', 0),
        rr(56, 274, 46, 8, 4, GOLD, sw * 0.6),
    ])


def svg_gacha_handle():
    # 160x160 (viewBox 0 0 100 100), center = (50, 50)
    return ''.join([
        C(50, 50, 38, GOLD, SW),
        C(50, 50, 29, CREAM, SW * 0.75),
        rr(12, 40, 76, 20, 10, SANTA_R, SW),
        F('M18 44 L82 44 L82 49 L18 49 Z', SANTA_HI),
        C(50, 50, 9, GOLD, SW * 0.75),
        C(50, 50, 3.5, WHITE, 0),
    ])


def svg_gacha_balls():
    # 360x260 (viewBox 0 0 180 130) — 돔 내부 구슬 묶음 (중앙에 산타 대박 캡슐!)
    sw = 3.8
    def mini_cap(cx, cy, r, top_col, bot_col, rot=0, santa=False):
        g = []
        g.append(f'<g transform="rotate({rot} {cx} {cy})">')
        cid = f'c_{int(cx)}_{int(cy)}'
        g.append(f'<clipPath id="{cid}"><circle cx="{cx}" cy="{cy}" r="{r}"/></clipPath>')
        g.append(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{bot_col}"/>')
        g.append(f'<g clip-path="url(#{cid})"><rect x="{cx - r - 2}" y="{cy - r - 2}" width="{r * 2 + 4}" height="{r + 2}" fill="{top_col}"/></g>')
        g.append(f'<line x1="{cx - r}" y1="{cy}" x2="{cx + r}" y2="{cy}" stroke="{DARK}" stroke-width="{sw * 0.85}"/>')
        g.append(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{DARK}" stroke-width="{sw}"/>')
        g.append(C(cx, cy, r * 0.24, GOLD if santa else CREAM2, sw * 0.65))
        g.append(F(f'M{cx - r * 0.55:.1f} {cy - r * 0.45:.1f} Q{cx - r * 0.25:.1f} {cy - r * 0.72:.1f} {cx + r * 0.1:.1f} {cy - r * 0.65:.1f} Q{cx - r * 0.25:.1f} {cy - r * 0.45:.1f} {cx - r * 0.55:.1f} {cy - r * 0.45:.1f} Z', WHITE))
        if santa:
            # 미니 산타 모자 + 폼폼
            g.append(P(f'M{cx - 12:.1f} {cy - r + 2:.1f} Q{cx:.1f} {cy - r - 14:.1f} {cx + 12:.1f} {cy - r + 2:.1f} Z', SANTA_R, sw * 0.75))
            g.append(C(cx + 9, cy - r - 8, 4.5, SNOW, sw * 0.6))
        g.append('</g>')
        return ''.join(g)

    balls = [
        (52, 48, 20, PURP, CREAM2, -20, False),
        (92, 42, 20, ICE, CREAM2, 15, False),
        (130, 50, 20, BLUE, CREAM2, 30, False),
        (36, 76, 21, PINE, CREAM2, -35, False),
        (74, 72, 21, BLUE, CREAM2, 12, False),
        (114, 72, 21, PINK, CREAM2, -15, False),
        (146, 78, 20, GOLD, CREAM2, 25, False),
        (54, 102, 21, PINE, CREAM2, -12, False),
        (128, 102, 21, PURP, CREAM2, 18, False),
        (91, 98, 23, SANTA_R, SNOW, -4, True),
    ]
    return ''.join(mini_cap(*b) for b in balls)


# =====================================================================
# 6. 캡슐 3등급 (닫힘 / 상단 반구 / 하단 반구) + 광선 이펙트
# =====================================================================
def svg_capsule(tier='common', part='full'):
    """tier: common | rare | jackpot(산타 캡슐), part: full | top | bot"""
    cfg = {
        'common':  dict(top=BLUE, top_hi=SKY, bot=CREAM2, bot_sh='#e9dcc2', band=CREAM, btn=BLUE2, santa=False, stars=False),
        'rare':    dict(top=PURP, top_hi=LAV, bot='#ffeef3', bot_sh='#f0cdd8', band=GOLD, btn=PINK, santa=False, stars=True),
        'jackpot': dict(top=SANTA_R, top_hi=SANTA_HI, bot=SNOW, bot_sh=SNOW_SH, band=PINE, btn=GOLD, santa=True, stars=True),
    }[tier]

    cx, cy, r = 50, 55, 33
    out = []

    def draw_top():
        t = []
        t.append(P(f'M{cx - r} {cy} A{r} {r} 0 0 1 {cx + r} {cy} Z', cfg['top'], SW))
        t.append(L(f'M{cx - 21} {cy - 12} Q{cx - 14} {cy - 23} {cx - 2} {cy - 25}', 5.0, WHITE))
        if cfg['santa']:
            # 하얀 털 테두리 밴드 + 초록 리본 띠 + 미니 산타 모자 꼬리 & 폼폼!
            t.append(P(f'M{cx - 16} {cy - r + 4} Q{cx} {cy - r - 18} {cx + 22} {cy - r - 8} Q{cx + 18} {cy - r + 4} {cx + 12} {cy - r + 4} Z', SANTA_R, SW * 0.85))
            t.append(C(cx + 24, cy - r - 6, 7.5, SNOW, SW * 0.75))
            t.append(rr(cx - 19, cy - r - 1, 38, 8, 4, SNOW, SW * 0.65))
            t.append(P(f'M{cx - r} {cy - 5} L{cx + r} {cy - 5} L{cx + r} {cy + 2} L{cx - r} {cy + 2} Z', cfg['band'], SW * 0.75))
            t.append(star(cx, cy - 16, 7.5, GOLD_HI, sw=2.4))
        else:
            t.append(P(f'M{cx - r} {cy - 4} L{cx + r} {cy - 4} L{cx + r} {cy + 2} L{cx - r} {cy + 2} Z', cfg['band'], SW * 0.75))
            if cfg['stars']:
                t.append(sparkle(cx + 14, cy - 16, 6.5, WHITE, sw=2.2))
        return ''.join(t)

    def draw_bot():
        b = []
        b.append(P(f'M{cx - r} {cy} A{r} {r} 0 0 0 {cx + r} {cy} Z', cfg['bot'], SW))
        b.append(f'<clipPath id="botClip"><path d="M{cx - r} {cy} A{r} {r} 0 0 0 {cx + r} {cy} Z"/></clipPath>')
        b.append(f'<g clip-path="url(#botClip)">{F(f"M{cx - r} {cy + 14} Q{cx} {cy + 26} {cx + r} {cy + 10} L{cx + r} {cy + r + 4} L{cx - r} {cy + r + 4} Z", cfg["bot_sh"])}</g>')
        b.append(f'<path d="M{cx - r} {cy} A{r} {r} 0 0 0 {cx + r} {cy} Z" fill="none" stroke="{DARK}" stroke-width="{SW}" stroke-linejoin="round"/>')
        return ''.join(b)

    if part == 'bot':
        out.append(draw_bot())
        out.append(E(cx, cy, r - 2, 5.5, '#cbbba0', SW * 0.65))
    elif part == 'top':
        out.append(draw_top())
        out.append(C(cx, cy, 8.5, WHITE, SW * 0.8))
        out.append(C(cx, cy, 4.2, cfg['btn'], SW * 0.5))
    else:
        out.append(draw_bot())
        out.append(draw_top())
        out.append(C(cx, cy, 9.0, WHITE, SW * 0.85))
        out.append(C(cx, cy, 4.5, cfg['btn'], SW * 0.55))
        if tier == 'jackpot':
            out.append(sparkle(86, 22, 8.5, GOLD, sw=2.4))
            out.append(sparkle(14, 28, 6.5, ICE, sw=2.0))
        elif tier == 'rare':
            out.append(sparkle(84, 22, 7.0, LAV, sw=2.2))

    return ''.join(out)


def svg_capsule_glow():
    cx, cy = 50, 50
    out = ['<defs><radialGradient id="rg"><stop offset="0%" stop-color="#ffffff" stop-opacity="0.95"/>'
           '<stop offset="45%" stop-color="#fff4c4" stop-opacity="0.65"/>'
           '<stop offset="100%" stop-color="#ffd56b" stop-opacity="0"/></radialGradient></defs>']
    out.append(f'<circle cx="{cx}" cy="{cy}" r="48" fill="url(#rg)"/>')
    for i in range(12):
        a0 = math.radians(i * 30 - 7)
        a1 = math.radians(i * 30 + 7)
        r_out = 48 if i % 2 == 0 else 36
        x1, y1 = cx + r_out * math.cos(a0), cy + r_out * math.sin(a0)
        x2, y2 = cx + r_out * math.cos(a1), cy + r_out * math.sin(a1)
        op = 0.55 if i % 2 == 0 else 0.35
        out.append(f'<path d="M{cx} {cy} L{x1:.1f} {y1:.1f} L{x2:.1f} {y2:.1f} Z" fill="#ffffff" opacity="{op}"/>')
    out.append(f'<circle cx="{cx}" cy="{cy}" r="18" fill="#ffffff" opacity="0.85"/>')
    return ''.join(out)


# =====================================================================
# 7. 이벤트 상단 장식 배너 (event_banner.png, 880x180 — 크리스마스 테마)
# =====================================================================
def svg_event_banner():
    # viewBox 0 0 440 90 -> 880x180
    sw = 4.2
    return ''.join([
        # 양쪽 크리스마스 그린 리본 꼬리
        P('M12 24 L54 24 L54 74 L12 74 L26 49 Z', PINE, sw),
        P('M428 24 L386 24 L386 74 L428 74 L414 49 Z', PINE, sw),
        # 메인 배너 판 (크리스마스 레드 테두리 + 눈꽃 크림 내부)
        rr(40, 12, 360, 66, 22, SANTA_R2, sw),
        f'<rect x="44" y="15" width="352" height="54" rx="18" fill="{SANTA_R}" stroke="none"/>',
        f'<rect x="52" y="21" width="336" height="42" rx="14" fill="{CREAM}" stroke="{DARK}" stroke-width="2.6"/>',
        # 양쪽 호랑가시나무 잎 & 열매 장식
        holly(48, 18, s=0.9, sw=2.4),
        holly(392, 18, s=0.9, sw=2.4),
        # 양쪽 황금 별 & 눈꽃 반짝이 포인트
        star(74, 42, 11, GOLD, sw=2.6),
        star(366, 42, 11, GOLD, sw=2.6),
        sparkle(36, 68, 5.5, ICE, sw=1.8),
        sparkle(404, 68, 5.5, ICE, sw=1.8),
    ])


def save_both(img, unity_rel, res_rel):
    p1 = os.path.join(ART, unity_rel)
    p2 = os.path.join(EVENT_RES, res_rel)
    os.makedirs(os.path.dirname(p1), exist_ok=True)
    os.makedirs(os.path.dirname(p2), exist_ok=True)
    img.save(p1)
    img.save(p2)
    print(f'[OK] {unity_rel} ({img.size[0]}x{img.size[1]})')
    return img


def build_preview_sheet(items):
    """전체 검수 시트 (이벤트/리소스/event_1st_sheet.png)"""
    from PIL import ImageDraw, ImageFont
    cols = 4
    cw, ch = 260, 290
    rows = (len(items) + cols - 1) // cols
    sheet = Image.new('RGBA', (cols * cw + 30, rows * ch + 30), (245, 236, 218, 255))
    draw = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype(os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Font', 'Jua-Regular.ttf'), 20)
    except Exception:
        font = ImageFont.load_default()

    for i, (label, im) in enumerate(items):
        r, c = i // cols, i % cols
        x0, y0 = 15 + c * cw, 15 + r * ch
        draw.rounded_rectangle([x0 + 8, y0 + 8, x0 + cw - 8, y0 + ch - 8], radius=16, fill=(255, 250, 240, 255), outline=(215, 198, 170, 255), width=2)
        thumb = im.copy()
        thumb.thumbnail((cw - 48, ch - 82), Image.LANCZOS)
        tx = x0 + (cw - thumb.width) // 2
        ty = y0 + 22 + ((ch - 82) - thumb.height) // 2
        sheet.alpha_composite(thumb, (tx, ty))
        bbox = draw.textbbox((0, 0), label, font=font)
        tw = bbox[2] - bbox[0]
        draw.text((x0 + (cw - tw) // 2, y0 + ch - 44), label, fill=(59, 40, 28, 255), font=font)

    out = os.path.join(EVENT_RES, 'event_1st_sheet.png')
    sheet.save(out)
    print(f'[OK] 검수 시트 저장: {out}')


def main():
    os.makedirs(EVENT_ART, exist_ok=True)
    os.makedirs(EVENT_RES, exist_ok=True)

    pv_norm, pv_angry = build_santa_skin()

    supply_im = save_both(render_svg(svg_supply_event_01(), 256, 256), 'Supply/supply_event_01.png', 'Supply/supply_event_01.png')
    icon_ev = save_both(render_svg(svg_icon_event(), 256, 256), 'Event/icon_event.png', 'Event/icon_event.png')
    coin_im = save_both(render_svg(svg_event_coin(), 256, 256), 'Event/event_coin.png', 'Event/event_coin.png')

    mach_im = save_both(render_svg(svg_gacha_machine(), 512, 640, 256, 320, wob=0.6), 'Event/gacha_machine.png', 'Event/gacha_machine.png')
    hdl_im = save_both(render_svg(svg_gacha_handle(), 160, 160, 100, 100, wob=0.4), 'Event/gacha_handle.png', 'Event/gacha_handle.png')
    balls_im = save_both(render_svg(svg_gacha_balls(), 360, 260, 180, 130, wob=0.4), 'Event/gacha_balls.png', 'Event/gacha_balls.png')

    # 뽑기통 완성 조립 미리보기 (검수용)
    mach_comp = Image.new('RGBA', (512, 640), (0, 0, 0, 0))
    mach_comp.alpha_composite(balls_im, (76, 128))
    mach_comp.alpha_composite(mach_im, (0, 0))
    hdl_s = hdl_im.resize((96, 96), Image.LANCZOS)
    mach_comp.alpha_composite(hdl_s, (256 - 48, 458 - 48))
    mach_comp.save(os.path.join(EVENT_RES, 'preview_gacha_assembled.png'))

    caps = {}
    for tier in ('common', 'rare', 'jackpot'):
        for part in ('full', 'top', 'bot'):
            suf = '' if part == 'full' else '_' + part
            fn = f'capsule_{tier}{suf}.png'
            caps[(tier, part)] = save_both(
                render_svg(svg_capsule(tier, part), 256, 256, 100, 100, wob=0.4),
                f'Event/{fn}', f'Event/{fn}'
            )

    glow_im = save_both(render_svg(svg_capsule_glow(), 256, 256, 100, 100, wob=0.0), 'Event/capsule_glow.png', 'Event/capsule_glow.png')
    banner_im = save_both(render_svg(svg_event_banner(), 880, 180, 440, 90, wob=0.45), 'Event/event_banner.png', 'Event/event_banner.png')

    build_preview_sheet([
        ('산타클로스 (기본)', pv_norm),
        ('산타클로스 (화남)', pv_angry),
        ('크리스마스 선물 상자', supply_im),
        ('이벤트 HUD 아이콘', icon_ev),
        ('크리스마스 코인', coin_im),
        ('뽑기통 (조립)', mach_comp),
        ('뽑기통 다이얼', hdl_im),
        ('돔 내부 구슬', balls_im),
        ('일반 캡슐', caps[('common', 'full')]),
        ('희귀 캡슐', caps[('rare', 'full')]),
        ('대박 캡슐 (산타)', caps[('jackpot', 'full')]),
        ('대박 캡슐 (개봉 상)', caps[('jackpot', 'top')]),
        ('대박 캡슐 (개봉 하)', caps[('jackpot', 'bot')]),
        ('개봉 광선 이펙트', glow_im),
        ('이벤트 상단 배너', banner_im),
    ])


if __name__ == '__main__':
    main()

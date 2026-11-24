# -*- coding: utf-8 -*-
"""이벤트 1차(크리스마스 산타 뽑기 대축제) 인게임 적용 화면 시안 5종 생성기.

실제 카치건 게임 스크린샷(본진_밸런스_적용_그림/26a_halt.jpg) · Jua-Regular 폰트 ·
크리스마스/산타 리소스(이벤트/리소스/)를 1080x2340(2x) 해상도로 합성 후
540x1170으로 LANCZOS 축소하여 실제 게임 화면과 동일한 선명도로 출력합니다.

출력 위치: 이벤트/리소스/
  - mockup_01_hud_battle.png  : 메인 전투 화면 ([이벤트] HUD 아이콘 + 산타클로스 착용 전투)
  - mockup_02_gacha_main.png  : 이벤트 팝업 — [뽑기통] 탭
  - mockup_03_gacha_open.png  : 대박 캡슐 개봉 & 산타클로스 획득 연출 화면
  - mockup_04_missions.png    : 이벤트 팝업 — [이벤트 미션] 탭 (1~14일차)
  - mockup_05_collection.png  : 기존 [컬렉션] 통합 화면 (코스튬·보급품 '이벤트 획득' + 안내 상자)

사용: python tools/event_1st_mockups.py
"""
import os, math
from PIL import Image, ImageDraw, ImageFont, ImageEnhance, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
ART = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Art')
KIT = os.path.join(ART, 'Kit')
RES = os.path.join(ROOT, '이벤트', '리소스')
FONT_PATH = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Font', 'Jua-Regular.ttf')
BG_BATTLE = os.path.join(ROOT, '본진_밸런스_적용_그림', '26a_halt.jpg')

W, H = 1080, 2340  # 2x native canvas -> downsampled to 540x1170

# 카치건 UI 팔레트
INK = (44, 29, 19, 255)
WHITE = (255, 255, 255, 255)
CREAM = (255, 245, 223, 255)
CREAM_BOX = (247, 234, 206, 255)
CREAM_INNER = (255, 250, 238, 255)
GOLD = (255, 214, 84, 255)
GOLD_SH = (232, 184, 54, 255)
AMBER = (244, 174, 78, 255)
AMBER_SH = (214, 144, 52, 255)
BROWN_TAB = (156, 108, 66, 255)
BROWN_TAB_SH = (128, 86, 50, 255)
GREEN = (126, 200, 104, 255)
GREEN_SH = (98, 168, 78, 255)
GREEN_DEEP = (82, 142, 76, 255)
GREEN_DEEP_SH = (62, 114, 58, 255)
MINT = (48, 168, 124, 255)
MINT_SOFT = (224, 248, 236, 255)
RED = (226, 94, 82, 255)
RED_SH = (192, 68, 58, 255)
SKY = (122, 194, 240, 255)
MUTED = (126, 106, 88, 255)
GRAY_BTN = (176, 166, 148, 255)
GRAY_BTN_SH = (146, 136, 118, 255)
BAR_BG = (76, 54, 38, 255)
BAR_FILL = (138, 208, 88, 255)
CARD_WOOD = (182, 132, 80, 255)
CARD_WOOD_HI = (212, 162, 106, 255)

_fonts = {}
def F(sz):
    if sz not in _fonts:
        _fonts[sz] = ImageFont.truetype(FONT_PATH, sz)
    return _fonts[sz]


def load_rgba(path, size=None):
    im = Image.open(path).convert('RGBA')
    if size:
        im = im.resize(size, Image.LANCZOS)
    return im


def paste_fit(dst, src, box, pad=0):
    x0, y0, x1, y1 = box
    mw, mh = max(1, (x1 - x0) - pad * 2), max(1, (y1 - y0) - pad * 2)
    s = src.copy()
    s.thumbnail((mw, mh), Image.LANCZOS)
    tx = x0 + (x1 - x0 - s.width) // 2
    ty = y0 + (y1 - y0 - s.height) // 2
    dst.alpha_composite(s, (tx, ty))


def text_out(draw, pos, txt, sz, fill=WHITE, stroke=INK, sw=5, anchor='mm'):
    draw.text(pos, txt, font=F(sz), fill=fill, stroke_width=sw, stroke_fill=stroke, anchor=anchor)


def text_flat(draw, pos, txt, sz, fill=INK, anchor='mm'):
    draw.text(pos, txt, font=F(sz), fill=fill, anchor=anchor)


def rrect(draw, box, r, fill, outline=INK, w=7, shade=None, shade_h=12):
    x0, y0, x1, y1 = box
    draw.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=fill)
    if shade:
        # bottom inner bevel strip
        sh_y0 = max(y0 + r // 2, y1 - shade_h)
        draw.rounded_rectangle([x0 + 3, sh_y0, x1 - 3, y1 - 3], radius=max(4, r - 3), fill=shade)
        # cover upper lip of shade so only bottom stays shaded
        draw.rectangle([x0 + 3, sh_y0, x1 - 3, y1 - shade_h + 6], fill=fill)
    if outline and w > 0:
        draw.rounded_rectangle([x0, y0, x1, y1], radius=r, outline=outline, width=w)


def draw_badge(dst, cx, cy, r=24):
    d = ImageDraw.Draw(dst)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=RED, outline=INK, width=5)
    text_out(d, (cx, cy + 1), '!', int(r * 1.45), WHITE, INK, sw=4)


def draw_x_btn(dst, cx, cy, sz=80):
    d = ImageDraw.Draw(dst)
    h = sz // 2
    rrect(d, (cx - h, cy - h, cx + h, cy + h), 20, RED, INK, 6, RED_SH, 10)
    # draw crisp X
    m = 18
    d.line([(cx - h + m, cy - h + m), (cx + h - m, cy + h - m)], fill=INK, width=15)
    d.line([(cx + h - m, cy - h + m), (cx - h + m, cy + h - m)], fill=INK, width=15)
    d.line([(cx - h + m, cy - h + m), (cx + h - m, cy + h - m)], fill=WHITE, width=7)
    d.line([(cx + h - m, cy - h + m), (cx - h + m, cy + h - m)], fill=WHITE, width=7)


def draw_pbar(draw, box, ratio, text=None, fill=BAR_FILL, txt_sz=26):
    x0, y0, x1, y1 = box
    h = y1 - y0
    r = h // 2
    draw.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=BAR_BG, outline=INK, width=5)
    fw = int((x1 - x0 - 10) * max(0.0, min(1.0, ratio)))
    if fw > 10:
        draw.rounded_rectangle([x0 + 5, y0 + 5, x0 + 5 + fw, y1 - 5], radius=max(4, r - 4), fill=fill)
    if text:
        text_out(draw, ((x0 + x1) // 2, (y0 + y1) // 2 + 1), text, txt_sz, WHITE, INK, sw=4)


def base_battle_with_santa(add_event_icon=True):
    """실제 26a_halt.jpg 배경 위에 산타클로스 3마리 + 좌측 [이벤트] HUD 아이콘 합성."""
    bg = Image.open(BG_BATTLE).convert('RGBA').resize((W, H), Image.LANCZOS)
    d = ImageDraw.Draw(bg)

    # 1) 기존 천사 날개 카피바라 3마리 영역을 흙 색(237,210,165)으로 깔끔하게 덮기 (말풍선은 보존!)
    dirt = (237, 210, 165, 255)
    # 위 카피바라 (말풍선 시작 y=986 x=196 건드리지 않게)
    d.rectangle([0, 770, 315, 985], fill=dirt)
    d.rectangle([0, 985, 195, 1118], fill=dirt)  # 가운데 카피바라 머리 위 천사 링까지 완전히 지움
    # 가운데 카피바라 (말풍선 아래 y=1096~1350)
    d.rectangle([0, 1098, 305, 1345], fill=dirt)
    # 아래 카피바라
    d.rectangle([0, 1365, 295, 1640], fill=dirt)

    # 작은 흙 돌멩이/풀잎 디테일 자연스럽게 복원
    d.ellipse([214, 1546, 282, 1590], fill=(208, 189, 158, 255), outline=INK, width=5)
    d.ellipse([2, 1412, 68, 1456], fill=(208, 189, 158, 255), outline=INK, width=5)

    # 2) 산타클로스 카피바라 3마리 배치 (위/가운데 화난 표정, 아래 기본 표정)
    santa_norm = load_rgba(os.path.join(RES, 'preview_skin_18.png'))
    santa_angry = load_rgba(os.path.join(RES, 'preview_skin_18_angry.png'))
    sz = (288, 288)
    s_n = santa_norm.resize(sz, Image.LANCZOS)
    s_a = santa_angry.resize(sz, Image.LANCZOS)
    bg.alpha_composite(s_a, (28, 760))
    bg.alpha_composite(s_a, (22, 1068))
    bg.alpha_composite(s_n, (28, 1360))

    # 말풍선 테두리/텍스트가 약간 겹칠 수 있으니 원본 말풍선 그대로 복원
    orig = Image.open(BG_BATTLE).convert('RGBA').resize((W, H), Image.LANCZOS)
    speech_crop = orig.crop((196, 984, 518, 1106))
    bg.alpha_composite(speech_crop, (196, 984))

    # 3) HUD 좌측 상단 [이벤트] 아이콘 (미션 바로 아래: x=24, y=512, 크기 88x94)
    if add_event_icon:
        bx, by, bw, bh = 24, 512, 88, 94
        # TileBtn 황금/따뜻한 베이지 타일 (상점·미션과 완벽 통일)
        rrect(d, (bx, by, bx + bw, by + bh), 20, (252, 200, 108, 255), INK, 6, (224, 162, 74, 255), 14)
        ev_ico = load_rgba(os.path.join(RES, 'Event', 'icon_event.png'))
        paste_fit(bg, ev_ico, (bx + 6, by + 4, bx + bw - 6, by + bh - 8))
        # 아래 라벨 "이벤트" + D-21 뱃지
        text_out(d, (bx + bw // 2, by + bh + 20), '이벤트', 26, WHITE, INK, sw=5)
        rrect(d, (bx + 8, by + bh + 38, bx + bw - 8, by + bh + 66), 12, RED, INK, 4)
        text_out(d, (bx + bw // 2, by + bh + 52), 'D-21', 20, WHITE, INK, sw=3)
        draw_badge(bg, bx + bw - 4, by + 6, r=18)

    return bg


def popup_shell(bg, title='크리스마스 이벤트', active_tab=0):
    """실제 카치건 팝업 프레임(어두운 배경 + 크림 창 + 금색 타이틀 + X 버튼 + 배너 + 2탭)."""
    canvas = bg.copy()
    dim = Image.new('RGBA', (W, H), (0, 0, 0, 148))
    canvas.alpha_composite(dim)
    d = ImageDraw.Draw(canvas)

    # 메인 팝업 창 (1010x1660 기준: x=35..1045, y=310..2020)
    px0, py0, px1, py1 = 38, 300, 1042, 2020
    rrect(d, (px0, py0, px1, py1), 38, CREAM, INK, 8)

    # 상단 금색 타이틀 필 (22l_relic.jpg 스타일)
    tx0, ty0, tx1, ty1 = 230, py0 - 54, 850, py0 + 52
    rrect(d, (tx0, ty0, tx1, ty1), 46, GOLD, INK, 8, GOLD_SH, 14)
    text_out(d, ((tx0 + tx1) // 2, (ty0 + ty1) // 2), title, 50, WHITE, INK, sw=7)

    # 우측 상단 X 닫기 버튼
    draw_x_btn(canvas, px1 - 24, py0 + 24, sz=84)

    # 상단 크리스마스 장식 배너 (event_banner.png)
    banner = load_rgba(os.path.join(RES, 'Event', 'event_banner.png'))
    b_box = (px0 + 44, py0 + 78, px1 - 44, py0 + 244)
    paste_fit(canvas, banner, b_box)
    text_out(d, (W // 2, (b_box[1] + b_box[3]) // 2 + 2), '산타 뽑기 대축제 | 남은 기간 D-21', 32, INK, WHITE, sw=3)

    # 2개 탭 ([뽑기통] | [이벤트 미션])
    ty_t0, ty_t1 = py0 + 260, py0 + 344
    t1 = (px0 + 54, ty_t0, W // 2 - 14, ty_t1)
    t2 = (W // 2 + 14, ty_t0, px1 - 54, ty_t1)
    for idx, (tb, label) in enumerate([(t1, '뽑기통'), (t2, '이벤트 미션')]):
        act = (idx == active_tab)
        col = AMBER if act else BROWN_TAB
        sh = AMBER_SH if act else BROWN_TAB_SH
        rrect(d, tb, 22, col, INK, 7, sh, 12)
        text_out(d, ((tb[0] + tb[2]) // 2, (tb[1] + tb[3]) // 2), label, 36, WHITE, INK, sw=6)
    if active_tab == 0:
        draw_badge(canvas, t2[2] - 8, t2[1] + 6, r=20)
    else:
        draw_badge(canvas, t1[2] - 8, t1[1] + 6, r=20)

    return canvas, (px0, py0, px1, py1)


# =====================================================================
# 시안 1: 메인 전투 화면 + HUD [이벤트] 아이콘 + 산타클로스 착용
# =====================================================================
def make_mockup_01():
    im = base_battle_with_santa(add_event_icon=True)
    # 우측 상단/좌측에 깔끔한 시안 포인트 말풍선 표시 없이 실제 화면 그대로!
    return im


# =====================================================================
# 시안 2: 이벤트 팝업 — [뽑기통] 탭
# =====================================================================
def make_mockup_02(bg):
    canvas, (px0, py0, px1, py1) = popup_shell(bg, '크리스마스 이벤트', active_tab=0)
    d = ImageDraw.Draw(canvas)

    # 코인 보유 바 + [? 확률 정보] 버튼
    iy0, iy1 = py0 + 366, py0 + 444
    rrect(d, (px0 + 54, iy0, px0 + 500, iy1), 22, CREAM_BOX, INK, 6)
    coin = load_rgba(os.path.join(RES, 'Event', 'event_coin.png'))
    paste_fit(canvas, coin, (px0 + 68, iy0 + 6, px0 + 136, iy1 - 6))
    text_flat(d, (px0 + 150, (iy0 + iy1) // 2 + 2), '보유 코인', 30, MUTED, anchor='lm')
    text_out(d, (px0 + 468, (iy0 + iy1) // 2 + 2), '12', 42, GOLD, INK, sw=6, anchor='rm')

    rb = (px1 - 280, iy0 + 4, px1 - 54, iy1 - 4)
    rrect(d, rb, 20, CREAM_INNER, INK, 6, CREAM_BOX, 8)
    text_flat(d, ((rb[0] + rb[2]) // 2, (rb[1] + rb[3]) // 2 + 1), '? 확률 정보', 29, INK)

    # 중앙 뽑기통 스테이지 배경 (따뜻한 파스텔 겨울 하늘 + 바닥 타원)
    sy0, sy1 = py0 + 462, py0 + 1140
    rrect(d, (px0 + 54, sy0, px1 - 54, sy1), 30, (235, 245, 252, 255), INK, 6)
    # 부드러운 눈 언덕 + 눈송이 점
    d.ellipse([px0 + 120, sy1 - 110, px1 - 120, sy1 - 16], fill=(214, 232, 244, 255))
    for sx, sy, sr in [(160, 520, 9), (220, 590, 6), (890, 515, 10), (850, 610, 7), (195, 760, 8), (880, 790, 8), (150, 960, 6)]:
        d.ellipse([sx - sr, py0 + sy - sr, sx + sr, py0 + sy + sr], fill=WHITE)

    # 조립된 산타 뽑기통 중앙 배치
    mach = load_rgba(os.path.join(RES, 'preview_gacha_assembled.png'))
    paste_fit(canvas, mach, (px0 + 160, sy0 + 16, px1 - 160, sy1 - 22))

    # 좌측/우측 대박 보상 미리보기 작은 뱃지 카드
    santa_pv = load_rgba(os.path.join(RES, 'preview_skin_18.png'))
    gift_pv = load_rgba(os.path.join(RES, 'Supply', 'supply_event_01.png'))

    lc = (px0 + 78, sy0 + 42, px0 + 250, sy0 + 244)
    rrect(d, lc, 20, CREAM_INNER, INK, 5)
    rrect(d, (lc[0] + 10, lc[1] + 10, lc[2] - 10, lc[1] + 46), 12, RED, INK, 4)
    text_out(d, ((lc[0] + lc[2]) // 2, lc[1] + 28), '대박 0.5%', 22, WHITE, INK, sw=4)
    paste_fit(canvas, santa_pv, (lc[0] + 16, lc[1] + 48, lc[2] - 16, lc[3] - 36))
    text_flat(d, ((lc[0] + lc[2]) // 2, lc[3] - 18), '산타클로스', 24, INK)

    rc = (px1 - 250, sy0 + 42, px1 - 78, sy0 + 244)
    rrect(d, rc, 20, CREAM_INNER, INK, 5)
    rrect(d, (rc[0] + 10, rc[1] + 10, rc[2] - 10, rc[1] + 46), 12, RED, INK, 4)
    text_out(d, ((rc[0] + rc[2]) // 2, rc[1] + 28), '대박 1.0%', 22, WHITE, INK, sw=4)
    paste_fit(canvas, gift_pv, (rc[0] + 24, rc[1] + 52, rc[2] - 24, rc[3] - 36))
    text_flat(d, ((rc[0] + rc[2]) // 2, rc[3] - 18), '선물 상자', 24, INK)

    # 300회 누적 뽑기 천장 카드
    cy0, cy1 = py0 + 1160, py0 + 1344
    rrect(d, (px0 + 54, cy0, px1 - 54, cy1), 24, CREAM_BOX, INK, 6)
    text_flat(d, (px0 + 82, cy0 + 36), '누적 뽑기 확정 보상 (천장)', 29, INK, anchor='lm')
    text_out(d, (px1 - 250, cy0 + 36), '42 / 300', 32, GOLD, INK, sw=5, anchor='rm')
    draw_pbar(d, (px0 + 82, cy0 + 68, px1 - 248, cy0 + 114), 42 / 300, '14%', fill=AMBER, txt_sz=24)
    text_flat(d, (px0 + 82, cy0 + 148), '300회 달성 시 산타클로스 + 크리스마스 선물 상자 확정 지급!', 23, MUTED, anchor='lm')

    # 천장 보상 아이콘 2개 (우측)
    for idx, ico in enumerate([santa_pv, gift_pv]):
        ix0 = px1 - 234 + idx * 84
        rrect(d, (ix0, cy0 + 38, ix0 + 76, cy0 + 114), 16, CREAM_INNER, INK, 5)
        paste_fit(canvas, ico, (ix0 + 5, cy0 + 43, ix0 + 71, cy0 + 109))
    rrect(d, (px1 - 228, cy0 + 122, px1 - 72, cy0 + 158), 12, RED, INK, 4)
    text_out(d, (px1 - 150, cy0 + 140), '300회 확정', 21, WHITE, INK, sw=3)

    # 1회 뽑기 / 10회 뽑기 메인 버튼
    by0, by1 = py0 + 1368, py0 + 1510
    b1 = (px0 + 54, by0, W // 2 - 14, by1)
    b10 = (W // 2 + 14, by0, px1 - 54, by1)
    rrect(d, b1, 26, AMBER, INK, 7, AMBER_SH, 14)
    text_out(d, ((b1[0] + b1[2]) // 2, by0 + 46), '1회 뽑기', 40, WHITE, INK, sw=6)
    paste_fit(canvas, coin, (b1[0] + 128, by0 + 76, b1[0] + 184, by0 + 130))
    text_out(d, (b1[0] + 245, by0 + 104), '코인 x 1', 30, CREAM_INNER, INK, sw=5)

    rrect(d, b10, 26, GREEN, INK, 7, GREEN_SH, 14)
    text_out(d, ((b10[0] + b10[2]) // 2, by0 + 46), '10회 뽑기', 40, WHITE, INK, sw=6)
    paste_fit(canvas, coin, (b10[0] + 116, by0 + 76, b10[0] + 172, by0 + 130))
    text_out(d, (b10[0] + 244, by0 + 104), '코인 x 10', 30, CREAM_INNER, INK, sw=5)

    # 하단 추가 코인 수급 버튼 2개 (광고 무료 코인 / 다이아 교환)
    sy_b0, sy_b1 = py0 + 1534, py0 + 1628
    sb1 = (px0 + 54, sy_b0, W // 2 - 14, sy_b1)
    sb2 = (W // 2 + 14, sy_b0, px1 - 54, sy_b1)
    rrect(d, sb1, 22, GREEN_DEEP, INK, 6, GREEN_DEEP_SH, 12)
    text_out(d, ((sb1[0] + sb1[2]) // 2, (sy_b0 + sy_b1) // 2), '+ 광고 무료 코인 (3/3)', 28, WHITE, INK, sw=5)

    rrect(d, sb2, 22, SKY, INK, 6, (94, 166, 214, 255), 12)
    text_out(d, ((sb2[0] + sb2[2]) // 2, (sy_b0 + sy_b1) // 2), '+ 다이아 교환 (100)', 28, WHITE, INK, sw=5)

    # 하단 종료 안내 문구
    text_flat(d, (W // 2, py1 - 50), '* 이벤트 종료 시 미사용 코인은 1코인당 30다이아로 자동 정산됩니다.', 23, MUTED)
    return canvas


# =====================================================================
# 시안 3: 대박 캡슐 개봉 & 산타클로스 획득 연출 화면
# =====================================================================
def make_mockup_03(gacha_im):
    canvas = gacha_im.copy()
    dim = Image.new('RGBA', (W, H), (18, 10, 6, 188))
    canvas.alpha_composite(dim)
    d = ImageDraw.Draw(canvas)

    # 1) 중앙 방사형 황금 광선 (capsule_glow.png — 전체 넓게 퍼지는 빛)
    glow = load_rgba(os.path.join(RES, 'Event', 'capsule_glow.png'), (1220, 1220))
    canvas.alpha_composite(glow, (W // 2 - 610, 1040 - 610))

    # 2) 날아가는 캡슐 상단/하단 반구 (Step 4 분리 연출 — 카드 위/아래로 또렷하게!)
    cap_top = load_rgba(os.path.join(RES, 'Event', 'capsule_jackpot_top.png'), (360, 360)).rotate(-16, resample=Image.BICUBIC, expand=True)
    cap_bot = load_rgba(os.path.join(RES, 'Event', 'capsule_jackpot_bot.png'), (330, 330)).rotate(14, resample=Image.BICUBIC, expand=True)
    canvas.alpha_composite(cap_top, (W // 2 - cap_top.width // 2 + 18, 228))
    canvas.alpha_composite(cap_bot, (W // 2 - cap_bot.width // 2 - 12, 1420))

    # 3) 상단 "★ 대박 당첨! ★" 리본/타이틀
    rrect(d, (210, 566, 870, 674), 44, RED, INK, 8, RED_SH, 14)
    text_out(d, (W // 2, 620), '★ 대박 당첨! ★', 54, GOLD, INK, sw=8)

    # 4) 중앙 보상 카드 (산타클로스 코스튬)
    cx0, cy0, cx1, cy1 = 150, 712, 930, 1446
    rrect(d, (cx0, cy0, cx1, cy1), 40, CREAM, GOLD, 10)
    d.rounded_rectangle([cx0 - 6, cy0 - 6, cx1 + 6, cy1 + 6], radius=44, outline=INK, width=7)

    # 내부 산타 배경 원 + 산타클로스 일러스트
    d.ellipse([W // 2 - 195, cy0 + 45, W // 2 + 195, cy0 + 435], fill=(255, 232, 186, 255), outline=GOLD_SH, width=6)
    santa_pv = load_rgba(os.path.join(RES, 'preview_skin_18.png'))
    paste_fit(canvas, santa_pv, (W // 2 - 180, cy0 + 52, W // 2 + 180, cy0 + 412))

    # NEW 뱃지
    rrect(d, (cx0 + 44, cy0 + 44, cx0 + 210, cy0 + 102), 20, MINT, INK, 5)
    text_out(d, (cx0 + 127, cy0 + 73), 'NEW 코스튬', 26, WHITE, INK, sw=4)

    text_out(d, (W // 2, cy0 + 485), '산타클로스', 52, WHITE, INK, sw=7)
    rrect(d, (cx0 + 58, cy0 + 538, cx1 - 58, cy0 + 616), 20, CREAM_BOX, INK, 5)
    text_flat(d, (W // 2, cy0 + 577), '보유 효과: 공격력 +25% / 공격속도 +15% / 금전 +10%', 25, INK)
    text_flat(d, (W // 2, cy0 + 662), '[컬렉션 > 코스튬]에 영구 등록되었습니다!', 28, MINT)

    # 하단 확인 버튼 + [바로 장착]
    b_ok = (180, 1740, 520, 1854)
    b_eq = (560, 1740, 900, 1854)
    rrect(d, b_ok, 28, AMBER, INK, 7, AMBER_SH, 14)
    text_out(d, ((b_ok[0] + b_ok[2]) // 2, (b_ok[1] + b_ok[3]) // 2), '확인', 40, WHITE, INK, sw=6)
    rrect(d, b_eq, 28, GREEN, INK, 7, GREEN_SH, 14)
    text_out(d, ((b_eq[0] + b_eq[2]) // 2, (b_eq[1] + b_eq[3]) // 2), '바로 장착', 40, WHITE, INK, sw=6)

    text_out(d, (W // 2, 1920), '화면을 터치하면 연출을 건너뜁니다', 26, (235, 224, 206, 255), INK, sw=4)
    return canvas


# =====================================================================
# 시안 4: 이벤트 팝업 — [이벤트 미션] 탭 (1~14일차)
# =====================================================================
def make_mockup_04(bg):
    canvas, (px0, py0, px1, py1) = popup_shell(bg, '크리스마스 이벤트', active_tab=1)
    d = ImageDraw.Draw(canvas)

    # 1~14일차 순차 해금 스트립
    dy0, dy1 = py0 + 366, py0 + 522
    rrect(d, (px0 + 54, dy0, px1 - 54, dy1), 24, CREAM_BOX, INK, 6)

    days = [
        ('1일 완료', 'done'), ('2일 완료', 'done'), ('3일차', 'cur'),
        ('4일', 'lock'), ('5일', 'lock'), ('6일', 'lock'), ('~14일', 'lock')
    ]
    dw = 114
    gap = 12
    sx0 = px0 + 76
    for i, (lbl, st) in enumerate(days):
        x0 = sx0 + i * (dw + gap)
        x1 = x0 + dw
        y0, y1 = dy0 + 18, dy0 + 92
        if st == 'done':
            rrect(d, (x0, y0, x1, y1), 18, GREEN, INK, 5, GREEN_SH, 8)
            text_out(d, ((x0 + x1) // 2, (y0 + y1) // 2), lbl, 22, WHITE, INK, sw=4)
        elif st == 'cur':
            rrect(d, (x0, y0 - 4, x1, y1 + 4), 18, RED, GOLD, 6, RED_SH, 8)
            d.rounded_rectangle([x0 - 3, y0 - 7, x1 + 3, y1 + 7], radius=20, outline=INK, width=5)
            text_out(d, ((x0 + x1) // 2, (y0 + y1) // 2), lbl, 26, WHITE, INK, sw=5)
        else:
            rrect(d, (x0, y0, x1, y1), 18, GRAY_BTN, INK, 5, GRAY_BTN_SH, 8)
            text_out(d, ((x0 + x1) // 2, (y0 + y1) // 2), lbl, 22, (245, 240, 232, 255), INK, sw=4)

    text_flat(d, (W // 2, dy1 - 28), '* 현재 일차(3일차) 미션 5종을 모두 완료하면 4일차가 열려요! (총 14일 / 무료 70코인)', 22, MUTED)

    # 일일 미션 5종 카드
    coin = load_rgba(os.path.join(RES, 'Event', 'event_coin.png'))
    missions = [
        ('1. 접속 하기', 1, 1, 'claim'),
        ('2. 좀비 2,000마리 잡기', 1240, 2000, 'go'),
        ('3. 비밀던전(광산) 이용 2회', 1, 2, 'go'),
        ('4. 보스 던전 이용 2회', 0, 2, 'go'),
        ('5. 친구 던전 이용 2회', 2, 2, 'done'),
    ]
    my = py0 + 544
    mh = 186
    mgap = 22
    for title, cur, tgt, st in missions:
        box = (px0 + 54, my, px1 - 54, my + mh)
        card_col = (244, 248, 228, 255) if st == 'claim' else (238, 226, 204, 255) if st == 'done' else CREAM_INNER
        rrect(d, box, 26, card_col, INK, 6, CREAM_BOX if st == 'go' else None, 10)

        # 왼쪽 코인 보상 타일
        ct = (box[0] + 22, my + 24, box[0] + 150, my + 162)
        rrect(d, ct, 20, (255, 242, 202, 255), INK, 5)
        paste_fit(canvas, coin, (ct[0] + 16, ct[1] + 8, ct[2] - 16, ct[1] + 98))
        text_out(d, ((ct[0] + ct[2]) // 2, ct[3] - 22), '코인 +1', 24, GOLD, INK, sw=4)

        # 가운데 미션명 + 진행도 바
        mx0 = ct[2] + 26
        mx1 = box[2] - 244
        text_out(d, (mx0, my + 56), title, 33, WHITE if st == 'claim' else INK, INK if st == 'claim' else WHITE, sw=5 if st == 'claim' else 2, anchor='lm')
        p_txt = f'{cur:,} / {tgt:,}'
        draw_pbar(d, (mx0, my + 96, mx1, my + 148), cur / tgt, p_txt, fill=BAR_FILL if cur >= tgt else AMBER, txt_sz=25)

        # 우측 액션 버튼
        ab = (box[2] - 222, my + 40, box[2] - 24, my + 146)
        if st == 'claim':
            rrect(d, ab, 22, GREEN, INK, 6, GREEN_SH, 12)
            text_out(d, ((ab[0] + ab[2]) // 2, (ab[1] + ab[3]) // 2), '받기', 36, WHITE, INK, sw=6)
            draw_badge(canvas, ab[2] - 4, ab[1] + 4, r=18)
        elif st == 'go':
            rrect(d, ab, 22, AMBER, INK, 6, AMBER_SH, 12)
            text_out(d, ((ab[0] + ab[2]) // 2, (ab[1] + ab[3]) // 2), '바로가기', 31, WHITE, INK, sw=5)
        else:
            rrect(d, ab, 22, GRAY_BTN, INK, 6, GRAY_BTN_SH, 10)
            text_out(d, ((ab[0] + ab[2]) // 2, (ab[1] + ab[3]) // 2), '수령 완료', 28, WHITE, INK, sw=4)

        my += mh + mgap

    # 하단 요약 바
    fb = (px0 + 54, py1 - 122, px1 - 54, py1 - 38)
    rrect(d, fb, 20, CREAM_BOX, INK, 5)
    text_flat(d, (W // 2, (fb[1] + fb[3]) // 2), '현재 진행: 3일차 (완료 2 / 5) | 누적 무료 코인 획득 11 / 70', 27, INK)
    return canvas


# =====================================================================
# 시안 5: 기존 [컬렉션] 메뉴 통합 (코스튬 '이벤트 획득' + 보급품 + 안내 상자)
# =====================================================================
def make_mockup_05(bg):
    canvas = bg.copy()
    dim = Image.new('RGBA', (W, H), (0, 0, 0, 148))
    canvas.alpha_composite(dim)
    d = ImageDraw.Draw(canvas)

    px0, py0, px1, py1 = 38, 300, 1042, 2020
    rrect(d, (px0, py0, px1, py1), 38, CREAM, INK, 8)
    # 상단 오렌지/금색 바 (19e_gem_short.jpg 컬렉션 스타일)
    rrect(d, (px0, py0, px1, py0 + 96), 34, AMBER, INK, 8)
    d.rectangle([px0 + 8, py0 + 62, px1 - 8, py0 + 96], fill=AMBER)
    d.line([(px0, py0 + 96), (px1, py0 + 96)], fill=INK, width=7)
    text_out(d, (W // 2, py0 + 48), '컬렉션', 46, WHITE, INK, sw=7)
    draw_x_btn(canvas, px1 - 48, py0 + 48, sz=68)

    # 4탭: 코스튬(선택) | 카피친구 | 보급품 | 도감
    tabs = ['코스튬', '카피친구', '보급품', '도감']
    tw = 214
    for i, nm in enumerate(tabs):
        tx0 = px0 + 44 + i * (tw + 18)
        tb = (tx0, py0 + 124, tx0 + tw, py0 + 202)
        act = (i == 0)
        rrect(d, tb, 20, AMBER if act else BROWN_TAB, INK, 6, AMBER_SH if act else BROWN_TAB_SH, 10)
        text_out(d, ((tb[0] + tb[2]) // 2, (tb[1] + tb[3]) // 2), nm, 32, WHITE, INK, sw=5)

    # 보유 효과 합계 바
    rrect(d, (px0 + 44, py0 + 224, px1 - 44, py0 + 322), 22, BROWN_TAB, INK, 6)
    text_out(d, (W // 2, py0 + 254), '보유 효과 합계', 27, GOLD, INK, sw=4)
    text_out(d, (W // 2, py0 + 294), '공격력 +105% / 공격속도 +66% / 금전 획득량 +33%', 26, WHITE, INK, sw=4)

    # 코스튬 카드 4열 샘플 (15 상어 잠옷 · 16 줄무늬 고양이 · 17 해적 선장 · 18 산타클로스!)
    prev_dir = os.path.join(ROOT, 'tools', '_preview')
    cards = [
        ('상어 잠옷', '다이아 39,000', os.path.join(prev_dir, 'doodle_capy15.png'), False),
        ('줄무늬 고양이', '다이아 42,900', os.path.join(prev_dir, 'doodle_capy16.png'), False),
        ('해적 선장', '다이아 46,800', os.path.join(prev_dir, 'doodle_capy17.png'), False),
        ('산타클로스', '이벤트 획득', os.path.join(RES, 'preview_skin_18.png'), True),
    ]
    cw, ch = 216, 300
    cy0 = py0 + 346
    for i, (nm, price, img_p, is_ev) in enumerate(cards):
        cx0 = px0 + 44 + i * (cw + 16)
        cbox = (cx0, cy0, cx0 + cw, cy0 + ch)
        if is_ev:
            rrect(d, cbox, 22, (255, 240, 210, 255), MINT, 8, (238, 214, 174, 255), 10)
            d.rounded_rectangle([cx0 - 4, cy0 - 4, cx0 + cw + 4, cy0 + ch + 4], radius=24, outline=INK, width=5)
        else:
            rrect(d, cbox, 22, CARD_WOOD, INK, 6)
        if os.path.exists(img_p):
            im_c = load_rgba(img_p)
            # tools/_preview has cream background; preview_skin_18 is transparent
            paste_fit(canvas, im_c, (cx0 + 18, cy0 + 16, cx0 + cw - 18, cy0 + 196))
        if is_ev:
            rrect(d, (cx0 + 14, cy0 + 12, cx0 + 114, cy0 + 46), 12, RED, INK, 4)
            text_out(d, (cx0 + 64, cy0 + 29), 'EVENT', 20, WHITE, INK, sw=3)
        text_out(d, (cx0 + cw // 2, cy0 + 224), nm, 27, WHITE, INK, sw=5)
        if is_ev:
            rrect(d, (cx0 + 14, cy0 + 246, cx0 + cw - 14, cy0 + 286), 14, MINT, INK, 4)
            text_out(d, (cx0 + cw // 2, cy0 + 266), price, 24, WHITE, INK, sw=4)
        else:
            text_out(d, (cx0 + cw // 2, cy0 + 266), price, 23, GOLD, INK, sw=4)

    # 구분선 + 하단: 보급품 탭 미리보기 (Supply_26 크리스마스 선물 상자)
    sy_bar = py0 + 674
    rrect(d, (px0 + 44, sy_bar, px1 - 44, sy_bar + 150), 24, CREAM_BOX, INK, 6)
    gift_pv = load_rgba(os.path.join(RES, 'Supply', 'supply_event_01.png'))
    rrect(d, (px0 + 68, sy_bar + 20, px0 + 178, sy_bar + 130), 20, MINT_SOFT, MINT, 6)
    paste_fit(canvas, gift_pv, (px0 + 76, sy_bar + 28, px0 + 170, sy_bar + 122))
    rrect(d, (px0 + 196, sy_bar + 24, px0 + 292, sy_bar + 58), 12, MINT, INK, 4)
    text_out(d, (px0 + 244, sy_bar + 41), '이벤트', 22, WHITE, INK, sw=3)
    text_flat(d, (px0 + 306, sy_bar + 41), '크리스마스 선물 상자 (보급품 #26)', 28, INK, anchor='lm')
    text_flat(d, (px0 + 196, sy_bar + 84), '공격 +40% / 속도 +10% / 금전 +25% / 보스 +15%', 24, MUTED, anchor='lm')
    text_flat(d, (px0 + 196, sy_bar + 118), '[보급품] 탭에도 동일하게 "이벤트 획득" 버튼 표시', 22, MINT, anchor='lm')
    eb = (px1 - 240, sy_bar + 36, px1 - 66, sy_bar + 114)
    rrect(d, eb, 18, MINT, INK, 5)
    text_out(d, ((eb[0] + eb[2]) // 2, (eb[1] + eb[3]) // 2), '이벤트 획득', 25, WHITE, INK, sw=4)

    # 하단 중앙: 미보유 상태에서 터치 시 열리는 ConfirmPopup.AskBox 시안!
    mx0, my0, mx1, my1 = 110, py0 + 884, 970, py0 + 1630
    # 그림자
    d.rounded_rectangle([mx0 + 10, my0 + 14, mx1 + 10, my1 + 14], radius=34, fill=(0, 0, 0, 90))
    rrect(d, (mx0, my0, mx1, my1), 34, CREAM_INNER, INK, 8)
    # 상단 오렌지 헤더 (19e_gem_short.jpg ConfirmPopup 동일 스타일)
    rrect(d, (mx0, my0, mx1, my0 + 92), 30, AMBER, INK, 8)
    d.rectangle([mx0 + 8, my0 + 60, mx1 - 8, my0 + 92], fill=AMBER)
    d.line([(mx0, my0 + 92), (mx1, my0 + 92)], fill=INK, width=7)
    text_out(d, (W // 2, my0 + 46), '이벤트 한정 코스튬', 40, WHITE, INK, sw=6)
    draw_x_btn(canvas, mx1 - 46, my0 + 46, sz=62)

    santa_pv = load_rgba(os.path.join(RES, 'preview_skin_18.png'))
    paste_fit(canvas, santa_pv, (W // 2 - 95, my0 + 108, W // 2 + 95, my0 + 278))
    text_flat(d, (W // 2, my0 + 306), '산타클로스', 38, INK)
    text_flat(d, (W // 2, my0 + 358), '크리스마스 이벤트 뽑기에서 획득할 수 있어요!', 29, RED)

    # 보유 효과 박스 (19e_gem_short.jpg 동일 디자인)
    fx0, fy0, fx1, fy1 = mx0 + 58, my0 + 398, mx1 - 58, my0 + 566
    rrect(d, (fx0, fy0, fx1, fy1), 20, CREAM_INNER, AMBER_SH, 5)
    text_flat(d, (fx0 + 26, fy0 + 34), '보유 효과', 25, MUTED, anchor='lm')
    d.line([(fx0 + 20, fy0 + 60), (fx1 - 20, fy0 + 60)], fill=(235, 222, 198, 255), width=3)
    text_flat(d, (fx0 + 26, fy0 + 114), '공격력 +25%  /  공격속도 +15%  /  금전 +10%', 29, INK, anchor='lm')

    # [이벤트로 이동] 녹색 버튼
    gb = (W // 2 - 190, my1 - 134, W // 2 + 190, my1 - 36)
    rrect(d, gb, 24, GREEN, INK, 7, GREEN_SH, 12)
    text_out(d, ((gb[0] + gb[2]) // 2, (gb[1] + gb[3]) // 2), '이벤트로 이동', 38, WHITE, INK, sw=6)

    return canvas


def save_540(im, name):
    out = os.path.join(RES, name)
    small = im.convert('RGBa').resize((540, 1170), Image.LANCZOS).convert('RGBA')
    small.save(out)
    print(f'[OK] {name} (540x1170)')
    return small


def main():
    os.makedirs(RES, exist_ok=True)
    bg = base_battle_with_santa(add_event_icon=True)

    m1 = make_mockup_01()
    m2 = make_mockup_02(bg)
    m3 = make_mockup_03(m2)
    m4 = make_mockup_04(bg)
    m5 = make_mockup_05(bg)

    s1 = save_540(m1, 'mockup_01_hud_battle.png')
    s2 = save_540(m2, 'mockup_02_gacha_main.png')
    s3 = save_540(m3, 'mockup_03_gacha_open.png')
    s4 = save_540(m4, 'mockup_04_missions.png')
    s5 = save_540(m5, 'mockup_05_collection.png')

    # 5장 한눈에 보기 가로 파노라마 시트 (mockup_overview.png)
    items = [
        ('1. 전투 화면 + [이벤트] HUD', s1),
        ('2. 이벤트 팝업 [뽑기통]', s2),
        ('3. 대박 캡슐 개봉 연출', s3),
        ('4. 이벤트 팝업 [일일 미션]', s4),
        ('5. [컬렉션] 통합 + 이동 상자', s5),
    ]
    cw, ch = 310, 672
    pad, gap, top_h, bot_h = 24, 18, 20, 52
    ow = pad * 2 + cw * len(items) + gap * (len(items) - 1)
    oh = top_h + ch + bot_h + pad
    ov = Image.new('RGBA', (ow, oh), (245, 236, 218, 255))
    od = ImageDraw.Draw(ov)
    lf = ImageFont.truetype(FONT_PATH, 24)
    for i, (lbl, im) in enumerate(items):
        x = pad + i * (cw + gap)
        y = top_h
        thumb = im.resize((cw, ch), Image.LANCZOS)
        od.rounded_rectangle([x - 4, y - 4, x + cw + 4, y + ch + 4], radius=18, fill=INK)
        ov.alpha_composite(thumb, (x, y))
        od.text((x + cw // 2, y + ch + 28), lbl, font=lf, fill=(59, 40, 28, 255), anchor='mm')
    ov_path = os.path.join(RES, 'mockup_overview.png')
    ov.save(ov_path)
    print(f'[OK] mockup_overview.png ({ow}x{oh})')


if __name__ == '__main__':
    main()

# -*- coding: utf-8 -*-
"""11-24 이벤트 보상 아이콘 퀄업 (사용자 "보상 아이콘 이미지 퀄업") — 밝은 낙서풍, 256x256 투명 PNG.

Kachi_Gun/Assets/Resources/Art/Event/ 에 씀:
  reward_gold_s   골드 주머니 (골드 x300)      reward_gold_l   골드 상자 (골드 x800)
  reward_gem_s    다이아 3알 (40)              reward_gem_l    다이아 주머니 (150 · 겹칠 때 대신 받는 다이아)
  reward_shard    균열의 파편 무더기            reward_cards    카피친구 카드 2장 (어떤 친구인지 모를 때)
  reward_card     카드 판 (그 위에 받은 친구 얼굴을 코드가 얹음)
  reward_ammo     탄약 상자 + ? (랜덤 총알 · 등급 글자는 코드가 얹음 — 홈 화면 SSS 랜덤 총알 아이콘도)
  reward_medal    총알 메달 바탕 (밝은 회색 — 코드가 등급 색으로 물들이고 총알 그림을 얹음)
미리보기: tools/_preview/event_rewards.png (지금 ↔ 새 그림)

사용: PowerShell 에서  $env:PYTHONUTF8='1'; python tools/event_rewards_art.py
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(__file__))
from doodle_art import ART, ROOT
from event_1st_art import (render_svg, P, L, C, E, F, rr, star, sparkle, SW, DARK,
                           GOLD, GOLD2, GOLD_HI, SACK, SACK2, BLUE, BLUE2, SKY, ICE, ICE_HI,
                           PURP, PURP2, LAV, CREAM, CREAM2, WHITE, SANTA_R)

OUT = os.path.join(ART, 'Event')
BROWN, BROWN2, BROWN3 = '#c99260', '#a87347', '#8a5e3c'
ORANGE, ORANGE2 = '#f2ad55', '#d98f3c'
BRASS, BRASS2 = '#e6b85c', '#c4923a'
VEL, VEL2 = '#8fb3e0', '#6d92c4'    # 다이아 주머니 (차분한 파랑)


def coin(cx, cy, r, sw=None):
    sw = sw or SW * 0.8
    return C(cx, cy, r, GOLD, sw) + f'<circle cx="{cx}" cy="{cy}" r="{r * .58}" fill="none" stroke="{GOLD2}" stroke-width="{r * .2:.2f}"/>'


def gem(cx, cy, s, fill=BLUE, sw=SW * 0.8):
    """다이아 한 알 (윗면 사다리꼴 + 아래 뾰족) — 결 선 + 왼쪽 위 밝은 면"""
    def p(x, y): return f'{cx + x * s:.1f} {cy + y * s:.1f}'
    body = P(f'M{p(-.45, -.48)} L{p(.45, -.48)} L{p(.82, -.06)} L{p(0, .84)} L{p(-.82, -.06)} Z', fill, sw)
    hi = F(f'M{p(-.45, -.48)} L{p(-.16, -.48)} L{p(-.34, -.06)} L{p(-.82, -.06)} Z', ICE_HI)
    facets = L(f'M{p(-.82, -.06)} L{p(.82, -.06)} M{p(-.2, -.48)} L{p(-.36, -.06)} L{p(0, .84)} L{p(.36, -.06)} L{p(.2, -.48)}', sw * 0.55)
    return body + hi + facets


def sack(fill, fill2, x0=0, y0=0):
    """끈으로 묶은 주머니 (몸 · 아래 그늘 · 목 주름 · 끈)"""
    g = f'<g transform="translate({x0},{y0})">'
    g += P('M33 46 Q12 62 20 82 Q28 95 50 95 Q72 95 80 82 Q88 62 67 46 Z', fill, SW)
    g += F('M22 80 Q30 91 50 91 Q70 91 78 80 Q76 88 66 91 L34 91 Q24 88 22 80 Z', fill2)
    g += P('M34 28 Q42 36 50 33 Q58 36 66 28 L70 44 Q50 52 30 44 Z', fill, SW * 0.9)
    g += L('M31 45 Q50 53 69 45', SW * 1.9) + L('M31 45 Q50 53 69 45', SW * 0.9, '#f0d49a')
    g += L('M62 49 Q70 58 66 64', SW * 1.3) + L('M62 49 Q70 58 66 64', SW * 0.5, '#f0d49a')
    return g + '</g>'


def svg_gold_s():
    return ''.join([
        coin(41, 27, 10), coin(58, 24, 10),            # 주머니 입구로 삐죽 나온 동전
        sack(SACK, SACK2),
        coin(50, 71, 15),                               # 앞면 큰 동전 무늬
        coin(82, 84, 9),                                # 옆에 굴러 나온 동전
        sparkle(18, 30, 8, GOLD_HI, sw=2.4), sparkle(84, 34, 6, WHITE, sw=2.2),
    ])


def svg_gold_l():
    s = []
    # 열린 뚜껑 (뒤)
    s.append(P('M14 44 L18 20 Q50 6 82 20 L86 44 Z', BROWN, SW))
    s.append(F('M20 40 L23 23 Q50 12 77 23 L80 40 Z', BROWN3))
    # 넘치는 동전 무더기
    for cx, cy, r in ((26, 42, 10), (74, 42, 10), (38, 36, 11), (62, 36, 11), (50, 28, 12), (32, 46, 9), (68, 46, 9), (50, 42, 11)):
        s.append(coin(cx, cy, r))
    # 상자 몸
    s.append(rr(12, 46, 76, 44, 7, BROWN, SW))
    s.append(F('M16 78 L84 78 L84 86 L16 86 Z', BROWN2))
    s.append(L('M14 62 L86 62', SW * 0.6))
    # 금속 띠 · 자물쇠
    s.append(rr(22, 46, 10, 44, 2, GOLD, SW * 0.7))
    s.append(rr(68, 46, 10, 44, 2, GOLD, SW * 0.7))
    s.append(rr(42, 52, 16, 18, 4, GOLD, SW * 0.8))
    s.append(C(50, 59, 2.6, DARK, 0) + F('M48.6 60 L51.4 60 L51.4 66 L48.6 66 Z', DARK))
    s.append(sparkle(12, 18, 8, GOLD_HI, sw=2.4))
    s.append(sparkle(90, 24, 6.5, WHITE, sw=2.2))
    return ''.join(s)


def svg_gem_s():
    return ''.join([
        gem(25, 62, 23), gem(75, 62, 23),
        gem(50, 46, 34),
        sparkle(80, 22, 8, WHITE, sw=2.4), sparkle(16, 30, 6, ICE, sw=2.2),
    ])


def svg_gem_l():
    return ''.join([
        gem(40, 24, 13), gem(60, 22, 14),               # 입구로 보이는 다이아
        sack(VEL, VEL2),
        gem(50, 70, 17),                                # 앞면 다이아 무늬
        gem(14, 86, 10), gem(86, 84, 11), gem(74, 90, 7),   # 쏟아진 다이아
        sparkle(18, 40, 7, WHITE, sw=2.2), sparkle(86, 46, 8, ICE_HI, sw=2.4),
    ])


def shard(cx, cy, s, rot, fill=PURP):
    pts = f'M{-.3 * s:.1f} {.9 * s:.1f} L{-.42 * s:.1f} {-.2 * s:.1f} L0 {-.95 * s:.1f} L{.4 * s:.1f} {-.25 * s:.1f} L{.3 * s:.1f} {.9 * s:.1f} Z'
    return (f'<g transform="translate({cx},{cy}) rotate({rot})">' + P(pts, fill, SW * 0.8)
            + F(f'M{-.3 * s:.1f} {.85 * s:.1f} L{-.4 * s:.1f} {-.2 * s:.1f} L0 {-.9 * s:.1f} L{-.05 * s:.1f} {.85 * s:.1f} Z', LAV)
            + L(f'M0 {-.9 * s:.1f} L{-.04 * s:.1f} {.86 * s:.1f}', SW * 0.45) + '</g>')


def svg_shard():
    return ''.join([
        E(50, 86, 34, 8, '#d9c9b0', SW * 0.8),          # 바닥 돌판
        shard(30, 62, 22, -24), shard(72, 62, 22, 22),
        shard(50, 52, 34, 0),
        sparkle(84, 22, 8, WHITE, sw=2.4), sparkle(16, 28, 6.5, LAV, sw=2.2),
    ])


def card(cx, cy, rot, w=46, h=62, fill=CREAM, inner='#fffaf0'):
    return (f'<g transform="translate({cx},{cy}) rotate({rot})">'
            + rr(-w / 2, -h / 2, w, h, 7, ORANGE, SW)
            + rr(-w / 2 + 6, -h / 2 + 6, w - 12, h - 12, 4, inner, SW * 0.5) + '</g>')


def paw(cx, cy, s):
    return (E(cx, cy + 4 * s, 9 * s, 7.5 * s, ORANGE2, SW * 0.55)
            + C(cx - 9 * s, cy - 5 * s, 3.6 * s, ORANGE2, SW * 0.5) + C(cx - 3 * s, cy - 10 * s, 3.6 * s, ORANGE2, SW * 0.5)
            + C(cx + 3 * s, cy - 10 * s, 3.6 * s, ORANGE2, SW * 0.5) + C(cx + 9 * s, cy - 5 * s, 3.6 * s, ORANGE2, SW * 0.5))


def svg_cards():
    return ''.join([
        card(36, 54, -14), card(62, 50, 10),
        f'<g transform="translate(62,50) rotate(10)">' + paw(0, 2, 1.1) + '</g>',
        sparkle(86, 18, 7.5, GOLD_HI, sw=2.4), sparkle(14, 22, 6, WHITE, sw=2.2),
    ])


def svg_card():
    # 뒤에 한 장이 더 비침 (카드 여러 장) · 앞 카드 안쪽은 비워 둠 (친구 얼굴을 코드가 얹음)
    return ''.join([
        card(58, 50, 9, 62, 84),
        card(48, 52, -4, 62, 84),
        sparkle(88, 14, 7, GOLD_HI, sw=2.2),
    ])


def bullet(x, y, rot, s=1.0):
    return (f'<g transform="translate({x},{y}) rotate({rot}) scale({s})">'
            + rr(-7, -2, 14, 22, 2, BRASS, SW * 0.6)
            + P('M-7 -2 Q-7 -15 0 -18 Q7 -15 7 -2 Z', '#d9894a', SW * 0.6)
            + L('M-7 4 L7 4', SW * 0.45)
            + F('M-4 0 L-1.5 0 L-1.5 18 L-4 18 Z', '#f5d58e') + '</g>')


def svg_ammo():
    s = [bullet(34, 34, -14), bullet(50, 28, 0, 1.08), bullet(66, 34, 14)]
    s.append(rr(12, 40, 76, 50, 7, BROWN, SW))                 # 나무 상자
    s.append(F('M16 78 L84 78 L84 86 L16 86 Z', BROWN2))
    s.append(L('M14 56 L86 56 M14 72 L86 72', SW * 0.5))         # 판자 줄
    s.append(rr(12, 40, 12, 50, 3, BROWN2, SW * 0.7) + rr(76, 40, 12, 50, 3, BROWN2, SW * 0.7))
    s.append(C(50, 65, 15, CREAM, SW * 0.8))                     # ? 딱지
    q = 'M44 60 Q44 53 50 53 Q56 53 56 59 Q56 63 51 65 L51 68'
    s.append(L(q, SW * 0.9, ORANGE2) + C(51, 73.5, 2.4, ORANGE2, 0))
    s.append(sparkle(88, 22, 8, GOLD_HI, sw=2.4))
    s.append(sparkle(12, 26, 6.5, WHITE, sw=2.2))
    return ''.join(s)


def svg_medal():
    # 물결 테두리 메달 (방사형 줄무늬 없음) — 밝은 회색 → 코드가 등급 색으로 물들임
    import math
    n, R, r2 = 14, 44, 39
    d = []
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n; am = (a0 + a1) / 2
        x0, y0 = 50 + r2 * math.cos(a0), 50 + r2 * math.sin(a0)
        xm, ym = 50 + R * 1.06 * math.cos(am), 50 + R * 1.06 * math.sin(am)
        x1, y1 = 50 + r2 * math.cos(a1), 50 + r2 * math.sin(a1)
        d.append((f'M{x0:.1f} {y0:.1f}' if i == 0 else '') + f' Q{xm:.1f} {ym:.1f} {x1:.1f} {y1:.1f}')
    return ''.join([
        P(''.join(d) + ' Z', '#ececec', SW),
        C(50, 50, 30, '#fafafa', SW * 0.7),
        F('M28 40 Q34 26 50 22 Q38 30 34 44 Z', WHITE),
    ])


ICONS = dict(reward_gold_s=svg_gold_s, reward_gold_l=svg_gold_l, reward_gem_s=svg_gem_s, reward_gem_l=svg_gem_l,
             reward_shard=svg_shard, reward_cards=svg_cards, reward_card=svg_card, reward_ammo=svg_ammo, reward_medal=svg_medal)
OLD = dict(reward_gold_s='UI/icon_money', reward_gold_l='UI/icon_money', reward_gem_s='UI/icon_gem', reward_gem_l='UI/icon_gem',
           reward_shard='Relic/shard', reward_cards='Friend/friend_card', reward_card='Friend/friend_card',
           reward_ammo='UI/icon_pistol', reward_medal=None)


def main():
    os.makedirs(OUT, exist_ok=True)
    made = {}
    for name, fn in ICONS.items():
        im = render_svg(fn(), 256, 256, wob=0.6, freq=0.035)
        im.save(os.path.join(OUT, name + '.png'))
        made[name] = im
        print('그림:', name)
    # 미리보기: 위 = 지금 그림 · 아래 = 새 그림 (게임 칸 크기 136)
    prev = os.path.join(ROOT, 'tools', '_preview'); os.makedirs(prev, exist_ok=True)
    cw = 170; sheet = Image.new('RGB', (cw * len(ICONS), 2 * cw + 30), '#fff4dc')
    dr = ImageDraw.Draw(sheet)
    try: font = ImageFont.truetype(os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Fonts', 'Jua-Regular.ttf'), 16)
    except Exception: font = None
    for i, name in enumerate(ICONS):
        if OLD[name]:
            o = Image.open(os.path.join(ART, OLD[name] + '.png')).convert('RGBA'); o.thumbnail((136, 136), Image.LANCZOS)
            sheet.paste(o, (i * cw + (cw - o.width) // 2, 10 + (136 - o.height) // 2), o)
        n = made[name].resize((136, 136), Image.LANCZOS)
        sheet.paste(n, (i * cw + 17, cw + 10), n)
        dr.text((i * cw + 8, 2 * cw + 6), name.replace('reward_', ''), fill='#3b281c', font=font)
    sheet.save(os.path.join(prev, 'event_rewards.png'))
    print('미리보기:', os.path.join(prev, 'event_rewards.png'))


if __name__ == '__main__':
    main()

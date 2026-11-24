# -*- coding: utf-8 -*-
"""11-24 이벤트 보상 아이콘 퀄업 (2차 폴리싱) — 밝은 낙서풍 + 입체 셀 음영 · 하이라이트 · 디테일, 256x256 투명 PNG.

Kachi_Gun/Assets/Resources/Art/Event/ 에 씀:
  reward_gold_s   골드 주머니 (골드 x300)      reward_gold_l   골드 상자 (골드 x800)
  reward_gem_s    다이아 3알 (40)              reward_gem_l    다이아 주머니 (150 · 겹칠 때 대신 받는 다이아)
  reward_shard    균열의 파편 무더기            reward_cards    카피친구 카드 2장 (어떤 친구인지 모를 때)
  reward_card     카드 판 (그 위에 받은 친구 얼굴을 코드가 얹음)
  reward_ammo     탄약 상자 + ? (랜덤 총알 · 등급 글자는 코드가 얹음 — 홈 화면 SSS 랜덤 총알 아이콘도)
  reward_medal    총알 메달 바탕 (밝은 무채색 — 코드가 등급 색으로 물들이고 총알 그림을 얹음)
미리보기: tools/_preview/event_rewards.png (지금 ↔ 새 그림)

사용: PowerShell 에서  $env:PYTHONUTF8='1'; python tools/event_rewards_art.py
"""
import math
import os, sys
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(__file__))
from doodle_art import ART, ROOT
from event_1st_art import (render_svg, P, L, C, E, F, rr, star, sparkle, SW, DARK,
                           GOLD, GOLD2, GOLD_HI, SACK, SACK2, BLUE, BLUE2, SKY, ICE, ICE_HI,
                           PURP, PURP2, LAV, CREAM, CREAM2, WHITE, SANTA_R)

OUT = os.path.join(ART, 'Event')
BROWN, BROWN_HI, BROWN2, BROWN3 = '#c9915d', '#e2ae7a', '#9f693d', '#54321c'
SACK_HI = '#f3cc90'
ORANGE, ORANGE_HI, ORANGE2 = '#f3b052', '#ffe19c', '#cb7d28'
BRASS, BRASS_HI, BRASS2 = '#efc358', '#fff3bd', '#c7922e'
COPPER, COPPER_HI, COPPER2 = '#e28b48', '#ffd8aa', '#b86228'
VEL, VEL_HI, VEL2, VEL_IN = '#7aa7e0', '#a9cdf8', '#527cb8', '#2d4670'
GOLD_SH = '#c88b16'
GEM_MID, GEM_SH, GEM_DEEP = '#78cbf9', '#52a3e8', '#3c85cf'
SHARD_HI, SHARD_LT, SHARD_MID, SHARD_SH = '#f7efff', '#d9bbff', '#b280f5', '#7c4ec2'


def ground_shadow(cx, cy, rx, ry, col='rgba(48,26,12,0.16)'):
    return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="{col}" stroke="none"/>'


def coin(cx, cy, r, sw=None):
    sw = sw or SW * 0.72
    return (
        C(cx, cy, r, GOLD, sw)
        + f'<path d="M{cx - r * .72:.1f} {cy + r * .28:.1f} A{r * .82:.1f} {r * .82:.1f} 0 0 0 {cx + r * .72:.1f} {cy - r * .35:.1f} A{r * .9:.1f} {r * .9:.1f} 0 0 1 {cx - r * .72:.1f} {cy + r * .28:.1f} Z" fill="{GOLD2}" opacity="0.72"/>'
        + f'<circle cx="{cx}" cy="{cy}" r="{r * .62:.1f}" fill="none" stroke="{GOLD2}" stroke-width="{max(1.2, r * .17):.2f}"/>'
        + f'<path d="M{cx - r * .55:.1f} {cy - r * .18:.1f} A{r * .6:.1f} {r * .6:.1f} 0 0 1 {cx + r * .18:.1f} {cy - r * .56:.1f}" fill="none" stroke="{GOLD_HI}" stroke-width="{max(1.4, r * .22):.2f}" stroke-linecap="round"/>'
        + f'<path d="M{cx:.1f} {cy - r * .32:.1f} L{cx:.1f} {cy + r * .32:.1f}" stroke="{GOLD_SH}" stroke-width="{max(1.0, r * .14):.2f}" stroke-linecap="round" opacity="0.65"/>'
    )


def gem(cx, cy, s, sw=None, rot=0):
    """입체 다면체 다이아 (5톤 크리스탈 면 분할 + 상단 광택)"""
    sw = sw or SW * 0.78
    def p(x, y): return f'{x * s:.1f} {y * s:.1f}'
    body = P(f'M{p(-.46, -.48)} L{p(.46, -.48)} L{p(.84, -.06)} L{p(0, .86)} L{p(-.84, -.06)} Z', BLUE, sw)
    # 윗면 테이블 + 왼쪽 밝은 크라운 + 오른쪽 어두운 크라운 + 아래 파빌리온 음영
    f_table = F(f'M{p(-.46, -.48)} L{p(.46, -.48)} L{p(.35, -.06)} L{p(-.35, -.06)} Z', '#c6f1ff')
    f_ul = F(f'M{p(-.46, -.48)} L{p(-.18, -.48)} L{p(-.35, -.06)} L{p(-.84, -.06)} Z', ICE_HI)
    f_ur = F(f'M{p(.20, -.48)} L{p(.46, -.48)} L{p(.84, -.06)} L{p(.35, -.06)} Z', GEM_SH)
    f_ll = F(f'M{p(-.84, -.06)} L{p(-.35, -.06)} L{p(0, .86)} Z', GEM_MID)
    f_mid = F(f'M{p(-.35, -.06)} L{p(.35, -.06)} L{p(0, .86)} Z', '#a8e4ff')
    f_lr = F(f'M{p(.35, -.06)} L{p(.84, -.06)} L{p(0, .86)} Z', GEM_DEEP)
    gleam = F(f'M{p(-.30, -.40)} L{p(.06, -.40)} L{p(-.06, -.12)} L{p(-.34, -.12)} Z', WHITE)
    facets = L(f'M{p(-.82, -.06)} L{p(.82, -.06)} M{p(-.20, -.47)} L{p(-.35, -.06)} L{p(0, .84)} L{p(.35, -.06)} L{p(.20, -.47)}', sw * 0.48)
    outer = P(f'M{p(-.46, -.48)} L{p(.46, -.48)} L{p(.84, -.06)} L{p(0, .86)} L{p(-.84, -.06)} Z', 'none', sw)
    t = f'translate({cx},{cy})' + (f' rotate({rot})' if rot else '')
    return f'<g transform="{t}">{body}{f_table}{f_ul}{f_ur}{f_ll}{f_mid}{f_lr}{gleam}{facets}{outer}</g>'


def sack_back(mouth_in, x0=0, y0=0):
    """주머니 입구 안쪽 어둠 (동전 · 다이아 뒤에 깔아 입체 개구부 표현)"""
    return (
        f'<g transform="translate({x0},{y0})">'
        + P('M30 29 Q50 22 70 29 L72 45 Q50 51 28 45 Z', mouth_in, SW * 0.85)
        + '</g>'
    )


def sack(fill, hi, sh, tie=GOLD, tie_hi=GOLD_HI, tie_sh=GOLD2, x0=0, y0=0):
    """입체 셀 음영 · 앞쪽 주름 깃 · 천 주름 · 리본 매듭이 있는 주머니"""
    g = f'<g transform="translate({x0},{y0})">'
    # 앞쪽 주름 깃 (입구 넘치는 보물 앞쪽을 살짝 감싸줌)
    collar_d = 'M30 33 Q40 39 50 36 Q60 39 70 33 L72 45 Q50 53 28 45 Z'
    g += P(collar_d, fill, SW * 0.85)
    g += F('M33 36 Q40 40 46 39 L45 45 Q38 46 32 43 Z', hi)
    g += L('M43 39 L42 45 M57 39 L58 45', SW * 0.3, DARK)
    g += P(collar_d, 'none', SW * 0.85)
    # 둥근 몸통
    body_d = 'M31 45 C12 58 14 80 23 88 C32 95 68 95 77 88 C86 80 88 58 69 45 Z'
    g += P(body_d, fill, SW)
    # 왼쪽 위 밝은 하이라이트 + 아래쪽 깊은 그늘
    g += F('M32 51 C21 60 21 73 26 80 C25 71 27 59 36 52 Z', hi)
    g += F('M22 79 C30 90 70 90 78 79 C77 88 68 92 50 92 C32 92 23 88 22 79 Z', sh)
    # 목 아래 천 주름선
    g += L('M40 50 Q37 56 35 60 M50 52 L50 58 M60 50 Q63 56 65 60', SW * 0.36, DARK)
    # 외곽선 깔끔히 다시 덮기
    g += P(body_d, 'none', SW)
    # 묶음 끈 (굵은 테두리 + 2톤 끈 + 매듭 + 양쪽 끝)
    g += L('M29 45 Q50 54 71 45', SW * 2.1, DARK)
    g += L('M29 45 Q50 54 71 45', SW * 1.15, tie)
    g += L('M33 46 Q46 50 57 48', SW * 0.42, tie_hi)
    # 리본/매듭 꼬리
    g += L('M63 49 Q73 56 71 64', SW * 1.45, DARK) + L('M63 49 Q73 56 71 64', SW * 0.68, tie)
    g += L('M61 50 Q64 59 60 66', SW * 1.35, DARK) + L('M61 50 Q64 59 60 66', SW * 0.6, tie_sh)
    g += C(62, 49, 4.4, tie, SW * 0.62) + C(61, 48, 1.4, tie_hi, 0)
    return g + '</g>'


def svg_gold_s():
    return ''.join([
        ground_shadow(52, 92, 34, 5.5),
        sack_back('#5a361a'),
        # 입구에서 넘쳐 보이는 동전 3개
        coin(39, 28, 10), coin(61, 27, 10), coin(50, 22, 11.2),
        sack(SACK, SACK_HI, SACK2, tie=SANTA_R, tie_hi='#f5988c', tie_sh='#b54034'),
        # 앞면 큰 골드 문양
        coin(50, 71, 15.2, SW * 0.72),
        # 옆에 굴러 나온 동전 2개
        coin(82, 84, 9.2, SW * 0.68),
        coin(72, 90, 6.2, SW * 0.58),
        sparkle(16, 28, 8.2, GOLD_HI, sw=2.3),
        sparkle(85, 32, 6.5, WHITE, sw=2.1),
    ])


def svg_gold_l():
    s = [ground_shadow(50, 91, 40, 5.5)]
    # 열린 아치 뚜껑 (뒤) + 황금 띠 + 어두운 안쪽
    s.append(P('M13 45 L17 20 Q50 5 83 20 L87 45 Z', BROWN, SW))
    s.append(P('M17 24 Q50 10 83 24 L84 31 Q50 18 16 31 Z', GOLD, SW * 0.65))
    s.append(L('M24 21 Q50 11 76 21', SW * 0.4, GOLD_HI))
    s.append(F('M19 43 L22 27 Q50 16 78 27 L81 43 Z', BROWN3))
    # 동전 뒤 은은한 황금빛
    s.append('<ellipse cx="50" cy="37" rx="28" ry="13" fill="#ffe999" opacity="0.55"/>')
    # 넘치는 동전 무더기 (뒤 → 앞)
    for cx, cy, r in (
        (26, 40, 9.5), (74, 40, 9.5),
        (37, 33, 10.5), (63, 33, 10.5), (50, 27, 11.5),
        (31, 44, 9.5), (69, 44, 9.5), (43, 40, 10.5), (57, 40, 10.5), (50, 44, 10.2),
    ):
        s.append(coin(cx, cy, r, SW * 0.62))
    # 상자 몸통 (나무 판자 음영 + 하이라이트)
    s.append(rr(12, 46, 76, 43, 7, BROWN, SW))
    s.append(F('M16 50 L84 50 L84 58 L16 58 Z', BROWN_HI))
    s.append(F('M16 76 L84 76 L84 86 L16 86 Z', BROWN2))
    s.append(L('M14 63 L86 63 M14 76 L86 76', SW * 0.48))
    # 위쪽 나무 테두리 턱
    s.append(rr(10, 44, 80, 9, 4, BROWN_HI, SW * 0.8))
    s.append(F('M14 46 L86 46 L86 48.5 L14 48.5 Z', '#f3caa0'))
    # 금속 띠 2개 (광택 + 리벳)
    for bx in (21, 69):
        s.append(rr(bx, 45, 10, 44, 2.5, GOLD, SW * 0.7))
        s.append(F(f'M{bx + 2} 48 L{bx + 4.5} 48 L{bx + 4.5} 85 L{bx + 2} 85 Z', GOLD_HI))
        s.append(F(f'M{bx + 7} 48 L{bx + 8.8} 48 L{bx + 8.8} 86 L{bx + 7} 86 Z', GOLD2))
        s.append(C(bx + 5, 55, 1.5, DARK, 0) + C(bx + 5, 81, 1.5, DARK, 0))
    # 자물쇠 판 + 열쇠 구멍
    s.append(rr(41, 50, 18, 21, 4.5, GOLD, SW * 0.78))
    s.append(F('M44 52.5 L55 52.5 L55 56 L44 56 Z', GOLD_HI))
    s.append(C(50, 58.5, 2.8, DARK, 0) + F('M48.4 59.5 L51.6 59.5 L52.2 66.5 L47.8 66.5 Z', DARK))
    s.append(sparkle(11, 17, 8.2, GOLD_HI, sw=2.3))
    s.append(sparkle(89, 21, 6.8, WHITE, sw=2.1))
    return ''.join(s)


def svg_gem_s():
    return ''.join([
        ground_shadow(50, 86, 36, 5.5, 'rgba(32,58,95,0.14)'),
        gem(24, 61, 24, SW * 0.76, rot=-14),
        gem(76, 61, 24, SW * 0.76, rot=14),
        gem(50, 47, 35, SW * 0.86, rot=0),
        sparkle(82, 20, 8.5, WHITE, sw=2.3),
        sparkle(16, 26, 6.6, ICE_HI, sw=2.1),
        star(41, 38, 4.2, WHITE, sw=0, n=4, k=0.28, rot=-90),
    ])


def svg_gem_l():
    return ''.join([
        ground_shadow(50, 92, 36, 5.5, 'rgba(32,55,90,0.15)'),
        sack_back(VEL_IN),
        # 입구로 넘치는 다면체 다이아 3알
        gem(38, 26, 13.5, SW * 0.62, rot=-13),
        gem(62, 26, 13.5, SW * 0.62, rot=13),
        gem(50, 20, 15.5, SW * 0.68, rot=0),
        sack(VEL, VEL_HI, VEL2, tie=GOLD, tie_hi=GOLD_HI, tie_sh=GOLD2),
        # 앞면 다이아 문양
        gem(50, 70, 18.5, SW * 0.7, rot=0),
        # 바닥에 쏟아진 다이아 2알 (캔버스 안쪽 안전 여백)
        gem(19, 83, 11.5, SW * 0.62, rot=-16),
        gem(81, 83, 12.0, SW * 0.62, rot=15),
        sparkle(15, 37, 7.0, WHITE, sw=2.1),
        sparkle(86, 40, 8.5, ICE_HI, sw=2.3),
    ])


def shard(cx, cy, s, rot):
    """4톤 다면체 수정 파편 (빛나는 모서리 · 라벤더 · 보라 · 깊은 자수정 음영)"""
    def p(x, y): return f'{x * s:.1f} {y * s:.1f}'
    pts = f'M{p(-.31, .90)} L{p(-.44, -.18)} L{p(0, -.96)} L{p(.42, -.22)} L{p(.31, .90)} Z'
    f_lt = F(f'M{p(-.31, .88)} L{p(-.43, -.18)} L{p(0, -.94)} L{p(-.03, .88)} Z', SHARD_LT)
    f_hi = F(f'M{p(-.40, -.16)} L{p(0, -.92)} L{p(-.12, -.14)} L{p(-.26, .62)} Z', SHARD_HI)
    f_sh = F(f'M{p(.16, -.54)} L{p(.41, -.22)} L{p(.30, .88)} L{p(.08, .88)} Z', SHARD_SH)
    gleam = L(f'M{p(-.25, -.05)} L{p(-.08, -.55)}', max(1.4, s * 0.085), WHITE)
    ridge = L(f'M{p(0, -.92)} L{p(-.03, .87)} M{p(-.41, -.18)} L{p(-.02, -.06)} L{p(.39, -.21)}', SW * 0.42, DARK)
    outer = P(pts, 'none', SW * 0.78)
    return f'<g transform="translate({cx},{cy}) rotate({rot})">{P(pts, SHARD_MID, SW * 0.78)}{f_lt}{f_hi}{f_sh}{gleam}{ridge}{outer}</g>'


def svg_shard():
    return ''.join([
        ground_shadow(50, 90, 38, 5.5, 'rgba(48,28,72,0.16)'),
        # 다면체 받침 돌판 (입체감 + 균열선)
        P('M13 82 Q16 74 30 73 L70 73 Q84 74 87 82 Q84 91 50 92 Q16 91 13 82 Z', '#b8acc9', SW * 0.8),
        F('M17 81 Q20 75 32 74.5 L68 74.5 Q80 75 83 81 Q70 84 50 84 Q30 84 17 81 Z', '#dcd4eb'),
        F('M16 83 Q30 89 50 89 Q70 89 84 83 Q81 90 50 90.5 Q19 90 16 83 Z', '#81709c'),
        L('M28 79 L35 84 M66 80 L73 84', SW * 0.34, '#604e7a'),
        # 뒤쪽 작은 보조 수정 2개
        shard(20, 67, 13, -38),
        shard(80, 67, 13, 36),
        # 중간 수정 2개 + 중앙 대형 수정
        shard(30, 59, 23.5, -23),
        shard(71, 59, 23.5, 22),
        shard(50, 48, 35.5, 0),
        sparkle(84, 20, 8.5, WHITE, sw=2.3),
        sparkle(15, 25, 6.6, LAV, sw=2.1),
        C(74, 34, 2.5, SHARD_HI, SW * 0.35),
    ])


def fancy_card(cx, cy, rot, w=48, h=64, border=ORANGE, inner='#fffdf7', accent='#f5e9d2', dots=True):
    """이중 베벨 금색 테두리 + 하단 부드러운 띠 + 네 모서리 점 장식 카드"""
    hw, hh = w / 2, h / 2
    g = [f'<g transform="translate({cx},{cy}) rotate({rot})">']
    g.append(rr(-hw, -hh, w, h, 7.5, border, SW * 0.92))
    # 테두리 상단 하이라이트 & 하단 음영 (모서리 곡선 안쪽으로 깔끔히 정렬)
    g.append(f'<rect x="{-hw + 7.5:.1f}" y="{-hh + 2.3:.1f}" width="{w - 15:.1f}" height="2.8" rx="1.4" fill="{ORANGE_HI}"/>')
    g.append(f'<rect x="{-hw + 7.5:.1f}" y="{hh - 5.1:.1f}" width="{w - 15:.1f}" height="2.8" rx="1.4" fill="{ORANGE2}"/>')
    # 안쪽 카드 바탕
    g.append(rr(-hw + 5.8, -hh + 5.8, w - 11.6, h - 11.6, 4.2, inner, SW * 0.48))
    # 안쪽 아래 살짝 크림 음영
    g.append(F(f'M{-hw + 7.2} {hh - 14.5} L{hw - 7.2} {hh - 14.5} L{hw - 7.2} {hh - 7.2} L{-hw + 7.2} {hh - 7.2} Z', accent))
    if dots:
        for dx, dy in ((-hw + 10, -hh + 10), (hw - 10, -hh + 10), (-hw + 10, hh - 10), (hw - 10, hh - 10)):
            g.append(C(dx, dy, 1.5, ORANGE2, 0))
    g.append('</g>')
    return ''.join(g)


def paw(cx, cy, s):
    return (
        E(cx, cy + 4 * s, 9.5 * s, 7.8 * s, ORANGE2, SW * 0.55)
        + E(cx - 2 * s, cy + 2 * s, 3.2 * s, 2.0 * s, ORANGE_HI, 0)
        + C(cx - 9.2 * s, cy - 5.2 * s, 3.8 * s, ORANGE2, SW * 0.48)
        + C(cx - 3.2 * s, cy - 10.2 * s, 3.8 * s, ORANGE2, SW * 0.48)
        + C(cx + 3.2 * s, cy - 10.2 * s, 3.8 * s, ORANGE2, SW * 0.48)
        + C(cx + 9.2 * s, cy - 5.2 * s, 3.8 * s, ORANGE2, SW * 0.48)
        + C(cx - 9.8 * s, cy - 6.0 * s, 1.1 * s, ORANGE_HI, 0)
        + C(cx - 3.8 * s, cy - 11.0 * s, 1.1 * s, ORANGE_HI, 0)
        + C(cx + 2.6 * s, cy - 11.0 * s, 1.1 * s, ORANGE_HI, 0)
        + C(cx + 8.6 * s, cy - 6.0 * s, 1.1 * s, ORANGE_HI, 0)
    )


def svg_cards():
    return ''.join([
        ground_shadow(50, 89, 34, 5.0),
        fancy_card(35, 53, -15, 48, 64, border='#eb9d42', inner='#fcf5e5', accent='#efe0c4', dots=False),
        f'<g transform="translate(35,53) rotate(-15)">' + star(-8, -16, 5.5, GOLD, sw=SW * 0.35) + '</g>',
        # 앞 카드 그림자
        '<g transform="translate(58,52) rotate(11)"><rect x="-25" y="-31" width="14" height="62" rx="4" fill="rgba(48,26,12,0.18)"/></g>',
        fancy_card(62, 50, 11, 48, 64, dots=True),
        f'<g transform="translate(62,50) rotate(11)">' + paw(0, 1, 1.12) + '</g>',
        sparkle(87, 17, 7.6, GOLD_HI, sw=2.3),
        sparkle(13, 22, 6.2, WHITE, sw=2.1),
    ])


def svg_card():
    # 뒤에 한 장이 더 비침 · 앞 카드(48, 52, -4, 62x84) 안쪽은 비워 둠 (친구 얼굴을 코드가 얹음)
    return ''.join([
        ground_shadow(51, 93, 33, 4.5),
        fancy_card(58, 50, 9, 62, 84, border='#e6993e', inner='#f9f0dc', accent='#eddcc0', dots=False),
        '<g transform="translate(51,53) rotate(-4)"><rect x="20" y="-40" width="12" height="80" rx="4" fill="rgba(48,26,12,0.18)"/></g>',
        fancy_card(48, 52, -4, 62, 84, dots=True),
        sparkle(89, 15, 7.2, GOLD_HI, sw=2.2),
        sparkle(10, 22, 5.6, WHITE, sw=2.0),
    ])


def bullet(x, y, rot, s=1.0):
    return (
        f'<g transform="translate({x},{y}) rotate({rot}) scale({s})">'
        + rr(-7, -2, 14, 22, 2, BRASS, SW * 0.58)
        + F('M2.5 -1 L5.8 -1 L5.8 19 L2.5 19 Z', BRASS2)
        + F('M-4.6 -1 L-1.8 -1 L-1.8 18 L-4.6 18 Z', BRASS_HI)
        + P('M-7 -2 Q-7 -15 0 -19 Q7 -15 7 -2 Z', COPPER, SW * 0.58)
        + F('M1.5 -16 Q5.5 -11 5.8 -2.8 L2.2 -2.8 Q2.2 -10 1.5 -16 Z', COPPER2)
        + L('M-3.5 -5 Q-3.5 -11.5 -1 -14.5', 1.9, COPPER_HI)
        + L('M-6.8 3.5 L6.8 3.5 M-6.8 6.5 L6.8 6.5', SW * 0.36, DARK)
        + rr(-7, -2, 14, 22, 2, 'none', SW * 0.58)
        + '</g>'
    )


def svg_ammo():
    s = [ground_shadow(50, 91, 39, 5.5)]
    # 상자 안쪽 어둠 + 총알 3발
    s.append(rr(16, 35, 68, 14, 4, '#472a17', SW * 0.75))
    s.extend([bullet(34, 32, -13, 1.0), bullet(50, 26, 0, 1.12), bullet(66, 32, 13, 1.0)])
    # 나무 상자 몸통
    s.append(rr(12, 41, 76, 48, 7, BROWN, SW))
    s.append(F('M16 46 L84 46 L84 55 L16 55 Z', BROWN_HI))
    s.append(F('M16 76 L84 76 L84 86 L16 86 Z', BROWN2))
    s.append(L('M14 58 L86 58 M14 73 L86 73', SW * 0.45))
    # 좌우 보강 기둥
    s.append(rr(12, 41, 11.5, 48, 3, BROWN2, SW * 0.7) + rr(76.5, 41, 11.5, 48, 3, BROWN2, SW * 0.7))
    # 위쪽 나무 테두리 턱
    s.append(rr(10, 39, 80, 8.5, 4, BROWN_HI, SW * 0.78))
    s.append(F('M14 41 L86 41 L86 43.2 L14 43.2 Z', '#f3caa0'))
    # 네 모서리 황동 보강판 + 리벳
    for bx, by in ((12, 42), (76.5, 42), (12, 79), (76.5, 79)):
        s.append(rr(bx, by, 11.5, 10, 2.5, GOLD, SW * 0.55))
        s.append(C(bx + 5.75, by + 5, 1.6, DARK, 0))
    # 가운데 ? 메달 배지 (황금 테두리가 또렷하게 보이게)
    s.append(C(50, 66, 17.0, GOLD, SW * 0.62))
    s.append('<path d="M36 62 A14 14 0 0 1 56 51.5" fill="none" stroke="' + GOLD_HI + '" stroke-width="2.2" stroke-linecap="round"/>')
    s.append(C(50, 66, 12.2, CREAM2, SW * 0.28))
    q_sh = 'M46.2 63.0 Q46.2 57.6 50.8 57.6 Q55.4 57.6 55.4 62.0 Q55.4 65.0 51.4 66.6 L51.4 68.8'
    q = 'M45.4 62.2 Q45.4 56.8 50.0 56.8 Q54.6 56.8 54.6 61.2 Q54.6 64.2 50.6 65.8 L50.6 68.0'
    s.append(L(q_sh, SW * 0.72, '#e8c48d') + C(51.4, 73.2, 2.0, '#e8c48d', 0))
    s.append(L(q, SW * 0.72, ORANGE2) + C(50.6, 72.5, 2.1, ORANGE2, 0))
    s.append(sparkle(89, 20, 7.8, GOLD_HI, sw=2.2))
    s.append(sparkle(11, 24, 6.2, WHITE, sw=2.0))
    return ''.join(s)


def svg_medal():
    # 물결 테두리 입체 메달 (방사형 줄무늬 없음) — 무채색 3D 명암 → 코드가 등급 색으로 물들임
    n, R, r2 = 14, 44.5, 39.2
    d = []
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n; am = (a0 + a1) / 2
        x0, y0 = 50 + r2 * math.cos(a0), 50 + r2 * math.sin(a0)
        xm, ym = 50 + R * 1.06 * math.cos(am), 50 + R * 1.06 * math.sin(am)
        x1, y1 = 50 + r2 * math.cos(a1), 50 + r2 * math.sin(a1)
        d.append((f'M{x0:.1f} {y0:.1f}' if i == 0 else '') + f' Q{xm:.1f} {ym:.1f} {x1:.1f} {y1:.1f}')
    scallop = ''.join(d) + ' Z'
    # 테두리 장식 점 14개 (등급 색이 물들면 고급 베젤 느낌)
    beads = ''.join(
        C(50 + 36.4 * math.cos(2 * math.pi * (i + 0.5) / n),
          50 + 36.4 * math.sin(2 * math.pi * (i + 0.5) / n), 1.6, '#ffffff', 0)
        for i in range(n)
    )
    return ''.join([
        ground_shadow(50, 93, 28, 4.2, 'rgba(28,17,10,0.14)'),
        P(scallop, '#dcdcdc', SW),
        # 3D 베벨: 왼쪽 위 밝음 + 오른쪽 아래 음영
        '<path d="M16 50 A34 34 0 0 1 66 19 A38 38 0 0 0 21 63 Z" fill="#ffffff" opacity="0.88"/>',
        '<path d="M84 50 A34 34 0 0 1 34 81 A38 38 0 0 0 79 37 Z" fill="#b0b0b0" opacity="0.82"/>',
        P(scallop, 'none', SW),
        # 안쪽 은은한 베젤 링 (두꺼운 검은 도넛 대신 깔끔한 금속 단차) + 장식 점
        f'<circle cx="50" cy="50" r="33.4" fill="#c6c6c6" stroke="#8c8c8c" stroke-width="{SW * 0.28:.2f}"/>',
        beads,
        # 중앙 밝은 메달 판 (총알 그림이 또렷하게 보이게)
        C(50, 50, 29.2, '#f8f8f8', SW * 0.52),
        F('M26 43 A25 25 0 0 1 56 25 A28 28 0 0 0 30 50 Z', WHITE),
        F('M73 56 A24 24 0 0 1 42 74 A26 26 0 0 0 69 49 Z', '#d8d8d8'),
        C(50, 50, 29.2, 'none', SW * 0.52),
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
        im = render_svg(fn(), 256, 256, wob=0.45, freq=0.035)
        im.save(os.path.join(OUT, name + '.png'))
        made[name] = im
        print('그림:', name)
    # 미리보기: 위 = 옛 그림 · 아래 = 퀄업 그림 (게임 칸 크기 136)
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

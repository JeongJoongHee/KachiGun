# -*- coding: utf-8 -*-
"""12-01 4차 업데이트 생존의 던전 그림 (밝은 낙서풍 · 카치건 화풍) — 기믹 13(g_*) · 버프 45 · 하단 버튼(nav_survival)
  → Kachi_Gun/Assets/Resources/Art/Survival/*.png (256) · 이름 = Table/Survival.xlsx 의 Icon · Gimmick_Id 칸
한 판(8x8 칸)을 Edge 로 한 번에 그려 칸마다 자름. 사용: PowerShell 에서  $env:PYTHONUTF8='1'; python tools/survival_icons.py
미리보기: tools/_preview/survival_icons.png
"""
import math, os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from doodle_art import render, P, L, C, E, F, INK, ART, PREV

DARK = '#1c110a'; SW = 5.4
GOLD, GOLD2 = '#ffd56b', '#f2ad55'
BLUE, BLUE2 = '#9fd6ff', '#5fb0f0'
RED, RED2 = '#ff8f7a', '#e2574c'
GREEN, GREEN2 = '#9fe08a', '#5cb85a'
PURP, PURP2 = '#c9a6ff', '#9b6ff0'
BROWN, BROWN2 = '#c99260', '#9a6a40'
CREAM, GRAY, GRAY2, WHITE = '#fff4dc', '#d8dde3', '#9aa5b1', '#ffffff'
PINK, TEAL = '#ffb3c7', '#8fe0d2'


def star(cx, cy, r, fill, n=5, k=.45, sw=None):
    pts = []
    for i in range(n * 2):
        a = -math.pi / 2 + i * math.pi / n
        rr = r if i % 2 == 0 else r * k
        pts.append(f'{cx + rr * math.cos(a):.1f} {cy + rr * math.sin(a):.1f}')
    return P('M' + ' L'.join(pts) + ' Z', fill, SW * .8 if sw is None else sw)


def flame(x, y, s, c1=RED, c2=GOLD):
    q = lambda d: ' '.join(f'{x + float(a) * s:.1f}' if i % 2 == 0 else f'{y + float(a) * s:.1f}' for i, a in enumerate(d.split()))
    return (P(f'M{q("0 -40")} C{q("26 -18 30 2 26 18")} C{q("20 38 -20 38 -26 18")} C{q("-30 4 -18 -4 -14 -20")} C{q("-8 -10 -4 -14 0 -40")} Z', c1, SW)
            + P(f'M{q("2 -12")} C{q("14 0 14 10 12 18")} C{q("8 28 -10 28 -12 16")} C{q("-12 6 -2 2 2 -12")} Z', c2, SW * .6))


def bolt(x, y, s, fill=GOLD):
    pts = [(6, -42), (-24, 6), (-2, 6), (-10, 42), (26, -8), (4, -8)]
    return P('M' + ' L'.join(f'{x + a * s:.1f} {y + b * s:.1f}' for a, b in pts) + ' Z', fill, SW)


def shieldp(fill=GRAY):
    return P('M50 10 Q70 20 86 18 Q88 60 50 92 Q12 60 14 18 Q30 20 50 10 Z', fill, SW)


def arrow(x, y, s, fill, deg=0):
    return f'<g transform="translate({x} {y}) rotate({deg}) scale({s})">' + P('M-30 -10 L4 -10 L4 -26 L34 0 L4 26 L4 10 L-30 10 Z', fill, SW) + '</g>'


def skull(cx=50, cy=48, s=1.0, fill=CREAM):
    return (f'<g transform="translate({cx} {cy}) scale({s})">' + P('M0 -36 Q34 -36 34 -2 Q34 14 20 18 L20 32 L-20 32 L-20 18 Q-34 14 -34 -2 Q-34 -36 0 -36 Z', fill, SW)
            + C(-13, -2, 8, DARK, 0) + C(13, -2, 8, DARK, 0) + L('M-9 32 L-9 22 M0 32 L0 22 M9 32 L9 22', 2.6) + '</g>')


def drop(cx, cy, s, fill):
    return f'<g transform="translate({cx} {cy}) scale({s})">' + P('M0 -36 Q26 0 26 14 Q26 36 0 36 Q-26 36 -26 14 Q-26 0 0 -36 Z', fill, SW) + F('M-14 12 Q-14 0 -6 -8 Q-8 4 -6 16 Q-12 20 -14 12 Z', WHITE) + '</g>'


def snow(cx, cy, r, c=BLUE):
    s = ''
    for i in range(3):
        a = i * math.pi / 3 + math.pi / 2
        dx, dy = r * math.cos(a), r * math.sin(a)
        s += f'M{cx - dx:.1f} {cy - dy:.1f} L{cx + dx:.1f} {cy + dy:.1f} '
    return L(s, SW * 2.1) + L(s, SW * .95, c) + C(cx, cy, r * .22, WHITE, SW * .7)


def bomb(cx=48, cy=58, r=30, fill='#5a5f6a'):
    return C(cx, cy, r, fill, SW) + F(f'M{cx - 16} {cy - 4} Q{cx - 14} {cy - 18} {cx - 2} {cy - 20} Q{cx - 10} {cy - 10} {cx - 12} {cy} Z', '#9aa1ad') + L(f'M{cx + 18} {cy - 24} Q{cx + 26} {cy - 40} {cx + 36} {cy - 36}', 3.4) + star(cx + 37, cy - 38, 11, GOLD)


def capy(cx=50, cy=54, s=1.0, fill='#c99260'):
    return (f'<g transform="translate({cx} {cy}) scale({s})">' + C(-22, -22, 8, fill, SW * .8) + C(22, -22, 8, fill, SW * .8)
            + P('M-30 -8 Q-28 -28 0 -28 Q28 -28 30 -8 Q34 24 0 26 Q-34 24 -30 -8 Z', fill, SW)
            + P('M-18 4 Q-16 -4 0 -4 Q16 -4 18 4 Q18 20 0 20 Q-18 20 -18 4 Z', '#e0b285', SW * .6) + C(-15, -10, 3.4, DARK, 0) + C(15, -10, 3.4, DARK, 0)
            + L('M-6 3 L6 3 L0 9 Z M0 9 L0 14', 2.4) + '</g>')


def bullet(x, y, s, fill=GOLD, deg=0):
    return f'<g transform="translate({x} {y}) rotate({deg}) scale({s})">' + P('M-30 -13 L6 -13 Q30 -10 34 0 Q30 10 6 13 L-30 13 Z', fill, SW) + L('M-14 -13 L-14 13', SW * .7) + F('M-8 -8 L8 -8 Q18 -6 22 -3 L-8 -3 Z', WHITE) + '</g>'


ICONS = {
    # ---------- 하단 버튼: 울타리 앞에서 지키는 카피바라 + 번개 ----------
    'nav_survival': shieldp('#f3cf8f') + P('M50 21 Q66 29 76 28 Q77 58 50 81 Q23 58 24 28 Q34 29 50 21 Z', '#ffe9c4', SW * .7) + capy(50, 52, .72) + star(84, 18, 12, GOLD),
    # ---------- 기믹 ----------
    'g_poison': drop(50, 52, 1.05, GREEN) + C(42, 58, 5, DARK, 0) + C(60, 58, 5, DARK, 0) + L('M42 74 Q51 68 60 74', 3.2) + C(84, 22, 7, GREEN2, SW * .7) + C(18, 32, 5, GREEN2, SW * .6),
    'g_cold': snow(50, 50, 40, BLUE) + C(82, 80, 6, WHITE, SW * .6),
    'g_wind': L('M10 36 L60 36 Q78 36 78 24 Q78 12 66 14 M10 54 L78 54 Q92 54 92 66 Q92 78 80 76 M10 72 L50 72 Q64 72 64 82 Q64 90 56 90', SW * 2.0) + L('M10 36 L60 36 Q78 36 78 24 Q78 12 66 14 M10 54 L78 54 Q92 54 92 66 Q92 78 80 76 M10 72 L50 72 Q64 72 64 82 Q64 90 56 90', SW * .85, '#f6e3a0'),
    'g_steel': shieldp(GRAY) + P('M50 22 Q64 30 75 29 Q76 58 50 79 Z', GRAY2, SW * .6) + C(28, 30, 4, DARK, 0) + C(72, 30, 4, DARK, 0) + C(50, 76, 4, DARK, 0),
    'g_fire': flame(50, 54, 1.05),
    'g_regen': P('M50 86 Q14 60 16 36 Q18 16 36 18 Q46 20 50 32 Q54 20 64 18 Q82 16 84 36 Q86 60 50 86 Z', RED2, SW) + P('M42 34 L58 34 L58 44 L68 44 L68 58 L58 58 L58 68 L42 68 L42 58 L32 58 L32 44 L42 44 Z', WHITE, SW * .6),
    'g_dark': P('M50 10 Q82 12 82 50 L82 88 Q74 80 66 88 Q58 80 50 88 Q42 80 34 88 Q26 80 18 88 L18 50 Q18 12 50 10 Z', PURP2, SW) + C(38, 44, 7, WHITE, 0) + C(62, 44, 7, WHITE, 0) + C(38, 45, 3, DARK, 0) + C(62, 45, 3, DARK, 0) + E(50, 64, 8, 10, DARK, 0),
    'g_shock': C(50, 50, 40, '#cfe4ff', SW) + bolt(50, 50, .86),
    'g_swarm': ''.join(skull(x, y, s, f) for x, y, s, f in ((26, 36, .52, GREEN), (74, 36, .52, GREEN), (50, 66, .72, '#c8eab0'))),
    'g_chaos': C(50, 50, 40, PURP, SW) + L('M50 50 Q50 34 64 34 Q80 38 76 56 Q68 78 44 74 Q20 64 26 40 Q32 22 52 20', SW * 1.5) + L('M50 50 Q50 34 64 34 Q80 38 76 56 Q68 78 44 74 Q20 64 26 40 Q32 22 52 20', SW * .55, RED) + star(50, 50, 9, GOLD),
    'g_sub_fog': P('M22 62 Q8 60 12 46 Q16 36 28 38 Q32 22 50 24 Q66 24 70 38 Q88 36 90 50 Q90 64 76 62 Z', '#cfe6a8', SW) + L('M18 76 L66 76 M34 88 L84 88', SW * .9, GREEN2) + C(40, 46, 4, GREEN2, 0) + C(58, 42, 5, GREEN2, 0),
    'g_sub_siege': P('M20 92 L20 46 L30 34 L40 46 L40 92 Z', BROWN, SW) + P('M44 92 L44 40 L54 28 L64 40 L64 92 Z', BROWN, SW) + star(72, 34, 24, RED, 8, .55) + L('M12 70 L70 64', SW * 1.3, BROWN2),
    'g_sub_aura': C(50, 56, 34, '#ffd7cc', SW * .6) + C(50, 56, 22, RED, SW * .6) + P('M28 52 L32 24 L42 38 L50 18 L58 38 L68 24 L72 52 Z', GOLD, SW) + skull(50, 70, .42),
    # ---------- 공용 ----------
    'sword': f'<g transform="rotate(45 50 50)">' + P('M44 4 L50 -4 L56 4 L56 62 L44 62 Z', GRAY, SW) + L('M50 8 L50 58', 2.6, GRAY2) + P('M26 62 L74 62 L74 72 L26 72 Z', GOLD, SW) + P('M45 72 L55 72 L55 96 L45 96 Z', BROWN, SW) + C(50, 100, 7, GOLD2, SW * .8) + '</g>',
    'haste': arrow(34, 50, .86, GOLD, 0) + arrow(66, 50, .86, GOLD2, 0) + L('M6 24 L30 24 M4 78 L26 78', SW * .9),
    'aim': C(50, 50, 36, WHITE, SW) + C(50, 50, 24, RED, SW * .8) + C(50, 50, 12, WHITE, SW * .8) + L('M50 4 L50 26 M50 74 L50 96 M4 50 L26 50 M74 50 L96 50', SW),
    'multi': bullet(50, 22, .86, GOLD, -8) + bullet(54, 50, .95, GOLD2, 0) + bullet(50, 78, .86, GOLD, 8),
    'skull': skull(50, 50, 1.12) + L('M16 88 L34 76 M84 88 L66 76', SW * 1.2, RED2),
    'ghost': capy(52, 52, 1.15, '#dfe8ff') + star(16, 24, 9, WHITE) + star(88, 30, 7, '#f3ebff') + star(84, 84, 6, WHITE),
    # ---------- 본진 ----------
    'repair': f'<g transform="rotate(-38 50 50)">' + P('M44 34 L56 34 L56 98 L44 98 Z', BROWN, SW) + P('M16 8 L70 8 Q86 10 88 24 L70 22 L70 36 L16 36 Z', GRAY, SW) + L('M30 8 L30 36', 2.6) + '</g>' + star(80, 82, 12, GREEN),
    'fort': P('M12 92 L12 40 L24 24 L36 40 L36 92 Z', BROWN, SW) + P('M38 92 L38 32 L50 14 L62 32 L62 92 Z', BROWN, SW) + P('M64 92 L64 40 L76 24 L88 40 L88 92 Z', BROWN, SW) + P('M6 58 L94 52 L94 66 L6 72 Z', GRAY, SW * .9) + C(24, 64, 3, DARK, 0) + C(50, 62, 3, DARK, 0) + C(76, 60, 3, DARK, 0),
    'thorns': L('M8 62 Q30 30 50 56 Q70 82 92 44', SW * 2.3) + L('M8 62 Q30 30 50 56 Q70 82 92 44', SW * 1.1, GREEN2) + ''.join(P(d, GREEN, SW * .7) for d in ('M24 44 L20 22 L34 38 Z', 'M40 46 L52 28 L52 52 Z', 'M62 68 L58 90 L74 72 Z', 'M78 62 L94 70 L86 52 Z', 'M14 58 L4 76 L24 66 Z')),
    'drone': P('M28 46 Q50 34 72 46 L76 66 Q50 80 24 66 Z', GRAY, SW) + C(50, 58, 10, BLUE, SW * .7) + L('M30 46 L18 34 M70 46 L82 34', SW) + E(16, 30, 16, 5, WHITE, SW * .8) + E(84, 30, 16, 5, WHITE, SW * .8) + P('M44 84 L56 84 L56 78 L44 78 Z M47 91 L53 91 L53 72 L47 72 Z', GREEN, 2.2),
    'pulse': C(50, 50, 42, '#dff3ff', SW * .7) + C(50, 50, 29, BLUE, SW * .7) + C(50, 50, 16, WHITE, SW * .8) + star(50, 50, 9, GOLD) + L('M50 2 L50 12 M50 88 L50 98 M2 50 L12 50 M88 50 L98 50', SW),
    # ---------- 탄종 ----------
    'shell': bullet(50, 52, 1.35, GOLD, -35),
    'exec': star(50, 50, 46, RED, 9, .68) + skull(50, 50, .78),
    'bounce': L('M8 84 L34 32 L58 74 L84 24', SW * 2.0) + L('M8 84 L34 32 L58 74 L84 24', SW * .85, GOLD) + C(34, 28, 9, RED, SW * .8) + C(58, 80, 9, RED, SW * .8) + star(86, 20, 13, GOLD),
    'storm': L('M50 50 Q52 34 66 36 Q82 42 76 60 Q64 82 38 74 Q12 60 22 34 Q36 8 70 12', SW * 2.0) + L('M50 50 Q52 34 66 36 Q82 42 76 60 Q64 82 38 74 Q12 60 22 34 Q36 8 70 12', SW * .85, GOLD) + bullet(80, 14, .52, RED, 0) + C(50, 50, 8, RED, SW * .7),
    'push': P('M58 14 Q40 18 38 50 Q40 82 58 86 L58 72 Q70 70 70 50 Q70 30 58 28 Z', CREAM, SW) + arrow(74, 50, .62, GOLD2, 0) + L('M8 30 L28 34 M4 50 L26 50 M8 70 L28 66', SW),
    'flame': flame(50, 54, 1.08, '#ffb35a', '#fff0a8'),
    'dragon': P('M10 46 Q24 20 52 28 L64 14 L66 34 Q88 42 92 58 L72 60 L74 70 L54 66 Q30 82 14 66 Q22 58 10 46 Z', RED, SW) + C(54, 42, 5, WHITE, SW * .6) + C(54, 42, 1.8, DARK, 0) + flame(84, 80, .42),
    'gatling': P('M8 40 L34 40 L34 66 L8 66 Z', BROWN, SW) + ''.join(P(f'M34 {y} L92 {y} L92 {y + 10} L34 {y + 10} Z', GRAY, SW * .8) for y in (36, 48, 60)) + P('M76 30 L86 30 L86 76 L76 76 Z', GRAY2, SW * .8) + P('M14 66 L28 66 L24 90 L12 90 Z', BROWN2, SW) + star(92, 22, 10, GOLD),
    'bolt': bolt(50, 50, 1.04, BLUE),
    'tesla': P('M36 92 L64 92 L58 58 L42 58 Z', BROWN, SW) + L('M40 66 L60 66 M39 76 L61 76', SW * .8, GOLD2) + C(50, 44, 17, GRAY, SW) + bolt(20, 34, .42) + bolt(82, 30, .42) + bolt(50, 14, .3),
    'drill': f'<g transform="rotate(-35 50 50)">' + P('M6 34 L30 34 L30 66 L6 66 Z', BROWN, SW) + P('M30 26 L52 26 L96 50 L52 74 L30 74 Z', GRAY, SW) + L('M44 26 L56 74 M60 32 L70 64', SW * .8) + '</g>',
    'blade': C(50, 50, 24, GRAY, SW) + ''.join(f'<g transform="rotate({a} 50 50)">' + P('M42 30 Q44 8 66 6 Q62 22 58 30 Z', GRAY, SW * .9) + '</g>' for a in range(0, 360, 60)) + C(50, 50, 9, GOLD, SW * .8),
    'vortex': C(50, 50, 42, PURP, SW) + C(50, 50, 28, PURP2, SW * .7) + C(50, 50, 14, '#4b2f86', SW * .7) + f'<g transform="rotate(-35 50 50)">' + P('M28 40 L48 40 L78 50 L48 60 L28 60 Z', GRAY, SW * .9) + L('M44 40 L50 60', 3) + '</g>',
    'split': bullet(26, 50, .6, GRAY, 0) + arrow(66, 22, .6, GOLD, -35) + arrow(66, 78, .6, GOLD, 35) + L('M46 50 L90 50', SW, GRAY2) + star(48, 50, 10, RED),
    'bladestorm': ''.join(f'<g transform="translate({x} {y}) rotate({r})">' + P('M-20 -5 L12 -5 L22 0 L12 5 L-20 5 Z', GRAY, SW * .8) + '</g>' for x, y, r in ((28, 24, 35), (62, 18, 35), (84, 46, 35), (46, 48, 35), (20, 62, 35), (68, 74, 35), (42, 86, 35))) + star(84, 86, 10, GOLD),
    'lens': C(42, 46, 32, BLUE, SW) + F('M22 40 Q26 22 44 22 Q32 30 30 48 Z', WHITE) + P('M64 64 L74 56 L96 80 L84 92 Z', BROWN, SW) + L('M42 46 L96 14', SW, RED2),
    'prism': P('M50 16 L86 80 L14 80 Z', '#e8f4ff', SW) + L('M4 56 L38 50', SW * 1.2, GOLD2) + L('M62 46 L96 30', SW * 1.1, RED2) + L('M64 52 L98 52', SW * 1.1, GREEN2) + L('M66 58 L96 74', SW * 1.1, PURP2) + F('M46 30 L34 58 L42 58 L50 38 Z', WHITE),
    'solar': ''.join(f'<g transform="rotate({a} 50 50)">' + L('M50 4 L50 22', SW * 1.5, GOLD2) + '</g>' for a in range(0, 360, 45)) + C(50, 50, 24, GOLD, SW) + L('M20 20 L80 80 M80 20 L20 80', 3.4, RED2) + C(50, 50, 10, WHITE, SW * .7),
    'orbit': P('M30 10 L70 10 L64 30 L36 30 Z', GRAY, SW) + P('M8 12 L26 12 L26 26 L8 26 Z', BLUE, SW * .8) + P('M74 12 L92 12 L92 26 L74 26 Z', BLUE, SW * .8) + P('M42 32 L58 32 L66 84 L34 84 Z', '#fff0a8', SW * .7) + E(50, 86, 30, 9, RED, SW * .8),
    'bomb': bomb(),
    'cluster': ''.join(f'<g transform="translate({x} {y}) scale({k})">' + bomb(0, 0, 30) + '</g>' for x, y, k in ((46, 34, .72), (20, 78, .5), (52, 80, .5), (82, 72, .5))),
    'track': f'<g transform="rotate(-38 46 54)">' + P('M10 44 L60 44 Q82 48 88 56 Q82 64 60 68 L10 68 Z', RED, SW) + P('M10 44 L2 32 L22 44 Z', GRAY, SW * .8) + P('M10 68 L2 80 L22 68 Z', GRAY, SW * .8) + C(62, 56, 6, WHITE, SW * .6) + '</g>' + C(82, 20, 13, 'none', SW * .8) + L('M82 2 L82 12 M82 28 L82 38 M64 20 L74 20 M90 20 L99 20', 3),
    'nuke': P('M50 12 Q84 10 84 34 Q84 48 64 48 Q60 48 58 46 L60 72 Q78 76 78 88 L22 88 Q22 76 40 72 L42 46 Q40 48 36 48 Q16 48 16 34 Q16 10 50 12 Z', '#ffb35a', SW) + F('M30 24 Q36 16 50 18 Q40 24 36 36 Q28 34 30 24 Z', '#fff0a8') + E(50, 88, 36, 7, RED, SW * .8),
    # ---------- 파훼 ----------
    'antidote': P('M40 8 L60 8 L60 30 L80 72 Q86 92 66 92 L34 92 Q14 92 20 72 L40 30 Z', WHITE, SW) + F('M28 62 L72 62 L78 76 Q80 88 66 88 L34 88 Q20 88 22 76 Z', GREEN) + P('M36 4 L64 4 L64 14 L36 14 Z', BROWN, SW * .8) + P('M45 64 L55 64 L55 70 L61 70 L61 80 L55 80 L55 86 L45 86 L45 80 L39 80 L39 70 L45 70 Z', WHITE, 2.4),
    'snow': snow(46, 46, 32, BLUE) + bullet(74, 78, .6, BLUE2, -20),
    'armor': shieldp(GRAY) + P('M50 18 L40 42 L56 46 L44 66 L60 64 L50 86', 'none', SW * 1.2) + star(80, 80, 13, GOLD),
    'firewall': ''.join(P(f'M{x} {y} L{x + 24} {y} L{x + 24} {y + 14} L{x} {y + 14} Z', '#e08a6a', SW * .75) for x, y in ((10, 46), (38, 46), (66, 46), (24, 62), (52, 62), (10, 78), (38, 78), (66, 78))) + drop(50, 24, .5, BLUE),
    'scope': C(50, 50, 38, '#dff0ff', SW * 1.3) + L('M50 14 L50 86 M14 50 L86 50', 3.4) + C(50, 50, 6, RED, SW * .6) + L('M50 34 L50 38 M50 62 L50 66', 4.4, RED2),
    'healblock': P('M50 86 Q14 60 16 36 Q18 16 36 18 Q46 20 50 32 Q54 20 64 18 Q82 16 84 36 Q86 60 50 86 Z', PINK, SW) + L('M14 86 L86 14', SW * 2.2) + L('M14 86 L86 14', SW * 1.0, RED2),
    'holy': C(50, 50, 40, '#fff6d2', SW * .6) + star(50, 50, 38, GOLD, 8, .5) + C(50, 50, 11, WHITE, SW * .7),
    'emp': C(50, 50, 22, BLUE, SW) + L('M20 50 Q20 20 50 20 M80 50 Q80 80 50 80', SW * 1.3, BLUE2) + L('M6 50 Q6 6 50 6 M94 50 Q94 94 50 94', SW * 1.1, BLUE2) + bolt(50, 50, .4),
    'rod': L('M50 30 L50 92', SW * 2.2) + L('M50 30 L50 92', SW * 1.0, GRAY) + C(50, 26, 9, GOLD, SW) + P('M28 92 L72 92 L66 80 L34 80 Z', BROWN, SW) + bolt(24, 26, .44) + bolt(78, 30, .44),
    'adapt': P('M50 8 L86 28 L86 72 L50 92 L14 72 L14 28 Z', PURP, SW) + P('M50 26 L70 38 L70 62 L50 74 L30 62 L30 38 Z', WHITE, SW * .8) + C(50, 50, 9, GOLD, SW * .7) + L('M50 8 L50 26 M86 28 L70 38 M86 72 L70 62 M50 92 L50 74 M14 72 L30 62 M14 28 L30 38', 3.2),
    'over': star(50, 50, 46, GOLD, 10, .72) + arrow(50, 52, .9, RED2, -90),
}


def main():
    names = list(ICONS)
    cols = 8
    rows = (len(names) + cols - 1) // cols
    S = 256
    PAD = 8   # 칸 가장자리 여유 (선이 잘리지 않게 안쪽으로)
    body = ''
    for i, n in enumerate(names):
        x, y = (i % cols) * S, (i // cols) * S
        k = (S - 2 * PAD) / 100 * .96
        body += f'<g transform="translate({x + PAD + (S - 2 * PAD) * .02} {y + PAD + (S - 2 * PAD) * .02}) scale({k})">{ICONS[n]}</g>'
    body = body.replace(INK, DARK)
    im = Image.fromarray(render(body, cols * S, rows * S, wob=.8, freq=.02, ss=1 if rows > 8 else 2))
    out = os.path.join(ART, 'Survival')
    os.makedirs(out, exist_ok=True)
    for i, n in enumerate(names):
        im.crop(((i % cols) * S, (i // cols) * S, (i % cols + 1) * S, (i // cols + 1) * S)).save(os.path.join(out, n + '.png'))
    T = 130
    pv = Image.new('RGBA', (cols * T, rows * T), (236, 220, 184, 255))
    for i, n in enumerate(names):
        t = Image.open(os.path.join(out, n + '.png')).resize((T - 12, T - 12), Image.LANCZOS)
        pv.alpha_composite(t, ((i % cols) * T + 6, (i // cols) * T + 6))
    os.makedirs(PREV, exist_ok=True)
    pv.save(os.path.join(PREV, 'survival_icons.png'))
    print(len(names), '장')


if __name__ == '__main__':
    main()

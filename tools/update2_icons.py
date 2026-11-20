# -*- coding: utf-8 -*-
"""11-20 2차 업데이트 그림 (밝은 낙서풍 · 카치건 화풍) — 유물 12 · 연구 8 · 균열의 파편 · 화염구
  → Kachi_Gun/Assets/Resources/Art/Relic/rel_*.png · shard.png (256) · Art/Research/res_*.png (256) · Art/Gen/fireball.png (192x128)
이름 = Table/Rift.xlsx Relic_Master · Codex.xlsx Research_Tree 의 Icon 칸.
사용: PowerShell 에서  $env:PYTHONUTF8='1'; python tools/update2_icons.py      (Bash 에선 Edge 가 안 뜸)
미리보기: tools/_preview/update2_icons.png
"""
import os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from doodle_art import render, P, L, C, E, F, INK, ART, PREV

DARK = '#1c110a'; SW = 5.4; WOB = 0.4   # 11-20 2차 수정 "유물 그림 퀄업 · 깔끔하고 잘 보이게": 선 굵게 · 흔들림 줄임 · 하이라이트
GOLD, GOLD2 = '#ffd56b', '#f2ad55'
BLUE, BLUE2 = '#9fd6ff', '#5fb0f0'
RED, RED2 = '#ff8f7a', '#e2574c'
GREEN, GREEN2 = '#9fe08a', '#5cb85a'
PURP, PURP2 = '#c9a6ff', '#9b6ff0'
BROWN, BROWN2 = '#c99260', '#9a6a40'
CREAM, GRAY, WHITE = '#fff4dc', '#d8dde3', '#ffffff'


def star(cx, cy, r, fill, n=5, k=.45):
    import math
    pts = []
    for i in range(n * 2):
        a = -math.pi / 2 + i * math.pi / n
        rr = r if i % 2 == 0 else r * k
        pts.append(f'{cx + rr * math.cos(a):.1f} {cy + rr * math.sin(a):.1f}')
    return P('M' + ' L'.join(pts) + ' Z', fill, SW * .8)


RELIC = {
    'rel_hourglass': P('M28 16 L72 16 L72 24 L28 24 Z', BROWN, SW) + P('M28 76 L72 76 L72 84 L28 84 Z', BROWN, SW)
                     + P('M33 24 L67 24 Q66 42 52 50 Q66 58 67 76 L33 76 Q34 58 48 50 Q34 42 33 24 Z', '#e8f6ff', SW)
                     + F('M38 32 L62 32 Q58 42 50 47 Q42 42 38 32 Z', GOLD) + F('M37 74 Q40 62 50 58 Q60 62 63 74 Z', GOLD)
                     + L('M50 48 L50 60', 2.4, GOLD2),
    'rel_pouch': P('M50 30 Q20 36 22 64 Q24 88 50 88 Q76 88 78 64 Q80 36 50 30 Z', BROWN, SW) + F('M30 50 Q32 40 42 36 Q34 46 34 60 Z', '#e0b285') + P('M36 30 Q40 16 50 22 Q60 16 64 30 Q50 36 36 30 Z', BROWN2, SW) + L('M34 33 Q50 40 66 33', SW) + C(50, 62, 13, GOLD, SW * .8) + F('M44 56 Q47 52 51 52 Q46 56 46 62 Z', '#fff2b8') + L('M50 54 L50 70', 3.4, GOLD2),
    'rel_fang': L('M14 14 Q50 34 86 14', SW * 1.2, BROWN2) + P('M28 22 Q50 14 72 22 Q76 44 66 62 Q58 78 46 90 Q48 70 40 58 Q26 42 28 22 Z', WHITE, SW)
                + F('M60 28 Q66 44 58 62 Q52 74 48 82 Q56 62 56 46 Q57 34 54 26 Z', '#e4dccf') + F('M34 26 Q38 22 44 22 Q38 30 38 42 Q33 34 34 26 Z', '#ffffff')
                + C(50, 22, 5, GOLD, SW * .7),
    'rel_boots': P('M34 18 L56 18 L58 58 Q82 60 84 76 L84 82 L28 82 L28 62 Q30 40 34 18 Z', BLUE, SW)
                 + F('M28 72 L84 72 L84 82 L28 82 Z', BLUE2) + L('M28 72 L84 72', 3)
                 + P('M56 30 Q72 18 86 22 Q78 30 70 32 Q80 34 84 40 Q70 42 58 40 Z', WHITE, SW * .8),
    'rel_keg': P('M26 30 Q24 58 26 84 L74 84 Q76 58 74 30 Z', BROWN, SW) + L('M25 44 L75 44 M25 70 L75 70', SW * .9, DARK)
               + C(42, 56, 3.2, DARK, 0) + C(58, 56, 3.2, DARK, 0) + L('M45 63 Q50 67 55 63', 2.6)
               + L('M50 30 Q54 18 64 14', 3.4, DARK) + star(68, 12, 9, GOLD),
    'rel_horn': P('M26 88 Q20 50 44 30 Q64 14 86 12 Q74 24 66 40 Q56 62 48 88 Z', CREAM, SW) + F('M28 72 Q40 66 52 70 L50 78 Q38 74 28 80 Z', RED) + F('M36 48 Q48 42 60 46 L57 53 Q46 49 36 55 Z', RED) + F('M66 22 Q74 18 80 16 Q72 24 68 30 Z', '#ffffff') + P('M22 84 L52 84 L52 92 L22 92 Z', BROWN2, SW * .8),
    'rel_crystal': P('M50 10 L72 32 L66 80 L50 92 L34 80 L28 32 Z', BLUE, SW) + L('M50 10 L50 92 M28 32 L50 46 L72 32', 2.6)
                   + F('M36 34 L48 44 L46 70 L38 62 Z', WHITE),
    'rel_clover': C(36, 36, 15, GREEN, SW) + C(64, 36, 15, GREEN, SW) + C(36, 62, 15, GREEN, SW) + C(64, 62, 15, GREEN, SW)
                  + L('M50 50 Q54 74 66 90', SW * 1.4) + L('M50 50 Q54 74 66 90', SW * .6, GREEN2) + C(50, 49, 6, GREEN2, SW * .7),
    'rel_dragon': P('M50 86 Q14 62 18 38 Q22 18 42 22 Q48 24 50 32 Q52 24 58 22 Q78 18 82 38 Q86 62 50 86 Z', RED, SW)
                  + P('M50 30 Q38 46 44 58 Q46 50 50 48 Q52 58 58 60 Q64 46 50 30 Z', GOLD, SW * .7) + F('M28 34 Q30 28 36 28 Q32 32 30 38 Z', WHITE),
    'rel_clock': C(50, 52, 34, PURP, SW) + C(50, 52, 26, '#f3ebff', SW * .7) + L('M50 52 L50 34 M50 52 L64 58', SW * .9)
                 + C(50, 52, 4, DARK, 0) + P('M42 14 L58 14 L58 20 L42 20 Z', PURP2, SW * .8) + L('M18 28 Q12 20 20 14', 3) + L('M82 28 Q88 20 80 14', 3),
    'rel_crown': P('M16 74 L20 30 L36 50 L50 22 L64 50 L80 30 L84 74 Z', GOLD, SW) + P('M16 74 L84 74 L84 86 L16 86 Z', GOLD2, SW)
                 + C(50, 60, 6, RED, SW * .7) + C(31, 64, 4.5, BLUE, SW * .6) + C(69, 64, 4.5, GREEN, SW * .6)
                 + C(20, 28, 4, GOLD, SW * .6) + C(50, 20, 4, GOLD, SW * .6) + C(80, 28, 4, GOLD, SW * .6),
    'rel_mag': P('M30 30 L66 30 L72 88 L36 88 Z', '#8f9aab', SW) + F('M36 36 L60 36 L64 82 L40 82 Z', GRAY) + P('M34 14 L50 14 L50 30 L34 30 Z', GOLD, SW * .8) + P('M50 10 L64 10 L64 30 L50 30 Z', GOLD, SW * .8) + F('M36 16 L42 16 L42 28 L36 28 Z', '#fff2b8') + L('M41 58 Q46 50 52 58 Q58 66 63 58 Q58 50 52 58 Q46 66 41 58', 4.6, PURP2),
}
RESEARCH = {
    'res_crit_rate': C(50, 50, 36, WHITE, SW) + C(50, 50, 25, RED, SW * .8) + C(50, 50, 13, WHITE, SW * .8) + C(50, 50, 5, RED, 0)
                     + L('M72 28 L88 12', SW) + P('M84 10 L94 8 L90 18 Z', GOLD, 2.4),
    'res_crit_dmg': star(50, 50, 40, GOLD, 8, .6) + L('M50 32 L50 56', SW * 1.6) + C(50, 68, 4.5, DARK, 0),
    'res_exec': P('M50 14 Q82 14 82 46 Q82 62 68 66 L68 80 L32 80 L32 66 Q18 62 18 46 Q18 14 50 14 Z', CREAM, SW)
                + C(38, 46, 7, DARK, 0) + C(62, 46, 7, DARK, 0) + L('M42 80 L42 70 M50 80 L50 70 M58 80 L58 70', 2.6)
                + L('M14 88 L88 12', SW * 1.6, RED2),
    'res_chain': P('M58 6 L20 54 L46 54 L36 94 L80 40 L54 40 Z', BLUE, SW) + F('M54 18 L34 48 L44 48 Z', WHITE),
    'res_frost': L('M50 10 L50 90 M15 30 L85 70 M15 70 L85 30', SW * 1.5) + L('M50 10 L50 90 M15 30 L85 70 M15 70 L85 30', SW * .6, BLUE)
                 + L('M40 18 L50 28 L60 18 M40 82 L50 72 L60 82', 3, DARK) + C(50, 50, 8, WHITE, SW * .7),
    'res_corpse': C(46, 58, 30, '#5a5f6a', SW) + F('M30 50 Q34 38 44 36 Q36 44 34 54 Z', '#9aa1ad')
                  + P('M58 26 L66 18 L74 26 L66 34 Z', BROWN, SW * .7) + L('M70 22 Q78 12 86 14', 3) + star(86, 12, 9, GOLD),
    'res_treasure': P('M14 48 L86 48 L86 86 L14 86 Z', BROWN, SW) + P('M14 48 Q14 22 50 22 Q86 22 86 48 Z', BROWN2, SW)
                    + L('M14 48 L86 48', SW) + P('M42 42 L58 42 L58 60 L42 60 Z', GOLD, SW * .8) + C(30, 18, 6, GOLD, SW * .6) + C(70, 16, 5, GOLD, SW * .6),
    'res_offline': P('M58 16 Q30 18 26 48 Q26 80 58 84 Q36 72 36 50 Q36 28 58 16 Z', GOLD, SW)
                   + L('M60 34 L76 34 L60 52 L76 52', 3.6) + L('M74 62 L84 62 L74 72 L84 72', 3),
}
SHARD = P('M50 6 L70 30 L64 84 L50 94 L36 84 L30 30 Z', PURP, SW) + L('M50 6 L50 94 M30 30 L50 44 L70 30', 2.6) + F('M38 32 L48 42 L46 72 L38 64 Z', '#f3ebff') + star(76, 18, 8, WHITE)
FIRE = (P('M10 50 Q30 30 60 30 Q90 30 92 50 Q90 70 60 70 Q30 70 10 50 Z', '#ffb35a', SW * .9)
        + P('M26 50 Q42 38 62 38 Q82 40 84 50 Q82 60 62 62 Q42 62 26 50 Z', GOLD, SW * .6)
        + F('M48 50 Q58 44 70 46 Q76 50 70 54 Q58 56 48 50 Z', '#fff7d6') + L('M6 40 Q14 38 20 42 M4 60 Q12 62 20 58', 3, '#e2574c'))


def save(svg, w, h, path, scale=None):
    sc = scale or w / 100
    svg = svg.replace(INK, DARK)
    im = render(f'<g transform="scale({sc})">{svg}</g>', w, h, wob=WOB, freq=0.04)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(im).save(path)
    return Image.fromarray(im)


def main():
    tiles = []
    for k, svg in RELIC.items(): tiles.append(save(svg, 256, 256, os.path.join(ART, 'Relic', k + '.png'))); print(k)
    tiles.append(save(SHARD, 256, 256, os.path.join(ART, 'Relic', 'shard.png'))); print('shard')
    for k, svg in RESEARCH.items(): tiles.append(save(svg, 256, 256, os.path.join(ART, 'Research', k + '.png'))); print(k)
    tiles.append(save(FIRE, 192, 128, os.path.join(ART, 'Gen', 'fireball.png'), scale=1.92)); print('fireball')
    T = 160; cols = 6
    rows = (len(tiles) + cols - 1) // cols
    pv = Image.new('RGBA', (cols * T, rows * T), (236, 220, 184, 255))
    for i, t in enumerate(tiles):
        t2 = t.copy(); t2.thumbnail((T - 12, T - 12), Image.LANCZOS)
        pv.alpha_composite(t2, ((i % cols) * T + 6, (i // cols) * T + 6))
    os.makedirs(PREV, exist_ok=True)
    pv.save(os.path.join(PREV, 'update2_icons.png'))


if __name__ == '__main__':
    main()

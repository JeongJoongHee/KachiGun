# -*- coding: utf-8 -*-
"""12-01 생존의 던전 전체 모험 맵 배경 (일러스트 퀄업 · 카치건 밝은 낙서풍) — 구역 1~10 연속 맵
  원본 2구역 페어 일러스트 5장(tools/_build/survival_map_panels/panel_*.jpg)을 하나의 연속 월드맵(910x5600)으로
  이음새 없이 합성·정렬(국소 탄성 길 맞춤 + 자연 지형·안개·모래·구름 전환)한 뒤 구역별 10장으로 잘라 저장합니다.
  → Kachi_Gun/Assets/Resources/Art/Survival/map_z01.png ~ map_z10.png (720x448, 비율 910:560)
사용: $env:PYTHONUTF8='1'; python tools/survival_map_art.py
미리보기: tools/_preview/survival_map_full.png
"""
import math, os
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
PANEL_DIR = os.path.join(os.path.dirname(__file__), '_build', 'survival_map_panels')
OUT = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Art', 'Survival')
PREV = os.path.join(os.path.dirname(__file__), '_preview')

PANELS = [
    os.path.join(PANEL_DIR, 'panel_1_2.jpg'),
    os.path.join(PANEL_DIR, 'panel_3_4.jpg'),
    os.path.join(PANEL_DIR, 'panel_5_6.jpg'),
    os.path.join(PANEL_DIR, 'panel_7_8.jpg'),
    os.path.join(PANEL_DIR, 'panel_9_10.jpg'),
]

W, ZH = 910, 560
H = ZH * 10
OUT_W, OUT_H = 720, 448


def smooth_noise_1d(n, seed=1, octaves=((0.008, 1.0), (0.019, 0.55), (0.043, 0.28), (0.095, 0.12))):
    xs = np.arange(n, dtype=np.float32)
    out = np.zeros(n, dtype=np.float32)
    for k, (freq, amp) in enumerate(octaves):
        ph = seed * 3.71 + k * 2.13
        out += np.sin(xs * freq + ph) * amp
    out /= max(np.max(np.abs(out)), 1e-5)
    return out


def elastic_edge_shift(im_rgba, edge='top', dx_peak=0.0, x_center=360.0, x_sigma=240.0, y_decay=170.0):
    if abs(dx_peak) < 1e-3:
        return im_rgba
    arr = np.array(im_rgba)
    ph, pw = arr.shape[:2]
    yy, xx = np.mgrid[0:ph, 0:pw].astype(np.float32)
    dist_y = yy if edge == 'top' else (ph - 1 - yy)
    wy = np.exp(-0.5 * (dist_y / (y_decay * 0.48)) ** 2)
    edge_taper = np.clip(np.minimum(xx, pw - 1 - xx) / 90.0, 0.0, 1.0)
    edge_taper = edge_taper * edge_taper * (3.0 - 2.0 * edge_taper)
    wx = np.exp(-0.5 * ((xx - x_center) / x_sigma) ** 2) * edge_taper
    map_x = np.clip(xx - dx_peak * wy * wx, 0, pw - 1).astype(np.float32)
    map_y = yy.astype(np.float32)
    warped = cv2.remap(arr, map_x, map_y, interpolation=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    return Image.fromarray(warped)


def prepare_panels():
    loaded = []
    for i, path in enumerate(PANELS):
        im = Image.open(path).convert('RGBA')
        ph = int(round(im.height * W / im.width))
        if i == 0:
            im = im.resize((W, 1148), Image.LANCZOS)
            mid_y = 542
        elif i == 4:
            im = im.resize((W, ph), Image.LANCZOS)
            mid_y = 560
        else:
            im = im.resize((W, ph), Image.LANCZOS)
            mid_y = 562
        loaded.append([im, mid_y])

    loaded[0][0] = elastic_edge_shift(loaded[0][0], 'top', dx_peak=-14.0, x_center=385.0, x_sigma=210.0, y_decay=140.0)
    loaded[1][0] = elastic_edge_shift(loaded[1][0], 'bottom', dx_peak=+14.0, x_center=370.0, x_sigma=210.0, y_decay=140.0)
    loaded[1][0] = elastic_edge_shift(loaded[1][0], 'top', dx_peak=-68.0, x_center=380.0, x_sigma=240.0, y_decay=185.0)
    loaded[2][0] = elastic_edge_shift(loaded[2][0], 'bottom', dx_peak=+72.0, x_center=210.0, x_sigma=230.0, y_decay=185.0)
    loaded[3][0] = elastic_edge_shift(loaded[3][0], 'bottom', dx_peak=+58.0, x_center=195.0, x_sigma=230.0, y_decay=175.0)
    loaded[3][0] = elastic_edge_shift(loaded[3][0], 'top', dx_peak=-64.0, x_center=385.0, x_sigma=240.0, y_decay=180.0)
    loaded[4][0] = elastic_edge_shift(loaded[4][0], 'bottom', dx_peak=+72.0, x_center=205.0, x_sigma=230.0, y_decay=185.0)
    return loaded


def soft_cloud_atmosphere(master, y_seam, color_rgb, radius_y=54, peak_alpha=0.58, puff_count=16, seed=1, clear_x=None):
    rng = np.random.default_rng(seed)
    SH = radius_y * 4
    layer = np.zeros((SH, W, 4), dtype=np.float32)
    yy, xx = np.mgrid[0:SH, 0:W].astype(np.float32)
    cy = SH * 0.5
    wave = smooth_noise_1d(W, seed=seed) * (radius_y * 0.35)
    ribbon = np.exp(-0.5 * ((yy - (cy + wave[None, :])) / (radius_y * 0.48)) ** 2)
    puffs = np.zeros((SH, W), dtype=np.float32)
    for i in range(puff_count):
        px = (i + 0.5 + rng.uniform(-0.3, 0.3)) * (W / puff_count)
        py = cy + rng.uniform(-radius_y * 0.35, radius_y * 0.35)
        rx = rng.uniform(52, 118)
        ry = rng.uniform(radius_y * 0.34, radius_y * 0.68)
        g = np.exp(-0.5 * (((xx - px) / rx) ** 2 + ((yy - py) / ry) ** 2))
        puffs = np.maximum(puffs, g)
    alpha = np.clip(ribbon * 0.62 + puffs * 0.58, 0.0, 1.0) * peak_alpha
    if clear_x is not None:
        alpha *= 1.0 - 0.52 * np.exp(-0.5 * ((xx - clear_x) / 72.0) ** 2)
    layer[:, :, 0] = color_rgb[0]
    layer[:, :, 1] = color_rgb[1]
    layer[:, :, 2] = color_rgb[2]
    layer[:, :, 3] = alpha * 255.0
    master.alpha_composite(Image.fromarray(np.clip(layer, 0, 255).astype(np.uint8), 'RGBA'), (0, y_seam - SH // 2))


def paste_organic_patch(master, src_panel, src_box, dst_xy, flip_x=False, scale=1.0, feather=18, alpha_mul=1.0):
    crop = src_panel.crop(src_box).convert('RGBA')
    if flip_x:
        crop = crop.transpose(Image.FLIP_LEFT_RIGHT)
    if abs(scale - 1.0) > 1e-3:
        crop = crop.resize((max(8, int(crop.width * scale)), max(8, int(crop.height * scale))), Image.LANCZOS)
    cw, ch = crop.size
    yy, xx = np.mgrid[0:ch, 0:cw].astype(np.float32)
    nx = (xx - cw * 0.5) / max(cw * 0.46, 1.0)
    ny = (yy - ch * 0.5) / max(ch * 0.46, 1.0)
    r = np.sqrt(nx * nx + ny * ny)
    a = np.clip((1.0 - r) / (feather / max(min(cw, ch) * 0.5, 1.0)), 0.0, 1.0)
    a = a * a * (3.0 - 2.0 * a) * alpha_mul
    arr = np.array(crop, dtype=np.float32)
    arr[:, :, 3] *= a
    master.alpha_composite(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA'),
                           (int(dst_xy[0] - cw // 2), int(dst_xy[1] - ch // 2)))


def add_subtle_road_link(master, y_seam, p0, p1, p2, col_start, col_end, width=62):
    SH = 220
    cy = SH // 2
    layer = Image.new('RGBA', (W, SH), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    n = 36
    for i in range(n + 1):
        t = i / n
        env = math.sin(t * math.pi) ** 0.7
        if env < 0.02:
            continue
        u = 1.0 - t
        px = u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0]
        py = u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]
        c = [int(col_start[k] * (1 - t) + col_end[k] * t) for k in range(3)]
        r = width * 0.5
        d.ellipse([px - r - 6, py - r - 4, px + r + 6, py + r + 4], fill=(95, 75, 62, int(48 * env)))
        d.ellipse([px - r, py - r * 0.85, px + r, py + r * 0.85], fill=(c[0], c[1], c[2], int(155 * env)))
    master.alpha_composite(layer.filter(ImageFilter.GaussianBlur(radius=6)), (0, y_seam - cy))


def build_master():
    loaded = prepare_panels()
    master = Image.new('RGBA', (W, H), (0, 0, 0, 255))

    for k in range(5):
        im, mid_y = loaded[k]
        seam_internal_y = (4 - k) * 1120 + 560
        paste_y = (H - im.height) if k == 0 else (seam_internal_y - mid_y)
        if k == 0:
            master.paste(im, (0, paste_y))
            continue
        y_border = (5 - k) * 1120
        ph = im.height
        yy, xx = np.mgrid[0:ph, 0:W].astype(np.float32)
        my = yy + paste_y
        wave = smooth_noise_1d(W, seed=k * 3.1 + 0.7) * 26.0
        feather = {1: 42.0, 2: 52.0, 3: 64.0, 4: 58.0}[k]
        t = np.clip(((y_border + wave[None, :]) - my) / feather + 0.5, 0.0, 1.0)
        alpha = t * t * (3.0 - 2.0 * t)
        y0_m, y1_m = max(0, paste_y), min(H, paste_y + ph)
        y0_p, y1_p = y0_m - paste_y, y1_m - paste_y
        dst_arr = np.array(master.crop((0, y0_m, W, y1_m)), dtype=np.float32)
        src_arr = np.array(im.crop((0, y0_p, W, y1_p)), dtype=np.float32)
        a = alpha[y0_p:y1_p, :, None]
        out_arr = src_arr * a + dst_arr * (1.0 - a)
        out_arr[:, :, 3] = 255.0
        master.paste(Image.fromarray(np.clip(out_arr, 0, 255).astype(np.uint8)), (0, y0_m))

    p12, p34, p56, p78, p910 = [x[0] for x in loaded]

    # 2 -> 3: 혹한의 빙원 → 폭주의 도로
    soft_cloud_atmosphere(master, 4480, (236, 245, 250), radius_y=36, peak_alpha=0.40, puff_count=14, seed=11, clear_x=372)
    paste_organic_patch(master, p12, (220, 420, 460, 520), (145, 4486), scale=0.78, feather=24, alpha_mul=0.88)
    paste_organic_patch(master, p12, (625, 330, 865, 435), (790, 4484), scale=0.84, feather=26, alpha_mul=0.90)

    # 4 -> 5: 강철 요새 → 작열의 사막
    add_subtle_road_link(master, 3360, (325, 168), (295, 110), (265, 52), (176, 186, 198), (222, 184, 130), width=68)
    paste_organic_patch(master, p56, (600, 990, 840, 1140), (380, 3356), scale=0.55, feather=26, alpha_mul=0.90)
    soft_cloud_atmosphere(master, 3360, (242, 204, 152), radius_y=54, peak_alpha=0.66, puff_count=18, seed=22, clear_x=295)
    paste_organic_patch(master, p56, (560, 980, 860, 1145), (110, 3356), flip_x=True, scale=0.85, feather=36, alpha_mul=0.84)
    paste_organic_patch(master, p56, (560, 980, 860, 1145), (610, 3358), scale=0.96, feather=38, alpha_mul=0.86)
    paste_organic_patch(master, p56, (560, 980, 860, 1145), (825, 3362), flip_x=True, scale=0.82, feather=36, alpha_mul=0.84)

    # 6 -> 7: 혈액의 실험실 → 망령의 묘지
    add_subtle_road_link(master, 2240, (555, 165), (345, 118), (218, 52), (232, 214, 218), (192, 182, 198), width=66)
    soft_cloud_atmosphere(master, 2240, (206, 192, 232), radius_y=64, peak_alpha=0.76, puff_count=20, seed=33, clear_x=None)
    soft_cloud_atmosphere(master, 2248, (232, 224, 248), radius_y=36, peak_alpha=0.52, puff_count=16, seed=34, clear_x=310)
    paste_organic_patch(master, p78, (265, 1060, 505, 1215), (95, 2246), scale=0.86, feather=28, alpha_mul=0.92)
    paste_organic_patch(master, p78, (660, 1075, 905, 1215), (510, 2238), flip_x=True, scale=0.84, feather=28, alpha_mul=0.90)
    paste_organic_patch(master, p78, (660, 1075, 905, 1215), (785, 2246), scale=0.92, feather=28, alpha_mul=0.92)

    # 8 -> 9: 폭풍의 첨탑 → 군단의 둥지
    add_subtle_road_link(master, 1120, (335, 168), (290, 110), (242, 50), (206, 220, 242), (196, 152, 130), width=68)
    soft_cloud_atmosphere(master, 1120, (226, 232, 248), radius_y=54, peak_alpha=0.66, puff_count=18, seed=44, clear_x=295)
    paste_organic_patch(master, p78, (0, 445, 290, 585), (108, 1134), scale=0.92, feather=28, alpha_mul=0.94)
    paste_organic_patch(master, p78, (630, 310, 905, 455), (490, 1130), flip_x=True, scale=0.88, feather=28, alpha_mul=0.92)
    paste_organic_patch(master, p78, (630, 310, 905, 455), (765, 1126), scale=0.98, feather=28, alpha_mul=0.95)
    paste_organic_patch(master, p910, (740, 1075, 905, 1215), (855, 1102), scale=0.80, feather=26, alpha_mul=0.86)

    arr = np.array(master, dtype=np.float32)
    top_rgb = np.median(arr[:24, :, :3].reshape(-1, 3), axis=0)
    for i in range(14):
        t = i / 14.0
        arr[i, :, :3] = arr[i, :, :3] * t + top_rgb * (1.0 - t)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREV, exist_ok=True)
    master = build_master()
    for c in range(10):
        y0 = (9 - c) * ZH
        tile = master.crop((0, y0, W, y0 + ZH)).convert('RGB').resize((OUT_W, OUT_H), Image.LANCZOS)
        path = os.path.join(OUT, f'map_z{c + 1:02d}.png')
        tile.save(path, optimize=True)
        print(f'저장 {path} ({os.path.getsize(path) // 1024}KB)')
    prev_path = os.path.join(PREV, 'survival_map_full.png')
    master.convert('RGB').resize((OUT_W // 2, OUT_H * 5), Image.LANCZOS).save(prev_path)
    print(f'미리보기 {prev_path}')


if __name__ == '__main__':
    main()

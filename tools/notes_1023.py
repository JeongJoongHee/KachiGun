# -*- coding: utf-8 -*-
"""1.0.23 업데이트 내용 (설정 › [업데이트 내용]) — Table/Notes.xlsx Patch_Notes 맨 위에 줄을 더하고 Patch_Notes.csv 만 다시 씀.
이미 1.0.23 줄이 있으면 지우고 다시 넣음 (여러 번 돌려도 같음). 영어는 tools/strings_collect.py EN 에 있음 → 이 도구 뒤에 strings_collect.py 를 돌릴 것.
사용: PYTHONUTF8=1 python tools/notes_1023.py"""
import io, os, sys
import openpyxl

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'Kachi_Gun', 'Table')
TABLES = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Tables')
VER, DATE = '1.0.23', '2026-11'
NOTE = '위가 새 판 · 맨 위 판 = 안 본 업데이트(설정 톱니 빨간 점) · 글은 String 표로 영어'
LINES = [
    '전투력: 장착한 총알과 능력치를 합친 총 전투력이 다이아 아래에 보여요',
    '차원 균열 소탕: 모든 광고 제거 패키지 보유 시 깬 단계를 바로 소탕할 수 있어요',
]


def main():
    p = os.path.join(T, 'Notes.xlsx')
    wb = openpyxl.load_workbook(p)
    ws = wb['Patch_Notes']
    old = [list(r) for r in ws.iter_rows(min_row=2, values_only=True) if r[0] and str(r[0]) != VER]
    ws.delete_rows(2, ws.max_row)
    rows = [[VER, DATE, i, t, NOTE] for i, t in enumerate(LINES, 1)] + [list(r[:5]) for r in old]
    for r in rows: ws.append(r)
    wb.save(p)
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import xlsx2csv
    wb = openpyxl.load_workbook(p, data_only=True)
    text = xlsx2csv.sheet_csv(wb['Patch_Notes'])
    with io.open(os.path.join(TABLES, 'Patch_Notes.csv'), 'w', encoding='utf-8-sig', newline='') as fp: fp.write(text)
    print(f'Notes.xlsx · Patch_Notes.csv: {VER} {len(LINES)}줄 + 이전 {len(old)}줄')


if __name__ == '__main__':
    main()

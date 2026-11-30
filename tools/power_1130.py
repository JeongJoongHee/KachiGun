# -*- coding: utf-8 -*-
"""11-30 전투력 + 차원 균열 소탕: Config.xlsx 에 Power_* 4줄 · Shop.xlsx 모든 광고 제거 설명 → csv 2개(Global_Config · Shop_Products)만 다시 씀.
이미 있는 Power_* 줄은 값을 그대로 둠(손으로 고친 값 지킴). 이 뒤에 strings_collect.py 를 돌릴 것 (영어는 그 파일 EN).
사용: PYTHONUTF8=1 python tools/power_1130.py"""
import io, os, sys
import openpyxl

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsx2csv

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = os.path.join(ROOT, 'Kachi_Gun', 'Table')
TABLES = os.path.join(ROOT, 'Kachi_Gun', 'Assets', 'Resources', 'Tables')
CONFIG = [
    ['Power_On', 1, '0/1', '전투력', 'Config.xlsx', '11-30 1 = 다이아 아래에 총 전투력 표시 · 0 = 끔 (오른쪽 버튼도 예전 자리)'],
    ['Power_Mul', 1, '배', '전투력', 'Config.xlsx', '11-30 화면에 보이는 전투력 크기 (1 = 초당 피해 기준 그대로)'],
    ['Power_Boss_W', 0.5, '비율', '전투력', 'Config.xlsx', '11-30 전투력에서 보스 피해가 차지하는 몫 (0 = 일반 몬스터 피해만 · 1 = 보스 피해만)'],
    ['Power_Base_W', 0.1, '비율', '전투력', 'Config.xlsx', '11-30 본진 체력 + % (단단한 방패) 를 전투력에 넣는 몫 (0.1 = 체력 +100% 면 전투력 +10%)'],
]
NOADS_DESC = '광고 없이 바로 보상 + 다이아 1000 · 비밀·보스·친구·균열 던전 소탕'


def write_csv(book, sheet):
    wb = openpyxl.load_workbook(os.path.join(T, book), data_only=True)
    text = xlsx2csv.sheet_csv(wb[sheet])
    with io.open(os.path.join(TABLES, xlsx2csv.csv_name(sheet) + '.csv'), 'w', encoding='utf-8-sig', newline='') as fp: fp.write(text)


def main():
    p = os.path.join(T, 'Config.xlsx')
    wb = openpyxl.load_workbook(p)
    ws = wb['Global_Config']
    have = {str(r[0]) for r in ws.iter_rows(min_row=2, values_only=True) if r[0]}
    add = [r for r in CONFIG if r[0] not in have]
    for r in add: ws.append(r)
    if add: wb.save(p)
    write_csv('Config.xlsx', 'Global_Config')

    p = os.path.join(T, 'Shop.xlsx')
    wb = openpyxl.load_workbook(p)
    ws = wb['Shop_Products']
    head = [c.value for c in ws[1]]
    dc = head.index('Description') + 1
    hit = 0
    for row in ws.iter_rows(min_row=2):
        if any(c.value == 'remove_all_ads' for c in row):
            ws.cell(row[0].row, dc).value = NOADS_DESC
            hit += 1
    assert hit == 1, hit
    wb.save(p)
    write_csv('Shop.xlsx', 'Shop_Products')
    print('Config 새 줄', len(add), '· Shop 설명', hit)


if __name__ == '__main__':
    main()

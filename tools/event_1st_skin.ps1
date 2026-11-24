# 이벤트 1차: Skin.xlsx 에 Acquire_Type 칸 + 18번 산타클로스 (수식 칸의 저장된 값을 지키려고 Excel 로 고침)
# 사용: powershell -NoProfile -File tools/event_1st_skin.ps1  (다시 돌려도 같은 값)
$path = (Resolve-Path (Join-Path $PSScriptRoot '..\Kachi_Gun\Table\Skin.xlsx')).Path
$xl = New-Object -ComObject Excel.Application
$xl.Visible = $false; $xl.DisplayAlerts = $false
try {
    $wb = $xl.Workbooks.Open($path)
    $ws = $wb.Worksheets.Item(1)
    $col = 22
    if ($ws.Cells.Item(1, $col).Value2 -ne 'Acquire_Type') {
        $ws.Cells.Item(1, 21).Copy($ws.Cells.Item(1, $col)) | Out-Null
        $ws.Cells.Item(1, $col).Value2 = 'Acquire_Type'
    }
    for ($r = 2; $r -le 19; $r++) { $ws.Cells.Item($r, $col).Value2 = 'Gems' }
    $v = @{ 1 = 18; 2 = '산타클로스'; 3 = 1; 4 = 0; 6 = 80; 7 = 80; 8 = 40; 9 = 40; 10 = 20; 11 = 20;
            18 = 'Char/skin_18'; 19 = 'Char/gun_18'; 20 = 'Art/Rig/c_18'; 21 = '이벤트 1차 (11-24)'; 22 = 'Event' }
    foreach ($k in @($v.Keys)) {
        $cell = $ws.Cells.Item(20, [int]$k)
        $val = $v[[int]$k]
        if ($val -is [int]) { $cell.Value2 = [double]$val } else { $cell.Value2 = [string]$val }
    }
    $wb.Save(); $wb.Close($false)
    "Skin.xlsx 고침"
} finally {
    $xl.Quit()
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($xl)
}

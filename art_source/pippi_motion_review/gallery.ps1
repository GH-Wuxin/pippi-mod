#requires -Version 7.4
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$project = (Get-Item -LiteralPath "$PSScriptRoot\..\..").FullName
$out = Join-Path (Get-Item -LiteralPath $project).Parent.FullName $(if ($env:PIPPI_REVIEW_NAME -match '^_pippi_[a-z0-9_]+$') { $env:PIPPI_REVIEW_NAME } else { '_pippi_performance_157' })
$gallery = "$out\preview"
if (!(Test-Path -LiteralPath "$project\Pippi.json")) { throw 'Missing Pippi project' }
$cards = Get-Content -LiteralPath "$PSScriptRoot\titles.json" -Raw | ConvertFrom-Json
$ids = $cards.id
if (($ids | Sort-Object -Unique).Count -ne 157 -or $cards.Count -ne 157) { throw 'Expected 157 different cards.' }
$takes = [ordered]@{}
$meta = Get-ChildItem -LiteralPath "$out\reports" -File -Filter 'capture-*.json' | Sort-Object Name
foreach ($item in $meta) {
    $key = $item.BaseName.Substring(8)
    $id = $key.Split('-')[0]
    if ($id -ne 'idle' -and $id -notin $ids) { continue }
    if ($key -notmatch '^[a-z0-9_]+(-plus|-light|-light-plus|-light-solo)?$') { continue }
    if (!(Test-Path -LiteralPath "$gallery\media\$key.mp4") -or !(Test-Path -LiteralPath "$gallery\media\$key.jpg")) { throw "Missing media for $key" }
    $clip = Get-Content -LiteralPath $item.FullName -Raw | ConvertFrom-Json
    if ($clip.name -ne $id -or $clip.frames -lt 20 -or $clip.fps -ne 60) { throw "Unexpected timing $key" }
    if ($clip.launch -ge 0 -and ($clip.catch -le $clip.launch -or $clip.catch -ge $clip.frames)) { throw "No catch in $key" }
    if ($clip.marks | Where-Object {$_ -ge $clip.frames -or $_ -lt 0}) { throw "Beat out of range in $key" }
    $takes[$key] = $clip
}
$rows = foreach ($c in $cards) {
    $k = $c.id
    if (!$takes.Contains($k) -or (($c.light -or $c.hit) -and !$takes.Contains("$k-light"))) { throw "Missing take $k" }
    [pscustomobject][ordered]@{
        '牌名'=$c.name
        '类型'=$c.type
        '联机牌'=$(if ($c.party) { '是' } else { '' })
        '持笔方式'=$(if ($takes[$k].launch -ge 0) { '离手' } else { '全程握笔' })
        '动作'=$c.move
        'Light 演示'=$(if ($c.light) { $c.light } elseif ($c.hit) { '段数不同' } elseif ($k -eq 'overaim') { '单目标' } else { '' })
        '动画编号'=$k
        '样片帧数'=$takes[$k].frames
    }
}
$away = ($rows | Where-Object '持笔方式' -EQ '离手').Count
$extra = ($cards | Where-Object light).Count
if ($takes.Count -ne 199 -or !$takes.Contains('idle') -or $away -ne 15 -or $extra -ne 26) {
    throw "Unexpected totals. $($takes.Count) takes, $away releases, $extra Light variations"
}
$rows | Export-Csv -Path "$out\动作清单.csv" -Encoding utf8BOM
$recordings = [ordered]@{}
foreach ($mode in 'normal','light') {
    $cue = "$out\reports\combat-$mode.json"
    if ((Test-Path -LiteralPath $cue) -and (Test-Path -LiteralPath "$gallery\combat-$mode.mp4")) {
        $recordings[$mode] = Get-Content -LiteralPath $cue -Raw | ConvertFrom-Json
    }
}
$catalog = [ordered]@{cards=$cards;takes=$takes;recordings=$recordings} | ConvertTo-Json -Depth 12 -Compress -EscapeHandling EscapeHtml
Set-Content -LiteralPath "$gallery\catalog.js" -Encoding utf8NoBOM -Value "window.motionRoom=$catalog"
foreach ($name in 'index.html','room.js','room.css') {
    Copy-Item -LiteralPath "$PSScriptRoot\gallery\$name" -Destination "$gallery\$name" -Force
}
Write-Output "$($cards.Count) cards / $($takes.Count) takes / $away releases / $extra Light variations."

#requires -Version 7.4
[CmdletBinding()]
param(
    [ValidatePattern('^[a-z0-9_,.-]*$')][string]$Names='',
    [string]$Tools='G:\Kdenlive\bin',
    [switch]$Force,
    [switch]$Check
)
$ErrorActionPreference='Stop'
$project = (Get-Item -LiteralPath "$PSScriptRoot\..\..").FullName
$out = Join-Path (Get-Item -LiteralPath $project).Parent.FullName $(if ($env:PIPPI_REVIEW_NAME -match '^_pippi_[a-z0-9_]+$') { $env:PIPPI_REVIEW_NAME } else { '_pippi_performance_157' })
if (!(Test-Path -LiteralPath "$project\Pippi.json")) { throw 'Missing Pippi project' }
$ff = Join-Path $Tools 'ffmpeg.exe'
$probe = Join-Path $Tools 'ffprobe.exe'
$dest = "$out\preview\media"
[void][IO.Directory]::CreateDirectory($dest)
$todo = if ($Names) { $Names.Split(',') } else {
    Get-ChildItem -LiteralPath "$out\reports" -Filter 'capture-*.json' -File |
        Sort-Object LastWriteTime | ForEach-Object { $_.BaseName.Substring(8) }
}
$ready = 0
$changed = 0
$frames = 0
function Test-MotionFile([string]$File,[int]$Count) {
    $query = @('-v','error','-select_streams','v:0','-show_entries','stream=codec_name,width,height,pix_fmt,r_frame_rate,nb_frames,duration','-of','json')
    $stream = (& $probe @query $File | ConvertFrom-Json).streams[0]
    if ($LASTEXITCODE -ne 0 -or $stream.nb_frames -ne $Count -or $stream.r_frame_rate -ne '60/1' -or $stream.width -ne 1280 -or $stream.height -ne 720 -or
            $stream.codec_name -ne 'h264' -or $stream.pix_fmt -ne 'yuv420p' -or [Math]::Abs([double]$stream.duration - $Count / 60) -gt .001) {
        throw "Frame or codec mismatch in $File. Expected $Count frames."
    }
}
foreach ($name in $todo) {
    if ($name -notmatch '^[a-z0-9_][a-z0-9_-]*$') { throw "Invalid score $name" }
    $source = "$out\frames\$name"
    $journal = Get-Item -LiteralPath "$out\reports\capture-$name.json"
    $data = Get-Content -Raw -LiteralPath $journal.FullName | ConvertFrom-Json
    $count = [int]$data.frames
    $outFile = "$dest\$name.mp4"
    $still = "$dest\$name.jpg"
    if ($data.fps -ne 60 -or $count -lt 20 -or $count -gt 1800 -or $data.hand.Count -ne 2*$count -or $data.head.Count -ne 2*$count) { throw "Bad take $name" }
    $frames += $count
    $ready++
    if ($Check) {
        Test-MotionFile $outFile $count
        if (!(Test-Path -LiteralPath $still)) { throw "Missing still for $name." }
        continue
    }
    if (!$Force -and (Test-Path -LiteralPath $outFile) -and (Test-Path -LiteralPath $still) -and
        (Get-Item -LiteralPath $outFile).LastWriteTimeUtc -ge $journal.LastWriteTimeUtc) { continue }
    $poster = [int]$data.contact
    if ($data.name -eq 'idle') { $poster = 232 }
    if ($data.name -eq 'overaim') { $poster = $data.marks[0]-1 }
    if ($poster -lt 0 -or $poster -ge $count) { throw "Missing contact $name" }
    $prefix = @('-hide_banner','-nostdin','-y','-loglevel','error','-filter_threads','2','-threads','3')
    $temp = "$dest\$name.encode.mp4"
    $filter = 'scale=1280:720:in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709:flags=lanczos,format=yuv420p'
    & $ff @prefix -framerate 60 -i "$source\%04d.jpg" -frames:v $count -an -vf $filter -c:v libx264 -threads 5 -preset fast -tune animation -crf 13 -g 15 -bf 2 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart $temp
    if ($LASTEXITCODE) { throw "Could not encode $name." }
    Test-MotionFile $temp $count
    Move-Item -LiteralPath $temp -Destination $outFile -Force
    Copy-Item -LiteralPath (Join-Path $source ('{0:D4}.jpg' -f $poster)) -Destination $still -Force
    $changed++
    if ($changed % 10 -eq 0) { Write-Output "Encoded $changed through $name" }
}
Write-Output "Finished $ready files / $frames frames. $changed newly encoded."

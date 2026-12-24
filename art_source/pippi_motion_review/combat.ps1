#requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^(normal|light)-charts-performer-capture-[0-9a-f]+$')][string]$Run,
    [string]$Tools='G:\Kdenlive\bin'
)
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath "$PSScriptRoot\..\..\..").FullName
$out=Join-Path $root '_pippi_performance_157'
$source=Join-Path "$out\qa" $Run
$mode=$Run.Split('-')[0]
$ff=Join-Path $Tools 'ffmpeg.exe'
$probe=Join-Path $Tools 'ffprobe.exe'
$report=Get-Content -LiteralPath "$source\report.txt"
if($report[-1].Trim() -ne 'DONE failures=0'){throw 'The capture has not passed.'}
$groups=Get-ChildItem -LiteralPath "$source\frames" -File -Filter '*.jpg' | Sort-Object Name
$count=$groups.Count
for ($i=0;$i -lt $count;$i++){
    if($groups[$i].Name -ne ('{0:D4}.jpg' -f $i)){throw "Missing frame $i"}
}
$names=@{}
foreach ($row in (Get-Content -LiteralPath "$PSScriptRoot\titles.json" -Raw | ConvertFrom-Json)){
    $names[$row.id]=$row.name
}
$lastId=''
$played=@{}
$marks=foreach($entry in $report){
    if($entry -notmatch '\bFRAME (\d+) ([a-z0-9_]+) hit=') {continue}
    $frame=[int]$Matches[1]
    $id=$Matches[2]
    if($id -eq $lastId){continue}
    if(!$names.ContainsKey($id)){throw "Unknown card $id"}
    $title=$names[$id]
    if ($id -in 'number_one','hand_speed') { $title+='+' }
    if ($played[$id]) { $title+=' · Hidden' }
    $played[$id]=$true
    [pscustomobject][ordered]@{id=$id;name=$title;start=$(if ($lastId) { $frame-14 } else { 0 });contact=$frame}
    $lastId=$id
}
if ($marks.Count -ne 22 -or $played.Count -ne 20 -or $marks[-1].contact+60 -ge $count){
    throw "Incomplete recording, got $($marks.Count) actions and $count frames"
}
$lang=if($mode -eq 'normal'){'普通'}else{'Light'}
$meta=@(';FFMETADATA1',"title=Pippi · $lang · 实战演出")
for ($i=0; $i -lt $marks.Count; $i++){
    $from=$marks[$i].start
    $to=if($i+1 -lt $marks.Count){$marks[$i+1].start}else{$count}
    if($to -le $from){throw "Invalid chapter $i"}
    $label=$marks[$i].name -replace '([\\;#=])','\$1'
    $meta+=@('[CHAPTER]','TIMEBASE=1/60',"START=$from","END=$to","title=$label")
}
$metaFile="$out\reports\combat-$mode.ffmeta"
$video="$out\preview\combat-$mode.mp4"
Set-Content -LiteralPath $metaFile -Encoding utf8NoBOM -Value $meta
& $ff -v error -y -framerate 60 -i "$source\frames\%04d.jpg" -f ffmetadata -i $metaFile -map 0:v:0 -map_chapters 1 -map_metadata 1 -an -vf 'scale=1280:720:in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709:flags=lanczos,format=yuv420p' -c:v libx264 -preset fast -threads 6 -crf 15 -g 30 -tune animation -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart $video
if($LASTEXITCODE){throw 'FFmpeg failed'}
$data=& $probe -v error -select_streams v:0 -count_frames -show_streams -show_chapters -of json $video | ConvertFrom-Json
if($LASTEXITCODE -or $data.streams[0].nb_read_frames -ne $count -or $data.streams[0].r_frame_rate -ne '60/1' -or $data.chapters.Count -ne $marks.Count){throw 'Recording verification failed'}
for ($i=0; $i -lt $marks.Count; $i++){
    if($data.chapters[$i].tags.title -ne $marks[$i].name){throw "Incorrect chapter title $i"}
}
$marks | ConvertTo-Json | Set-Content -LiteralPath "$out\reports\combat-$mode.json" -Encoding utf8NoBOM
Write-Output "$lang $count frames / $($marks.Count) chapters / $($played.Count) different cards"

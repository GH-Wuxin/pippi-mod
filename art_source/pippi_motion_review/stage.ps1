#requires -Version 7.4
param([ValidateSet('setup','sync','check','render','run')][string]$Mode='sync',
      [ValidatePattern('^[a-z0-9_-]+$')][string]$Job='audit',
      [ValidatePattern('^[A-Za-z0-9,._-]*$')][string]$Cards='',
      [ValidatePattern('^[A-Za-z0-9,._-]*$')][string]$Options='',
      [string]$Engine='',
      [ValidateSet('vulkan','opengl3','opengl3_angle')][string]$Driver='vulkan')
$ErrorActionPreference='Stop'
$project=(Get-Item -LiteralPath "$PSScriptRoot\..\..").FullName
$root=(Get-Item -LiteralPath $project).Parent.FullName
$out=Join-Path $root $(if ($env:PIPPI_REVIEW_NAME -match '^_pippi_[a-z0-9_]+$') { $env:PIPPI_REVIEW_NAME } else { '_pippi_performance_157' })
$stage=Join-Path $out 'studio'
if (!$Engine){$Engine=Join-Path $root 'tools\MegaDot\MegaDot_v4.5.1-stable_mono_win64_console.exe'}
if(!(Test-Path -LiteralPath "$project\Pippi.json")) {throw 'Run this from art_source/pippi_motion_review'}
foreach($dir in $stage,"$out\shots","$out\frames","$out\preview","$out\reports","$out\logs","$out\home","$out\local"){
    [void][IO.Directory]::CreateDirectory($dir)
}
function Copy-ReviewInputs([string]$Source,[string]$To) {
    & robocopy.exe $Source $To /E /XJ /R:1 /W:1 /NJH /NJS /NFL /NDL /NP | Out-Null
    if($LASTEXITCODE -gt 7){throw "Cannot prepare $Source"}
}
if ($Mode -eq 'setup') {
    foreach($part in 'images\creature_visuals','images\vfx','images\ui','images\powers','images\card_portraits','audio\monsters\main_menu','audio\vfx','localization'){
        if(Test-Path -LiteralPath "$project\Pippi\$part"){Copy-ReviewInputs "$project\Pippi\$part" "$stage\Pippi\$part"}
    }
}
foreach($part in 'scenes\creature_visuals','scenes\vfx'){Copy-ReviewInputs "$project\Pippi\$part" "$stage\Pippi\$part"}
Get-ChildItem -LiteralPath $PSScriptRoot -File |
    Where-Object { $_.Extension -in '.gd','.tscn','.godot','.gdshader' } | Copy-Item -Destination $stage
Copy-Item -LiteralPath "$project\tests\Pippi.Replay.Tests\pippi_pose_check.gd" -Destination $stage
# V7 reference scripts live only in the test project.
$ref=Join-Path $stage 'reference'
[void][IO.Directory]::CreateDirectory($ref)
$inputs=@('score skeleton skin','actions pose body','depth spatial','float_pose hover','expression_score portrait_parts expressive','gaze lively','focus focused')
for($i=0;$i -lt $inputs.Count;$i++){
    $art='pippi_motion_lab'
    if($i){$art+='_v'+($i+1)}
    foreach($name in $inputs[$i].Split(' ')){
        $file="$project\art_source\$art\$name.gd"
        if(Test-Path -LiteralPath $file){
            $s=[IO.File]::ReadAllText($file) -replace 'res://(\w+\.gd")','res://reference/$1' -replace 'res://ready','res://Pippi/images/creature_visuals/pippi/key_poses/ready'
            [IO.File]::WriteAllText("$ref\$name.gd",$s)
        }
    }
}
if($Mode -eq 'sync'){return}
$env:APPDATA="$out\home"
$env:LOCALAPPDATA="$out\local"
$env:DOTNET_CLI_HOME="$out\home"
$env:DOTNET_ROOT='C:\Program Files\dotnet'
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$common=@('--path',$stage,'--audio-driver','Dummy')
if($Mode -eq 'setup'){
    & $Engine --headless @common --import --log-file "$out\logs\import.log" *> "$out\logs\setup.txt"
    $rc=$LASTEXITCODE
    Get-Content -LiteralPath "$out\logs\setup.txt" | Select-String -Pattern 'ERROR:|SCRIPT ERROR|WARNING:' | Select-Object -First 12
    if($rc){throw 'Import failed'}
    exit 0
}
$tag=if ($Cards){$Job+'-'+$Cards.Split(',')[0]}else{$Job}
if($Options){$tag+='-'+$Options}
$log="$out\logs\$tag"
$userArgs=@('--',"--job=$Job","--cards=$Cards","--options=$Options")
if($Mode -eq 'check'){
    $cmd=@('--headless','--quit-after','3600')+$common+@('--log-file',"$log.log")
    if ($Job -eq 'poses'){$cmd+=@('--script','res://pippi_pose_check.gd')}
    $cmd+=$userArgs
    & $Engine @cmd *> "$log.txt"
    $rc=$LASTEXITCODE
    Get-Content -LiteralPath "$log.txt" | Select-Object -First 32
} elseif($Mode -eq 'render') {
    $procArgs=@('--path',('"' + $stage + '"'),'--audio-driver','Dummy','--rendering-driver',$Driver,
        '--log-file',('"' + $log + '.log"'),'--position','-32000,-32000','--disable-vsync','--fixed-fps','60')
    if ($Job -in 'sheet','layout','wash'){$procArgs+=@('--quit-after','120')}
    if ($Job -in 'pixels','throughput','refresh'){$procArgs+=@('--quit-after','3600')}
    $procArgs+=$userArgs
    $proc=Start-Process -FilePath $Engine -WorkingDirectory $stage -WindowStyle Hidden -PassThru -ArgumentList $procArgs -RedirectStandardOutput "$log.out" -RedirectStandardError "$log.err"
    if(!$proc.WaitForExit(5400000)){throw 'Render timeout'}
    $rc=$proc.ExitCode
    Get-Content -LiteralPath "$log.out" -Tail 14
    Get-Content -LiteralPath "$log.err" | Select-Object -First 15
} else {
    & $Engine @common --rendering-driver $Driver @userArgs
    exit $LASTEXITCODE
}
if ($rc -or (Select-String -LiteralPath "$log.log" -Quiet -Pattern 'SCRIPT ERROR|SHADER ERROR|Parse Error|Assertion failed|ERROR: (?!Failed to read the root certificate store)')) {throw "Review job $tag failed"}
exit 0

param([string]$BuildFolder,[string]$Output,[int]$Runs=3,[switch]$Pictures)
$ErrorActionPreference="Stop"
$exe=(Resolve-Path -LiteralPath (Join-Path $BuildFolder 'SakuraMail.exe')).Path
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
$bytes=(Get-ChildItem -LiteralPath $BuildFolder -File -Recurse | Measure-Object -Property Length -Sum).Sum
foreach($n in 1..$Runs) {
    $dir=(New-Item -ItemType Directory -Path (Join-Path $dest "Run$n")).FullName
    $maxWorkingSet=0L
    $start=[DateTime]::UtcNow
    # В режиме показа нужен настоящий экран для события Present и замеров GPU.
    $paramsPlayer=@('-force-d3d11','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',"$dir\player.log",'-trial',$dir,"$($start.Ticks)")
    if($Pictures){$paramsPlayer+='-pictures'}
    & $exe @paramsPlayer
    Start-Sleep -Milliseconds 120
    $process=Get-Process -Name SakuraMail -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe -and $_.StartTime -ge $start.AddMilliseconds(-50)} | Select-Object -First 1
    while($process -and !$process.WaitForExit(10)){
        $process.Refresh()
        if(!$process.HasExited) {
            $maxWorkingSet=[Math]::Max([long]$process.WorkingSet64,$maxWorkingSet)
        }
        if(([DateTime]::UtcNow-$start).TotalSeconds -gt 90){throw 'Test timeout'}
    }
    $file=Join-Path $dir 'run.txt'
    if(!(Test-Path -LiteralPath $file)){throw "Player failed, see $dir"}
    Add-Content -LiteralPath $file -Value "PeakWorkingSet=$maxWorkingSet`nBuildBytes=$bytes"
    Get-Content -LiteralPath $file | Select-Object -First 6
    Start-Sleep -Milliseconds 700
}

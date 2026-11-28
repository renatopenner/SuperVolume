$target = Join-Path $env:LOCALAPPDATA 'Programs\SuperVolume\SuperVolume.exe'
$cmd = "`"$target`" --minimized"
$res = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = $cmd }
Write-Host "ReturnValue: $($res.ReturnValue), ProcessId: $($res.ProcessId)"
Start-Sleep -Seconds 3
Get-Process -Name 'SuperVolume' -ErrorAction SilentlyContinue | Select-Object Id, ProcessName, WorkingSet64, StartTime, Path

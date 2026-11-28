$target = Join-Path $env:LOCALAPPDATA 'Programs\SuperVolume\SuperVolume.exe'
Copy-Item 'C:\SuperVolume\publish\SuperVolume.exe' $target -Force

# Start SuperVolume in background (minimized to tray)
$proc = Start-Process $target -ArgumentList '--minimized' -PassThru
Start-Sleep -Seconds 2

Get-Process -Name 'SuperVolume' -ErrorAction SilentlyContinue | Select-Object Id, ProcessName, WorkingSet64, StartTime, Path

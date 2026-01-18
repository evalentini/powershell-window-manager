Import-Module .\WindowToolsv3.dll
$windows = Get-CurrentSessionWindowInfo
$hwnd = $windows[0].Handle
Write-Host "Capturing window with handle: $hwnd"
Export-WindowImage -Hwnd $hwnd

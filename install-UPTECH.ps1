$ErrorActionPreference = "Stop"
$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$target = Join-Path ${env:ProgramFiles} "UPTECH"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $source "dist\UPTECH.exe") $target -Force
Copy-Item (Join-Path $source "dist\styles.css") $target -Force
Copy-Item (Join-Path $source "dist\app.js") $target -Force
Copy-Item (Join-Path $source "dist\assets") (Join-Path $target "assets") -Recurse -Force
$shell = New-Object -ComObject WScript.Shell
$desktop = [Environment]::GetFolderPath("CommonDesktopDirectory")
$shortcut = $shell.CreateShortcut((Join-Path $desktop "UPTECH.lnk"))
$shortcut.TargetPath = Join-Path $target "UPTECH.exe"
$shortcut.WorkingDirectory = $target
$shortcut.IconLocation = Join-Path $target "UPTECH.exe"
$shortcut.Description = "UPTECH — إدارة السوبيرات"
$shortcut.Save()
$uninstall = @"
`$ErrorActionPreference = 'SilentlyContinue'
Remove-Item -LiteralPath '$target' -Recurse -Force
Remove-Item -LiteralPath '$desktop\UPTECH.lnk' -Force
"@
Set-Content (Join-Path $target "uninstall-UPTECH.ps1") $uninstall -Encoding UTF8
Write-Host "UPTECH installed in $target"
Start-Process (Join-Path $target "UPTECH.exe")

$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$lib = Join-Path $dir 'pkg\lib\net462'
$rt = Join-Path $dir 'pkg\runtimes'
$out = Join-Path $dir 'dist\UPTECH.exe'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/out:$out" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll `
  /r:System.IO.Compression.FileSystem.dll /r:System.Xml.Linq.dll `
  /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll `
  "/r:$lib\Microsoft.Web.WebView2.Core.dll" `
  "/r:$lib\Microsoft.Web.WebView2.WinForms.dll" `
  "/resource:$dir\app.html,uptech.html" `
  "/resource:$dir\styles.css,styles.css" `
  "/resource:$dir\app.js,app.js" `
  "/resource:$dir\assets\uptech-logo.svg,uptech-logo.svg" `
  "/resource:$lib\Microsoft.Web.WebView2.Core.dll,core.dll" `
  "/resource:$lib\Microsoft.Web.WebView2.WinForms.dll,winforms.dll" `
  "/resource:$rt\win-x64\native\WebView2Loader.dll,loader64.dll" `
  "/resource:$rt\win-x86\native\WebView2Loader.dll,loader86.dll" `
  "/win32icon:$dir\assets\uptech-logo.ico" `
  "$dir\Program.cs"
if ($LASTEXITCODE -ne 0) { throw 'فشل إنشاء UPTECH.exe' }
Copy-Item "$dir\styles.css" "$dir\dist\styles.css" -Force
Copy-Item "$dir\app.js" "$dir\dist\app.js" -Force
Remove-Item "$dir\dist\assets" -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$dir\dist\assets" | Out-Null
Copy-Item "$dir\assets\*" "$dir\dist\assets" -Recurse -Force
Write-Host "تم إنشاء: $out"

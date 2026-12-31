$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force bin | Out-Null
    & "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /target:winexe /win32icon:Wired.ico /win32manifest:app.manifest /out:bin\WiredCursor.exe @(Get-ChildItem -File *.cs -Exclude MouseArt.cs | ForEach-Object {$_.FullName})
    if ($LASTEXITCODE) { throw 'Build failed' }
} finally { Pop-Location }
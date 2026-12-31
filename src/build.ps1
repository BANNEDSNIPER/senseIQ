$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /target:winexe /optimize+ /platform:x64 /out:..\SenseIQ.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Security.dll SenseIQ.cs NativeCapture.cs LiveSession.cs LiveChecks.cs Uninstaller.cs UninstallChecks.cs Calibration.cs Updater.cs VisionAI.cs
    if($LASTEXITCODE){exit $LASTEXITCODE}
} finally { Pop-Location }

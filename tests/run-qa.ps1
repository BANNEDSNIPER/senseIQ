$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try{
    & .\src\build.ps1
    if($LASTEXITCODE){throw "Build failed: $LASTEXITCODE"}
    $dir=Join-Path $root ('qa\run-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /target:exe /main:SenseIQ.QAConsole /optimize+ /platform:x64 "/out:$dir\SenseIQ.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Security.dll src\*.cs tests\QAConsole.cs
    if($LASTEXITCODE){throw "QA build failed: $LASTEXITCODE"}
    & "$dir\SenseIQ.exe"
    if($LASTEXITCODE){throw "QA failed: $LASTEXITCODE"}
    Write-Output 'PASS: isolated analysis math and safe removal fixtures. No real user files touched.'
}finally{Pop-Location}

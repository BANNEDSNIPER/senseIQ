$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try{
    & .\src\build.ps1
    if($LASTEXITCODE){throw "Build failed: $LASTEXITCODE"}
    $exe=(Resolve-Path .\SenseIQ.exe).Path
    $p=Start-Process -FilePath $exe -ArgumentList '--self-test' -Wait -PassThru -WindowStyle Hidden
    if($p.ExitCode){throw "Self test failed: $($p.ExitCode)"}
    Write-Output 'PASS: controlled model parser and sensitivity calculations, local endpoint restriction. No real gameplay/model inference.'
}finally{Pop-Location}

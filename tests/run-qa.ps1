param([string]$Feed)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    & .\src\build.ps1
    if($LASTEXITCODE){throw "Build failed: $LASTEXITCODE"}
    $exe=Join-Path $root 'SenseIQ.exe'
    $fixtureRoot=Join-Path $root ('qa\run-'+[guid]::NewGuid().ToString('N'))
    $fixture=Join-Path $fixtureRoot 'intact-fixture'
    function Run-App([string]$Arguments) {
        $p=Start-Process -FilePath $exe -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
        if($p.ExitCode){throw "App diagnostic failed: $($p.ExitCode) ($Arguments)"}
        Write-Output "PASS: $Arguments"
    }
    Run-App ('--fixture "'+$fixture+'"')
    Run-App '--self-test'
    Run-App ('--ui-test "'+$fixture+'"')
    $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /target:exe /optimize+ /platform:x64 /out:tests\LifecycleChecks.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Security.dll tests\LifecycleChecks.cs src\Recorder.cs src\Calibration.cs src\VisionAI.cs src\RecordingLibrary.cs src\RecordingStorage.cs src\Updater.cs
    if($LASTEXITCODE){throw "QA build failed: $LASTEXITCODE"}
    if($Feed){& .\tests\LifecycleChecks.exe $fixture $Feed}else{& .\tests\LifecycleChecks.exe $fixture}
    if($LASTEXITCODE){throw "Lifecycle tests failed: $LASTEXITCODE"}
    Write-Output 'QA complete. Fixtures are synthetic. No real vision-model call or gameplay capture was performed.'
} finally { Pop-Location }

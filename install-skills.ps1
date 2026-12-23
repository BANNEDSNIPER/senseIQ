$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$names = 'design', 'unslop', 'motionify', 'app-lifecycle-qa', 'handoff', 'website-launch-checks'
foreach ($agent in '.agents', '.claude') {
    foreach ($name in $names) {
        $source = Join-Path $root "skills\$name"
        $target = Join-Path $root "$agent\skills\$name"
        if (-not (Test-Path -LiteralPath (Join-Path $source 'SKILL.md'))) {
            throw "Missing canonical skill: $name"
        }
        New-Item -ItemType Directory -Path $target -Force | Out-Null
        foreach ($file in Get-ChildItem -LiteralPath $source -File -Recurse) {
            $relative = $file.FullName.Substring($source.Length).TrimStart('\','/')
            $destination = Join-Path $target $relative
            New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $destination -Force
            if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $destination).Hash) {
                throw "Skill copy hash mismatch: $agent/$name/$relative"
            }
        }
        Write-Output "Verified $agent/skills/$name"
    }
}

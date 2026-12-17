# Creates the tag <package>-v<version> for every package in Packages/ that does not have it yet,
# on the current commit, and pushes only those tags. Run it on main after the merge.
# Usage: scripts/publish-tags.ps1 [-DryRun]
param([switch]$DryRun)

$ErrorActionPreference = 'Stop'
Set-Location (git rev-parse --show-toplevel)

$branch = git rev-parse --abbrev-ref HEAD
if ($branch -ne 'main') {
    throw "You are on '$branch'. Tags go on main after the merge: run 'git checkout main; git pull' first."
}

if (git status --porcelain) {
    throw 'The working tree has changes. Commit or stash them first.'
}

$created = @()
foreach ($manifest in Get-ChildItem Packages/*/package.json) {
    $package = Get-Content $manifest.FullName -Raw | ConvertFrom-Json
    $tag = "$($package.name)-v$($package.version)"

    git rev-parse -q --verify "refs/tags/$tag" *> $null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "exists   $tag"
        continue
    }

    Write-Host "creating $tag"
    if (-not $DryRun) {
        git tag -a $tag -m "$($package.name) $($package.version)"
        $created += $tag
    }
}

if ($DryRun) {
    Write-Host 'Dry run: nothing was created or pushed.'
    return
}

if ($created.Count -eq 0) {
    Write-Host 'No new tags.'
    return
}

git push origin @created
Write-Host "Pushed $($created.Count) tag(s)."

function C-Prepare-Release {
    <#
    .SYNOPSIS
    Raises the shared version and prepares all six changelogs for release.

    .DESCRIPTION
    Run on the work branch after its last merge of main. The new version in src/Directory.Build.props must exceed
    main's version and every DI release tag. The next minor and patch versions keep main's prerelease label.

    In each CHANGELOG.md, the top "## Unreleased" section becomes "## <version>", keeping its notes. Where there
    are no notes the command writes "No code changes." Review that wording for each package before committing.
    The release check refuses any remaining "## Unreleased" section or empty release notes.

    Running it again renames the sections prepared above main's version, keeping the notes. It returns each package,
    its version on main, the new version and the changelog to review.

    .PARAMETER Patch
    Raise the patch version for fixes alone. By default the minor version rises and the patch resets to zero.

    .PARAMETER Version
    Set an explicit release version, including any prerelease label.

    .EXAMPLE
    C-Prepare-Release

    .EXAMPLE
    C-Prepare-Release -Patch

    .EXAMPLE
    C-Prepare-Release -Version 1.0.0-beta.1
    #>
    [CmdletBinding(DefaultParameterSetName = 'Raise')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param(
        [Parameter(ParameterSetName = 'Raise')][switch]$Patch,
        [Parameter(ParameterSetName = 'Explicit', Mandatory)][semver]$Version
    )

    $ErrorActionPreference = 'Stop'
    $PSNativeCommandUseErrorActionPreference = $true

    function Get-MainVersion {
        # The last main before the move to src/Directory.Build.props states the same version in all six csprojs.
        $versions = @(git -C $script:RepositoryRoot grep -h -o '<Version>[^<]*</Version>' origin/main -- 'src/Directory.Build.props' 'src/*/*.csproj' |
            Sort-Object -Unique)
        if ($versions.Count -ne 1) { throw "Expected one DI version on main. Found $($versions -join ', ')." }
        [semver]([xml]$versions[0]).Version
    }

    function Get-RaisedVersion([semver]$From) {
        $label = if ($From.PreReleaseLabel) { "-$($From.PreReleaseLabel)" }
        if ($Patch) { [semver]"$($From.Major).$($From.Minor).$($From.Patch + 1)$label" }
        else { [semver]"$($From.Major).$($From.Minor + 1).0$label" }
    }

    function Get-NewestReleasedVersion {
        git -C $script:RepositoryRoot tag --list 'Compze.DependencyInjection*/v*' |
            ForEach-Object {
                $released = $null
                if ([semver]::TryParse(($_ -split '/v')[1], [ref]$released)) { $released }
            } |
            Sort-Object |
            Select-Object -Last 1
    }

    function Test-PendingSection([string]$Heading) {
        if ($Heading -eq 'Unreleased') { return $true }
        $preparedVersion = $null
        [semver]::TryParse($Heading, [ref]$preparedVersion) -and $preparedVersion -gt $mainVersion
    }

    function Get-PreparedChangelog([string]$Path) {
        $text = Get-TextFileContent -Path $Path
        $sections = [regex]::Matches($text, '(?m)^##[ \t]+(?<heading>.+?)[ \t]*$')
        $heading = "## $Version"
        $newSection = "$heading`n`n- No code changes.`n"
        if ($sections.Count -eq 0) { return $text.TrimEnd() + "`n`n$newSection" }

        $first = $sections[0]
        if ($sections | Select-Object -Skip 1 | Where-Object { Test-PendingSection $_.Groups['heading'].Value }) {
            throw "Combine all notes since $mainVersion in one ## Unreleased section at the top of $Path."
        }

        if (-not (Test-PendingSection $first.Groups['heading'].Value)) {
            return $text.Insert($first.Index, "$newSection`n")
        }

        $end = if ($sections.Count -gt 1) { $sections[1].Index } else { $text.Length }
        $notesStart = $first.Index + $first.Length
        if ([string]::IsNullOrWhiteSpace($text.Substring($notesStart, $end - $notesStart))) {
            return $text.Remove($first.Index, $end - $first.Index).Insert($first.Index, "$newSection`n")
        }
        $text.Remove($first.Index, $first.Length).Insert($first.Index, $heading)
    }

    git -C $script:RepositoryRoot fetch --quiet --tags origin main
    if ((git -C $script:RepositoryRoot merge-base origin/main HEAD) -ne (git -C $script:RepositoryRoot rev-parse origin/main)) {
        throw 'Merge origin/main before preparing the release. The checkout lacks commits from main.'
    }

    $mainVersion = Get-MainVersion
    if (-not $Version) { $Version = Get-RaisedVersion $mainVersion }
    if ($Version.BuildLabel) { throw "NuGet drops build metadata. Choose a version without +$($Version.BuildLabel)." }
    if ($Version -le $mainVersion) { throw "$Version must be above main's version, $mainVersion." }
    $newestReleased = Get-NewestReleasedVersion
    if ($newestReleased -and $Version -le $newestReleased) { throw "$Version must be above the latest DI release, $newestReleased." }

    # Prepare every edit before writing anything so a refusal leaves the checkout unchanged.
    $source = Join-Path $script:RepositoryRoot 'src'
    $props = Join-Path $source 'Directory.Build.props'
    $propsText = Get-TextFileContent -Path $props
    $versionElement = [regex]'<Version>[^<]+</Version>'
    if ($versionElement.Matches($propsText).Count -ne 1) { throw "Expected one <Version> in $props." }
    $packages = @(Get-ChildItem -Path (Join-Path $source '*/*.csproj') -File)
    if ($packages.Count -ne 6) { throw "Expected six DI packages in $source. Found $($packages.Count)." }
    $preparations = foreach ($package in $packages) {
        $changelog = Join-Path $package.DirectoryName 'CHANGELOG.md'
        [pscustomobject]@{
            Package   = $package.BaseName
            From      = $mainVersion.ToString()
            To        = $Version.ToString()
            Changelog = $changelog
            Text      = Get-PreparedChangelog $changelog
        }
    }

    Set-TextFileContent -Path $props -Text ($versionElement.Replace($propsText, "<Version>$Version</Version>"))
    foreach ($preparation in $preparations) {
        Set-TextFileContent -Path $preparation.Changelog -Text $preparation.Text
    }

    Write-Host "Review all six changelogs, including each 'No code changes.' entry, before committing."
    $preparations | Select-Object Package, From, To, Changelog
}

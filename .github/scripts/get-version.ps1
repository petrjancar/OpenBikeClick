<#
.SYNOPSIS
    Prints the app's version, X.Y.Z, from OpenBikeClick.App.csproj and checks it; with a pre-release
    tag, prints X.Y.Z-beta.N.

.DESCRIPTION
    Without -Tag: fails when the tag vX.Y.Z already exists on origin on another commit than
    HEAD, because that version is released and the next one has to be set first. The commit of
    the release itself passes. A pre-release tag vX.Y.Z-beta.N does not count as the release.

    With -Tag: fails unless the tag has the form vX.Y.Z or vX.Y.Z-beta.N and its X.Y.Z equals the
    project's version. Prints the tag without the v, which is the version to build.

    See docs/git-workflow.md, Releasing. Exit code 1 on failure.

.EXAMPLE
    pwsh .github/scripts/get-version.ps1

.EXAMPLE
    pwsh .github/scripts/get-version.ps1 -Tag v1.2.3

.EXAMPLE
    pwsh .github/scripts/get-version.ps1 -Tag v1.2.3-beta.1
#>
[CmdletBinding()]
param(
    [AllowEmptyString()]
    [string] $Tag,

    # For tests: another project file.
    [string] $Project = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'src/OpenBikeClick.App/OpenBikeClick.App.csproj')
)

$ErrorActionPreference = 'Stop'

function Stop-WithError([string] $Message) {
    Write-Host ($env:GITHUB_ACTIONS -eq 'true' ? "::error::$Message" : "ERROR: $Message")
    exit 1
}

# \z instead of $, which would also accept a line break at the end.
$number = '(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)'

$version = ([xml](Get-Content -LiteralPath $Project -Raw)).Project.PropertyGroup.VersionPrefix | Where-Object { $_ } | Select-Object -First 1
if ($version -cnotmatch "^$number\z") {
    Stop-WithError "The version '$version' in $(Split-Path $Project -Leaf) is not of the form X.Y.Z."
}

if ($PSBoundParameters.ContainsKey('Tag')) {
    # A release vX.Y.Z, or a pre-release vX.Y.Z-beta.N (update-notice design D8).
    if ($Tag -cnotmatch "^v(?<core>$number)(?<pre>-beta\.(0|[1-9][0-9]*))?\z") {
        Stop-WithError "The tag '$Tag' is not a release version. Use the form vX.Y.Z, for example v1.2.3, or vX.Y.Z-beta.N for a pre-release, for example v1.2.3-beta.1."
    }
    if ($Matches.core -cne $version) {
        Stop-WithError "The tag '$Tag' differs from the version $version in OpenBikeClick.App.csproj. Tag v$version or v$version-beta.N, or change the version in a pull request first."
    }
    $version = $Tag.Substring(1)
}
else {
    # An annotated tag is listed twice: the tag object, and with ^{} the commit it points to.
    $refs = @(git ls-remote --exit-code --tags origin "refs/tags/v$version" "refs/tags/v$version^{}")
    switch ($LASTEXITCODE) {
        0 {
            $tagged = ($refs | Sort-Object { $_.Contains('^{}') } -Descending | Select-Object -First 1) -split '\s+' | Select-Object -First 1
            # The commit of the release itself passes: its tag may be pushed while its CI runs.
            if ($tagged -ne (git rev-parse HEAD)) {
                Stop-WithError "Version $version is already released. Raise <VersionPrefix> in OpenBikeClick.App.csproj (docs/git-workflow.md, Releasing)."
            }
        }
        2 { }
        default { Stop-WithError "Could not read the tags of origin (git exit code $LASTEXITCODE)." }
    }
}


$version
# Otherwise the caller sees git's exit code 2 (no such tag) in $LASTEXITCODE, and a workflow step fails.
exit 0

<#
.SYNOPSIS
    Prints the version of a release tag: 1.2.3 for v1.2.3.

.DESCRIPTION
    Exit code 1 when the tag is not of the form vX.Y.Z (see docs/git-workflow.md, Releasing).

.EXAMPLE
    pwsh .github/scripts/get-release-version.ps1 -Tag v1.2.3
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [AllowEmptyString()]
    [string] $Tag
)

$ErrorActionPreference = 'Stop'

# \z instead of $, which would also accept a line break at the end.
if ($Tag -cnotmatch '^v(?<version>(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*))\z') {
    $message = "The tag '$Tag' is not a release version. Use the form vX.Y.Z, for example v1.2.3."
    Write-Host ($env:GITHUB_ACTIONS -eq 'true' ? "::error::$message" : "ERROR: $message")
    exit 1
}

$Matches.version

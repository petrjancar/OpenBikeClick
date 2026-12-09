<#
.SYNOPSIS
    Checks Conventional Commits headers of commits or of a pull request title.

.DESCRIPTION
    Rules (see docs/git-workflow.md):
      - type(scope)!: description
      - type is one of feat, fix, refactor, docs, test, ci, chore, revert
      - scope is optional, lowercase kebab-case; ! is optional
      - the description starts with a lowercase letter and does not end with a period
      - a commit header is at most 72 characters; a pull request title at most 64,
        because GitHub appends " (#123)" when the title becomes the merge commit title
      - a pull request contains no merge commits (rebase onto main instead)

    Modes:
      -Base/-Head  check every commit in Base..Head
      -Title       check a pull request title
      -Header      check one commit header (for local use)

    Exit code 0 when everything passes, 1 otherwise.

.EXAMPLE
    pwsh .github/scripts/check-commits.ps1 -Base origin/main -Head HEAD
.EXAMPLE
    pwsh .github/scripts/check-commits.ps1 -Title 'feat(obc-server): add tcp server'
#>
[CmdletBinding(DefaultParameterSetName = 'Range')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Range')]
    [string] $Base,

    [Parameter(Mandatory, ParameterSetName = 'Range')]
    [string] $Head,

    [Parameter(Mandatory, ParameterSetName = 'Title')]
    [AllowEmptyString()]
    [string] $Title,

    [Parameter(Mandatory, ParameterSetName = 'Header')]
    [AllowEmptyString()]
    [string] $Header
)

$ErrorActionPreference = 'Stop'

$Types = 'feat', 'fix', 'refactor', 'docs', 'test', 'ci', 'chore', 'revert'
$Pattern = '^(?<type>[a-z]+)(\((?<scope>[a-z0-9]+(-[a-z0-9]+)*)\))?(?<breaking>!)?: (?<description>.+)$'
$MaxCommitHeader = 72
$MaxTitle = 64

# Returns the list of problems with one header; empty when it is valid.
function Get-HeaderProblem([string] $Text, [int] $MaxLength) {
    $problems = [System.Collections.Generic.List[string]]::new()
    $match = [regex]::Match($Text, $Pattern)

    if (-not $match.Success) {
        $problems.Add("not in the form 'type(scope): description' (lowercase type and scope)")
    }
    else {
        $type = $match.Groups['type'].Value
        $description = $match.Groups['description'].Value
        if ($type -cnotin $Types) {
            $problems.Add("type '$type' is not one of: $($Types -join ', ')")
        }
        if ($description -cnotmatch '^[a-z]') {
            $problems.Add('description must start with a lowercase letter')
        }
        if ($description.EndsWith('.')) {
            $problems.Add('description must not end with a period')
        }
    }

    if ($Text.Length -gt $MaxLength) {
        $problems.Add("$($Text.Length) characters, the maximum is $MaxLength")
    }

    return , $problems
}

function Write-Problem([string] $Message) {
    # GitHub Actions turns ::error:: lines into annotations.
    if ($env:GITHUB_ACTIONS -eq 'true') { Write-Host "::error::$Message" } else { Write-Host "ERROR: $Message" }
}

$failed = $false

switch ($PSCmdlet.ParameterSetName) {
    'Title' {
        foreach ($problem in (Get-HeaderProblem $Title $MaxTitle)) {
            Write-Problem "Pull request title '$Title': $problem"
            $failed = $true
        }
        if (-not $failed) { Write-Host "OK: pull request title '$Title'" }
    }

    'Header' {
        foreach ($problem in (Get-HeaderProblem $Header $MaxCommitHeader)) {
            Write-Problem "Header '$Header': $problem"
            $failed = $true
        }
        if (-not $failed) { Write-Host "OK: '$Header'" }
    }

    'Range' {
        $merges = @(git rev-list --merges "$Base..$Head")
        if ($LASTEXITCODE -ne 0) { throw "git rev-list failed for $Base..$Head" }
        foreach ($sha in $merges | Where-Object { $_ }) {
            $subject = git log -1 --format=%s $sha
            Write-Problem "Commit $($sha.Substring(0, 7)) '$subject' is a merge commit; rebase the branch onto main instead of merging main into it"
            $failed = $true
        }

        $commits = @(git log --no-merges --format='%H%x09%s' "$Base..$Head")
        if ($LASTEXITCODE -ne 0) { throw "git log failed for $Base..$Head" }
        foreach ($line in $commits | Where-Object { $_ }) {
            $sha, $subject = $line -split "`t", 2
            foreach ($problem in (Get-HeaderProblem $subject $MaxCommitHeader)) {
                Write-Problem "Commit $($sha.Substring(0, 7)) '$subject': $problem"
                $failed = $true
            }
        }

        $count = $merges.Count + $commits.Count
        if (-not $failed) { Write-Host "OK: $count commit(s) in $Base..$Head" }
    }
}

if ($failed) { exit 1 }
exit 0

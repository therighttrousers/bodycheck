<#
.SYNOPSIS
Prepares an isolated rewrite of some files' comments, or of a doc, or copies a finished rewrite back into the
repository.

.DESCRIPTION
The workspace contains the code of Core and the game (C#, Godot shaders and GDScript), with every whole-line comment
removed, so that a session can read the code without reading the repository's old prose, which it would imitate. Lines
inside string literals are data, so they stay, even if they look like comments. Its AGENTS.md contains only the
guideline. The prompt for the session is written beside the workspace, in prompt.txt. SKILL.md gives the whole
process.

With -Path, the session writes the comments of those files.

With -Doc, the session writes that doc from facts.md, which a reviewer extracts from the old doc into the workspace.
The workspace keeps the comments of the code under the doc's directory, and copies any docs in its
subdirectories, since those are rewritten first. It also contains format.md, the rules for the doc's format.

-Apply copies the rewritten files back into the repository. It warns about each one whose code differs from the code
when the workspace was prepared, comparing with the copies saved in the original directory beside the workspace.

.EXAMPLE
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Path src\BodyCheck.Core\Scripts -OutDir $env:TEMP\rewrite-scripts
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Doc src\BodyCheck.Core\Scripts\architecture.md -OutDir $env:TEMP\doc
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -OutDir $env:TEMP\rewrite-scripts -Apply
#>
param(
    # The files to rewrite the comments of, or directories whose code files to rewrite, relative to the repository.
    [string[]] $Path,
    # The doc to rewrite, relative to the repository.
    [string] $Doc,
    [Parameter(Mandatory)] [string] $OutDir,
    [switch] $Apply
)
$ErrorActionPreference = "Stop"
$repo = (Resolve-Path "${PSScriptRoot}\..\..\..").Path
$workspace = Join-Path $OutDir 'workspace'
$listPath = Join-Path $OutDir 'files.txt'
$original = Join-Path $OutDir 'original'
. (Join-Path $PSScriptRoot 'Get-LineKinds.ps1')

if ($Apply) {
    # The code without its comments, blank lines or trailing spaces, so that only a change to the code differs. Lines
    # inside strings are compared exactly.
    function Get-Code([string] $file, [string[]] $lines) {
        $kinds = Get-LineKinds $file $lines
        $code = for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($kinds[$i] -eq 'String') { $lines[$i] }
            elseif ($kinds[$i] -eq 'Code' -and $lines[$i].Trim()) { $lines[$i].TrimEnd() }
        }
        $code -join "`n"
    }
    foreach ($file in Get-Content $listPath) {
        $text = [IO.File]::ReadAllText((Join-Path $workspace $file)) -replace "`r`n", "`n"
        $target = Join-Path $repo $file
        if ($file -match $codePattern -and
            (Get-Code $file ($text -split "`n" -replace "`r")).TrimEnd() -cne
            (Get-Code $file @(Get-Content (Join-Path $original $file))).TrimEnd()) {
            Write-Warning "The rewrite changed code in $file, not only comments."
        }
        [IO.File]::WriteAllText($target, $text)
    }
    return
}

if ([bool] $Path -eq [bool] $Doc) { throw 'Give either -Path or -Doc.' }
if (Test-Path $OutDir) { throw "$OutDir already exists." }
New-Item -ItemType Directory -Force $workspace | Out-Null

# Repository paths use forward slashes, as git prints them.
function ConvertTo-RepoPath([string] $path) { $path -replace '\\', '/' -replace '^\./', '' }

if ($Path) {
    $pathspecs = foreach ($item in $Path) {
        if ($item -match $codePattern) { $item } else { $codeExtensions | ForEach-Object { "$item/*.$_" } }
    }
    $files = @(git -C $repo ls-files -- $pathspecs)
    if (-not $files) { throw "No code files in $Path." }
    $keepComments = @()
} else {
    $files = @(ConvertTo-RepoPath $Doc)
    $docDir = Split-Path $files[0]
    $keepComments = @(git -C $repo ls-files -- ($codeExtensions | ForEach-Object { "$docDir/*.$_" }))
    foreach ($child in git -C $repo ls-files -- "$docDir/*/architecture.md") {
        $target = Join-Path $workspace $child
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        Copy-Item (Join-Path $repo $child) $target
    }
}
[IO.File]::WriteAllText($listPath, ($files -join "`n") + "`n")

$pathspecs = foreach ($root in 'src/BodyCheck.Core', 'game/bodycheck') {
    $codeExtensions | ForEach-Object { "$root/*.$_" }
}
foreach ($file in git -C $repo ls-files -- $pathspecs) {
    $target = Join-Path $workspace $file
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    $lines = @(Get-Content (Join-Path $repo $file))
    if ($file -notin $keepComments) {
        $kinds = Get-LineKinds $file $lines
        $lines = @(for ($i = 0; $i -lt $lines.Count; $i++) { if ($kinds[$i] -ne 'Comment') { $lines[$i] } })
    }
    [IO.File]::WriteAllText($target, ($lines -join "`n") + "`n")
}
foreach ($file in $files | Where-Object { $_ -match $codePattern }) {
    $target = Join-Path $original $file
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    Copy-Item (Join-Path $repo $file) $target
}
$guideline = Get-Content (Join-Path $PSScriptRoot 'guideline.md') -Raw
[IO.File]::WriteAllText((Join-Path $workspace 'AGENTS.md'), $guideline)

if ($Path) {
    $fileList = ($files | ForEach-Object { "- $_" }) -join "`n"
    $prompt = @"
The comments have been removed from every code file in this workspace. Write the doc comments and inline comments that
these files should have:

$fileList

Read any other file you need, to understand how the code is used, but change only these files, and only their
comments. Keep the code exactly as it is. Work as AGENTS.md says.
"@
} else {
    # The rules for the doc's format: the architecture docs' sections and the design doc format they extend.
    $rootRules = (Get-Content (Join-Path $repo 'AGENTS.md') -Raw) -replace '(?s)^.*?(## Architecture docs.*?)(\n## .*)?$', '$1'
    $designRules = (Get-Content (Join-Path $repo 'docs\designs\AGENTS.md') -Raw) -replace '(?s)^.*?(## Design doc format.*)$', '$1'
    [IO.File]::WriteAllText((Join-Path $workspace 'format.md'), "# The doc's format`n`n$rootRules`n`n$designRules")
    $prompt = @"
Write $($files[0]), a doc for the code in its directory. facts.md lists everything it must say, with the citations
and links to keep beside each fact. format.md gives the doc's sections and format. Its links are relative to the
doc's own directory, as facts.md gives them. Work as AGENTS.md says.

Say only what facts.md says. Read the code in the directory, and any other code you need, only to understand the
facts: don't add any member, number or behaviour that facts.md doesn't mention, even if the code or its comments show
it. Make the doc about as long as facts.md, or shorter.

facts.md is your source, not a draft: don't copy its bullets, one to a line. Write the doc to explain the design to
someone about to work on this code. Group related facts, and connect them, in short paragraphs, using a list only
where the items are parallel, such as one entry per class. Each fact should appear once, where a reader would look
for it.

Use the headings that facts.md gives, in its order, and add no others, not even subheadings.
"@
}
[IO.File]::WriteAllText((Join-Path $OutDir 'prompt.txt'), $prompt)
"$($files.Count) file(s) to rewrite in $workspace"

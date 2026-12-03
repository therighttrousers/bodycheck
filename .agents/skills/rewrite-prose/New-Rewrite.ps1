<#
.SYNOPSIS
Prepares an isolated rewrite of some files' comments, of a doc or of some decision records, or copies a finished rewrite
back into the repository.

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

With -Record, the session writes those decision records, each from its own facts-NNN.md, where NNN is the record's
number. The workspace has no code, since a record is history and mustn't be brought up to date.

-Apply copies the rewritten files back into the repository. It warns about each one whose code differs from the code
when the workspace was prepared, comparing with the copies saved in the original directory beside the workspace. To a
decision record it adds the sentence that says it was reworded, and it lists what differs from the committed record in
things a rewording mustn't change.

.EXAMPLE
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Path src\BodyCheck.Core\Scripts -OutDir $env:TEMP\rewrite-scripts
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Doc src\BodyCheck.Core\Scripts\architecture.md -OutDir $env:TEMP\doc
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -Record docs\decision-records\007-one-tile-gaps.md -OutDir $env:TEMP\007
.\.agents\skills\rewrite-prose\New-Rewrite.ps1 -OutDir $env:TEMP\rewrite-scripts -Apply
#>
param(
    # The files to rewrite the comments of, or directories whose code files to rewrite, relative to the repository.
    [string[]] $Path,
    # The doc to rewrite, relative to the repository.
    [string] $Doc,
    # The decision records to reword, relative to the repository.
    [string[]] $Record,
    [Parameter(Mandatory)] [string] $OutDir,
    [switch] $Apply
)
$ErrorActionPreference = "Stop"
$repo = (Resolve-Path "${PSScriptRoot}\..\..\..").Path
$workspace = Join-Path $OutDir 'workspace'
$listPath = Join-Path $OutDir 'files.txt'
$original = Join-Path $OutDir 'original'
. (Join-Path $PSScriptRoot 'Get-LineKinds.ps1')

$recordPattern = '^docs/decision-records/\d{3}-[^/]+\.md$'

# Adds the sentence that says a record was reworded, under its status line, or under its title if it has none. A record
# that already has the sentence in the repository keeps its date.
function Add-RewordingSentence([string] $text, [string] $target) {
    $date = Get-Date -Format 'yyyy-MM-dd'
    if ((Get-Content $target -Raw) -match '(?m)^Reworded on (\d{4}-\d\d-\d\d)') { $date = $Matches[1] }
    $sentence = "Reworded on $date, keeping its meaning and numbering, to steer agents away from a prose style " +
        'that had drifted into these records (067 §4.3).'
    $lines = [Collections.Generic.List[string]] @($text -split "`n" | Where-Object { $_ -notlike 'Reworded on *' })
    $at = [Math]::Max(0, $lines.FindIndex({ param($line) $line -like 'Status:*' }))
    $lines.InsertRange($at + 1, [string[]] @('', $sentence, ''))
    (($lines -join "`n") -replace "`n{3,}", "`n`n").TrimEnd() + "`n"
}

# Joins hard-wrapped lines, since a record has one line to a paragraph or list item. Headings, tables and code blocks
# are left as they are. Markdown renders the joined lines the same.
function Join-WrappedLines([string] $text) {
    $lines = [Collections.Generic.List[string]]::new()
    $inCode = $false
    $joinable = $false
    foreach ($line in $text -split "`n") {
        $isFence = $line -match '^\s*(```|~~~)'
        $isBlock = $inCode -or $isFence -or -not $line.Trim() -or $line -match '^\s*(#|\||>)'
        if ($joinable -and -not $isBlock -and $line -notmatch '^\s*([-*+]|\d+\.|\([a-z]\))\s') {
            $lines[$lines.Count - 1] = $lines[$lines.Count - 1].TrimEnd() + ' ' + $line.Trim()
        } else {
            $lines.Add($line)
        }
        $joinable = -not $isBlock
        if ($isFence) { $inCode = -not $inCode }
    }
    $lines -join "`n"
}

# Lists what differs from the committed record in things a rewording mustn't change. Item numbers are compared in
# order; the rest only as sets, so a repeat that was lost goes unnoticed.
function Compare-Record([string] $file, [string] $text) {
    $old = (git -C $repo show "HEAD:$file") -join "`n"
    $new = $text -replace '(?m)^Reworded on .*$', ''
    $itemPattern = '(?m)^\s*- \[[ x~]\] [0-9.]*\d'
    $items = { param($s) [regex]::Matches($s, $itemPattern) | ForEach-Object { $_.Value.Trim() } }
    if (((& $items $old) -join '; ') -cne ((& $items $new) -join '; ')) {
        Write-Warning "${file}: the items, their checkboxes or their order differ."
    }
    $checks = [ordered] @{
        'headings and status' = '(?m)^(#.*|Status:.*)$'
        'links'               = '\]\([^)]*\)'
        'citations'           = '\b0\d\d(?: §[0-9.]*\d)?'
        'code names'          = '`[^`\n]+`'
        'numbers'             = '\d+(?:\.\d+)?'
        'quotations'          = '"[^"\n]*"'
        'table rows'          = '(?m)^\s*\|.*$'
        'numbered list lines' = '(?m)^\s*\d+\.(?=\s)'
    }
    foreach ($check in $checks.GetEnumerator()) {
        $before = @([regex]::Matches($old, $check.Value) | ForEach-Object { $_.Value.Trim() })
        $after = @([regex]::Matches($new, $check.Value) | ForEach-Object { $_.Value.Trim() })
        $lost = @($before | Select-Object -Unique | Where-Object { $after -cnotcontains $_ })
        $added = @($after | Select-Object -Unique | Where-Object { $before -cnotcontains $_ })
        if ($lost -or $added) {
            Write-Warning "${file}: $($check.Key): lost [$($lost -join ' ; ')], added [$($added -join ' ; ')]."
        }
    }
    "${file}: $(($old -split '\s+').Count) words before, $(($new -split '\s+').Count) after"
}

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
        if ($file -match $recordPattern) {
            $text = Add-RewordingSentence (Join-WrappedLines $text) $target
            Compare-Record $file $text
        }
        [IO.File]::WriteAllText($target, $text)
    }
    return
}

if (@($Path, $Doc, $Record | Where-Object { $_ }).Count -ne 1) { throw 'Give one of -Path, -Doc and -Record.' }
if (Test-Path $OutDir) { throw "$OutDir already exists." }
New-Item -ItemType Directory -Force $workspace | Out-Null

# Repository paths use forward slashes, as git prints them.
function ConvertTo-RepoPath([string] $path) { $path -replace '\\', '/' -replace '^\./', '' }

$guideline = Get-Content (Join-Path $PSScriptRoot 'guideline.md') -Raw

if ($Record) {
    $files = @($Record | ForEach-Object { ConvertTo-RepoPath $_ })
    foreach ($file in $files) {
        if ($file -notmatch $recordPattern -or -not (Test-Path (Join-Path $repo $file))) { throw "No record at $file." }
        $target = Join-Path $workspace $file
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        # A placeholder, so that a writer with only reading and editing tools can write the record.
        [IO.File]::WriteAllText($target, "(to be written)`n")
    }
    [IO.File]::WriteAllText($listPath, ($files -join "`n") + "`n")
    $rules = Get-Content (Join-Path $PSScriptRoot 'record-rules.md') -Raw
    [IO.File]::WriteAllText((Join-Path $workspace 'AGENTS.md'), $guideline + $rules)
    $fileList = ($files | ForEach-Object {
        "- $_, from facts-$((Split-Path $_ -Leaf).Substring(0, 3)).md"
    }) -join "`n"
    $prompt = @"
Write these decision records. Each now contains only a placeholder line: replace it with the whole record, every item,
in several edits if need be.

$fileList

A record's facts file lists everything it must say. Take nothing from another record's facts file. Work as AGENTS.md
says.

You are writing the record itself, as the person who was there would write it, for a colleague who needs to know what
was decided and why. A facts file is raw notes, one fact to a bullet. A record is not a list of facts:

- Combine related facts into full sentences and short paragraphs. Most items are a paragraph or two.
- Use a nested list only for three or more parallel things, such as options or candidates, with one entry for each.
  Never give each sentence its own bullet.
- Never write about the record or the notes, as in "the record gives this mechanism" or "emphasized in the record".
  State the thing itself. Show emphasis by *emphasizing* the word.
- An item starts on its number's line, with its question or subject. Where an item states a decision or a subject
  rather than a question, don't turn it into a question. Write "Decision:", "Decision (Neil):", "Options:" or
  "Rationale:" where it helps a reader find that part.
- Don't repeat a fact to join sentences.

Say everything that the facts file says and nothing more. Don't add a reason, a connection or a conclusion that it doesn't
state, nor a qualifier such as "some", "for example", "including" or "among them". Keep how sure each statement is,
its tense, and who said or decided it. Leave out the "Ambiguous:" notes, and don't resolve an ambiguity yourself.
Never move a fact from one item or section to another. Make each record clearly shorter than its facts file.

Use plain, standard English. Choose precise verbs: not "hold", "keep", "take", "go", "ask" or "live" where another
says more, such as "contains", "retains", "receives", "requests" or "is stored". Quotations and code names stay as
they are.
"@
    [IO.File]::WriteAllText((Join-Path $OutDir 'prompt.txt'), $prompt)
    "$($files.Count) record(s) to reword in $workspace"
    return
}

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

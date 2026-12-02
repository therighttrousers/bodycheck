# Dot-source this for Get-LineKinds, which New-Rewrite.ps1 and Format-CommentWidth.ps1 share.

# PowerShell comes with the C# compiler, whose parser knows where each string literal starts and ends.
Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp

# The files whose comments can be rewritten: C#, Godot shaders and GDScript.
$codeExtensions = 'cs', 'gdshader', 'gdshaderinc', 'gd'
$codePattern = "\.($($codeExtensions -join '|'))`$"

# Returns the kind of each line of a file, by the file's extension:
# - Comment: a whole-line comment.
# - String: a line that starts inside a string literal, so all of it is data, even if it looks like a comment.
# - Code: any other line.
function Get-LineKinds([string] $file, [string[]] $lines) {
    $kinds = [string[]]::new($lines.Count)
    if ($file -like '*.gd') {
        # The quotes of the multi-line string that is open, if one is.
        $open = $null
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            if ($open) { $kinds[$i] = 'String' }
            # Region markers fold code in the editor, so they count as code.
            elseif ($line -match '^\s*#(?!(end)?region\b)') { $kinds[$i] = 'Comment'; continue }
            else { $kinds[$i] = 'Code' }
            # Each match is an escape, a whole one-line string, a comment, or the quotes of a multi-line string.
            $at = 0
            while ($at -lt $line.Length) {
                if ($open) {
                    $match = [regex]::Match($line.Substring($at), "\\.|$open")
                    if (-not $match.Success) { break }
                    if ($match.Value -eq $open) { $open = $null }
                } else {
                    $match = [regex]::Match($line.Substring($at), '"""|''''''|"(\\.|[^"\\])*"|''(\\.|[^''\\])*''|#.*')
                    if (-not $match.Success) { break }
                    if ($match.Value -in '"""', "'''") { $open = $match.Value }
                }
                $at += $match.Index + $match.Length
            }
        }
        return , $kinds
    }

    # The spans of the string literals that cross lines. Shaders have no strings.
    $spans = @()
    if ($file -like '*.cs') {
        $root = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($lines -join "`n").GetRoot()
        # An interpolated string is a node of several tokens, and any other string is one token.
        $strings = @($root.DescendantNodes() | Where-Object { $_ -is
                [Microsoft.CodeAnalysis.CSharp.Syntax.InterpolatedStringExpressionSyntax] })
        $strings += @($root.DescendantTokens() | Where-Object {
                [Microsoft.CodeAnalysis.CSharp.CSharpExtensions]::Kind($_).ToString() -match 'StringLiteralToken$' })
        $spans = @($strings | Where-Object { $_.ToString().Contains("`n") } | ForEach-Object Span)
    }
    $start = 0
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $inString = $false
        foreach ($span in $spans) {
            if ($span.Start -lt $start -and $start -lt $span.End) { $inString = $true }
        }
        $kinds[$i] = if ($inString) { 'String' } elseif ($lines[$i] -match '^\s*//') { 'Comment' } else { 'Code' }
        $start += $lines[$i].Length + 1
    }
    , $kinds
}

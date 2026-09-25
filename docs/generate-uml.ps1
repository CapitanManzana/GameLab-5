<#
.SYNOPSIS
    Scans C# scripts in GameLab5/Assets/Scripts and generates an interactive Mermaid UML class diagram
    in docs/architecture.md for DocFX.
.DESCRIPTION
    Extracts classes, interfaces, inheritance, properties, serialized fields, key methods, and relationships.
#>

[CmdletBinding()]
param(
    [string]$ScriptsPath,
    [string]$OutputFile
)

$ErrorActionPreference = "Stop"

# Determine script directory and repo root
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Resolve-Path (Join-Path $ScriptDir "..")

if (-not $ScriptsPath) {
    $ScriptsPath = Join-Path $RepoRoot "GameLab5/Assets/Scripts"
}
if (-not $OutputFile) {
    $OutputFile = Join-Path $ScriptDir "architecture.md"
}

Write-Host "Scanning scripts at: $ScriptsPath" -ForegroundColor Cyan

if (-not (Test-Path $ScriptsPath)) {
    Write-Error "Scripts directory not found at: $ScriptsPath"
    exit 1
}

# Collect all .cs files excluding Editor tools and temporary directories
$csFiles = Get-ChildItem -Path $ScriptsPath -Filter "*.cs" -Recurse | Where-Object {
    $_.FullName -notmatch '[\\/]Editor[\\/]' -and
    $_.FullName -notmatch '[\\/]obj[\\/]' -and
    $_.FullName -notmatch '[\\/]bin[\\/]'
}

$types = @()
$relationships = @()
$knownTypeNames = [System.Collections.Generic.HashSet[string]]::new()

# First pass: Discover all type names
foreach ($file in $csFiles) {
    $rawContent = [System.IO.File]::ReadAllText($file.FullName)
    
    # Strip comments
    $noBlockComments = [System.Text.RegularExpressions.Regex]::Replace($rawContent, '/\*[\s\S]*?\*/', '')
    $cleanContent = [System.Text.RegularExpressions.Regex]::Replace($noBlockComments, '//.*$', '', [System.Text.RegularExpressions.RegexOptions]::Multiline)

    # Match class/interface definitions
    $typePattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*(?:public|internal|abstract|sealed|static|\s)*\s*(class|interface|struct)\s+([A-Za-z0-9_]+)(?:<[^>]+>)?(?:\s*:\s*([A-Za-z0-9_,\s<>]+))?'
    $matches = [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $typePattern)

    foreach ($m in $matches) {
        $kind = $m.Groups[1].Value
        $name = $m.Groups[2].Value
        $knownTypeNames.Add($name) | Out-Null
    }
}

# Second pass: Extract details for each type
foreach ($file in $csFiles) {
    $relativePath = $file.FullName.Substring($ScriptsPath.Length).TrimStart('\', '/')
    $folderName = (Split-Path -Parent $relativePath)
    if ([string]::IsNullOrWhiteSpace($folderName)) {
        $category = "Core"
    } else {
        $category = $folderName.Replace('\', '/')
    }

    $rawContent = [System.IO.File]::ReadAllText($file.FullName)
    $noBlockComments = [System.Text.RegularExpressions.Regex]::Replace($rawContent, '/\*[\s\S]*?\*/', '')
    $cleanContent = [System.Text.RegularExpressions.Regex]::Replace($noBlockComments, '//.*$', '', [System.Text.RegularExpressions.RegexOptions]::Multiline)

    $typePattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*(?:public|internal|abstract|sealed|static|\s)*\s*(class|interface|struct)\s+([A-Za-z0-9_]+)(?:<[^>]+>)?(?:\s*:\s*([A-Za-z0-9_,\s<>]+))?'
    $typeMatches = [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $typePattern)

    foreach ($m in $typeMatches) {
        $kind = $m.Groups[1].Value
        $name = $m.Groups[2].Value
        $baseString = $m.Groups[3].Value

        $baseTypes = @()
        if (-not [string]::IsNullOrWhiteSpace($baseString)) {
            $baseTypes = $baseString.Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ }
        }

        # Extract members
        $members = @()

        # Properties (both with 'public' or interface properties without modifier)
        $propPattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*(?:public\s+(?:virtual|override|abstract|static\s+)?|(?=[A-Za-z0-9_<>\[\]?]+\s+[A-Za-z0-9_]+\s*\{\s*(?:get|set)))([A-Za-z0-9_<>\[\]?]+)\s+([A-Za-z0-9_]+)\s*\{\s*(?:get|set)'
        foreach ($p in [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $propPattern)) {
            $pType = $p.Groups[1].Value
            $pName = $p.Groups[2].Value
            if ($pName -ne $name -and $pName -ne "class") {
                $members += "+$pType $pName"
                if ($knownTypeNames.Contains($pType) -and $pType -ne $name) {
                    $relationships += "$name --> $pType : references"
                }
            }
        }

        # Public fields
        $pubFieldPattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*public\s+(?!class|interface|struct|enum|void)([A-Za-z0-9_<>\[\]?]+)\s+([A-Za-z0-9_]+)\s*(?:=|;)'
        foreach ($f in [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $pubFieldPattern)) {
            $fType = $f.Groups[1].Value
            $fName = $f.Groups[2].Value
            if ($fName -ne "class" -and $fName -ne $name) {
                $members += "+$fType $fName"
                if ($knownTypeNames.Contains($fType) -and $fType -ne $name) {
                    $relationships += "$name --> $fType : references"
                }
            }
        }

        # Serialized or private fields of known types
        $fieldPattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*(?:private|protected|internal)?\s*(?!class|interface|struct|enum|void)([A-Za-z0-9_<>\[\]?]+)\s+([A-Za-z0-9_]+)\s*(?:=|;)'
        foreach ($f in [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $fieldPattern)) {
            $fType = $f.Groups[1].Value
            $fName = $f.Groups[2].Value
            if ($knownTypeNames.Contains($fType) -and $fType -ne $name) {
                $relationships += "$name --> $fType : references"
            }
        }

        # Serialized fields for members display
        $serFieldPattern = '(?m)\[(?:SerializeField|Tooltip\([^\)]+\)|Header\([^\)]+\))\s*\]\s*(?:private|protected)?\s*([A-Za-z0-9_<>\[\]?]+)\s+([A-Za-z0-9_]+)\s*(?:=|;)'
        foreach ($f in [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $serFieldPattern)) {
            $fType = $f.Groups[1].Value
            $fName = $f.Groups[2].Value
            $members += "-$fType $fName"
        }

        # Methods: for interfaces (can omit public) vs classes (explicit public)
        if ($kind -eq "interface") {
            $methodPattern = '(?m)^\s*(?!if|while|for|foreach|switch|return|new|yield)([A-Za-z0-9_<>\[\]]+)\s+([A-Za-z0-9_]+)\s*\(([^)]*)\)\s*(?:\{[^}]*\}|;)'
        } else {
            $methodPattern = '(?m)^\s*(?:\[[^\]]+\]\s*)*public\s+(?:virtual|override|abstract|static\s+)?(?!class|struct|interface|enum|if|while|for)([A-Za-z0-9_<>\[\]]+)\s+([A-Za-z0-9_]+)\s*\(([^)]*)\)'
        }

        $reservedKeywords = @('if', 'while', 'for', 'foreach', 'switch', 'return', 'yield', 'new', 'get', 'set', 'catch', 'throw')
        foreach ($mtd in [System.Text.RegularExpressions.Regex]::Matches($cleanContent, $methodPattern)) {
            $retType = $mtd.Groups[1].Value
            $mName = $mtd.Groups[2].Value
            $rawParams = $mtd.Groups[3].Value

            if ($mName -ne $name -and $reservedKeywords -notcontains $mName -and $reservedKeywords -notcontains $retType) {
                # Clean params for mermaid
                $paramList = @()
                if (-not [string]::IsNullOrWhiteSpace($rawParams)) {
                    $paramList = $rawParams.Split(',') | ForEach-Object {
                        $parts = $_.Trim().Split(' ') | Where-Object { $_ }
                        if ($parts.Length -ge 2) {
                            $pType = $parts[0]
                            if ($knownTypeNames.Contains($pType) -and $pType -ne $name) {
                                $relationships += "$name ..> $pType : uses"
                            }
                            "$($parts[0]) $($parts[1])"
                        } else {
                            $_.Trim()
                        }
                    }
                }
                $paramStr = ($paramList -join ", ") -replace '[<>]', ''
                $members += "+$mName($paramStr)"
            }
        }

        # Detect interface implementation and base classes
        foreach ($b in $baseTypes) {
            if ($b -match '^I[A-Z]') {
                $relationships += "$b <|.. $name : implements"
            } elseif ($b -ne "MonoBehaviour" -and $b -ne "ScriptableObject" -and $knownTypeNames.Contains($b)) {
                $relationships += "$b <|-- $name : inherits"
            }
        }

        # Extract XML summary if available
        $summary = "Game component."
        $summaryMatch = [System.Text.RegularExpressions.Regex]::Match($rawContent, "(?s)///\s*<summary>\s*([\s\S]*?)\s*///\s*</summary>\s*(?:\[[^\]]+\]\s*)*(?:public|internal|abstract|sealed|static|\s)*\s*(?:class|interface|struct)\s+" + [System.Text.RegularExpressions.Regex]::Escape($name))
        if ($summaryMatch.Success) {
            $rawSummary = $summaryMatch.Groups[1].Value
            $cleanSummary = [System.Text.RegularExpressions.Regex]::Replace($rawSummary, '(?m)^\s*///\s*', ' ').Trim()
            $cleanSummary = [System.Text.RegularExpressions.Regex]::Replace($cleanSummary, '\s+', ' ')
            if (-not [string]::IsNullOrWhiteSpace($cleanSummary)) {
                $summary = $cleanSummary
            }
        }

        $typeInfo = [PSCustomObject]@{
            Name = $name
            Kind = $kind
            Category = $category
            BaseTypes = $baseTypes
            Members = $members | Select-Object -Unique
            Summary = $summary
            File = $relativePath
        }
        $types += $typeInfo
    }
}

# Deduplicate relationships
$uniqueRelationships = $relationships | Select-Object -Unique

# Generate Mermaid block
$mermaidLines = @()
$mermaidLines += "classDiagram"
$mermaidLines += "    direction TB"

# Group by category
$categories = $types | Group-Object Category
foreach ($cat in $categories) {
    $catName = $cat.Name
    $mermaidLines += ""
    $mermaidLines += "    %% --- Subsystem: $catName ---"
    foreach ($t in $cat.Group) {
        $mermaidLines += "    class $($t.Name) {"
        if ($t.Kind -eq "interface") {
            $mermaidLines += "        <<interface>>"
        }
        foreach ($mem in $t.Members | Select-Object -First 10) {
            # Sanitize member string for Mermaid
            $safeMem = $mem -replace '[<>]', ''
            $mermaidLines += "        $safeMem"
        }
        if ($t.Members.Count -gt 10) {
            $mermaidLines += "        +... ($($t.Members.Count - 10) more members)"
        }
        $mermaidLines += "    }"
    }
}

$mermaidLines += ""
$mermaidLines += "    %% --- Relationships ---"
foreach ($rel in $uniqueRelationships) {
    $mermaidLines += "    $rel"
}

$mermaidCode = $mermaidLines -join "`n"

# Markdown constants
$fence = '```'
$nowUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'")
$totalClasses = @($types | Where-Object { $_.Kind -eq "class" }).Count
$totalInterfaces = @($types | Where-Object { $_.Kind -eq "interface" }).Count

# Generate Dynamic Subsystem Breakdown
$subsystemSections = @()
foreach ($cat in $categories) {
    $subSection = "### Subsystem: $($cat.Name)`n"
    foreach ($t in $cat.Group) {
        $subSection += "* **``$($t.Name)``** (*$($t.Kind)*): $($t.Summary)`n"
    }
    $subsystemSections += $subSection
}
$breakdownContent = $subsystemSections -join "`n"

# Generate Dynamic Table Rows
$tableRows = @()
foreach ($t in $types) {
    $bases = if ($t.BaseTypes.Count -gt 0) { ($t.BaseTypes -join ", ") } else { "None" }
    $cleanFile = $t.File.Replace('\', '/')
    $safeSummary = $t.Summary -replace '\|', '-'
    $tableRows += "| **``$($t.Name)``** | ``$($t.Kind)`` | ``$cleanFile`` | $bases | $safeSummary |"
}
$tableContent = $tableRows -join "`n"

$mdContent = @"
# Architecture & Class Diagrams

This document is **automatically generated** from the project's C# scripts located in ``GameLab5/Assets/Scripts``. It provides a high-level view of system components, class hierarchies, and communication patterns.

> [!TIP]
> This diagram renders interactively with full dark theme support powered by **Mermaid.js** in DocFX.

---

## Complete UML Class Diagram

$fence`mermaid
$mermaidCode
$fence

---

## Subsystem Breakdown

$breakdownContent

---

## Component Index

| Type | Kind | Subsystem / Path | Implements / Inherits | Description |
| :--- | :--- | :--- | :--- | :--- |
$tableContent

---

*Last auto-generated on: $nowUtc via ``generate-uml.ps1``*
"@

[System.IO.File]::WriteAllText($OutputFile, $mdContent, [System.Text.Encoding]::UTF8)

Write-Host "UML diagram successfully generated at: $OutputFile" -ForegroundColor Green
Write-Host "Discovered $($types.Count) types ($totalClasses classes, $totalInterfaces interfaces)." -ForegroundColor Green

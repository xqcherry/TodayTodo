param(
    [string]$ExePath = "$PSScriptRoot\..\publish\TodayTodo\TodayTodo.App.exe"
)

$resolvedExe = Resolve-Path -LiteralPath $ExePath -ErrorAction Stop
$startupDir = [Environment]::GetFolderPath("Startup")
$shortcutPath = Join-Path $startupDir "TodayTodo.lnk"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $resolvedExe.Path
$shortcut.WorkingDirectory = Split-Path -Parent $resolvedExe.Path
$shortcut.Description = "TodayTodo desktop widget"
$shortcut.Save()

Write-Host "Startup shortcut created: $shortcutPath"

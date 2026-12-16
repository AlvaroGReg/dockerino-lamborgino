# Run on an interactive desktop: powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File tests/UiSmoke/ProjectFoldersUiSmoke.ps1
# Requires the .NET 10 SDK. All application data and build output are isolated.
$ErrorActionPreference = 'Stop'
if ([Threading.Thread]::CurrentThread.ApartmentState -ne 'STA') {
    throw 'Run this script in an STA Windows PowerShell process.'
}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class FolderSmokeMouse {
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
}
'@

$tempBase = Join-Path $env:TEMP 'opencode'
if (-not (Test-Path -LiteralPath $tempBase -PathType Container)) { $tempBase = $env:TEMP }
$root = Join-Path $tempBase ('dockerino-folders-ui-smoke-' + [guid]::NewGuid().ToString('N'))
$store = Join-Path $root 'store'
$output = Join-Path $root 'build'
$app = $null
$oldPipeName = $env:DOCKERINO_PIPE_NAME
$env:DOCKERINO_PIPE_NAME = 'Dockerino.FoldersUiSmoke.' + [guid]::NewGuid().ToString('N')
$desktop = [System.Windows.Automation.AutomationElement]::RootElement

function Wait-For([scriptblock]$condition, [string]$description) {
    $end = [DateTime]::UtcNow.AddSeconds(20)
    do {
        $result = & $condition
        if ($result) { return $result }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $end)
    throw "Timed out waiting for $description"
}
function Find-Property($parent, $property, $value) {
    if (-not $parent) { return $null }
    $condition = [System.Windows.Automation.PropertyCondition]::new($property, $value)
    return $parent.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}
function Find-Name($parent, [string]$name) {
    Find-Property $parent ([System.Windows.Automation.AutomationElement]::NameProperty) $name
}
function Find-Id($parent, [string]$id) {
    Find-Property $parent ([System.Windows.Automation.AutomationElement]::AutomationIdProperty) $id
}
function Window-ForProcess([string]$name) {
    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id)
    $windows = $desktop.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)
    foreach ($window in $windows) {
        if ($window.Current.Name -eq $name) { return $window }
        $nested = Find-Name $window $name
        if ($nested -and $nested.Current.ControlType -eq [System.Windows.Automation.ControlType]::Window) { return $nested }
    }
}
function Click($element) {
    $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}
function Drag-ToFolder($main, [string]$folderName) {
    $list = Find-Id $main 'ProjectsList'
    $handle = Wait-For { Find-Name $list 'Drag project to reorder' } 'project drag handle'
    $row = Wait-For { Folder-Row $main $folderName } 'destination folder'
    $from = $handle.Current.BoundingRectangle
    $to = $row.Current.BoundingRectangle
    $x1 = [int]($from.Left + $from.Width / 2)
    $y1 = [int]($from.Top + $from.Height / 2)
    $x2 = [int]($to.Left + $to.Width / 2)
    $y2 = [int]($to.Top + $to.Height / 2)
    [FolderSmokeMouse]::SetCursorPos($x1, $y1) | Out-Null
    [FolderSmokeMouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    try {
        for ($i = 1; $i -le 20; $i++) {
            [FolderSmokeMouse]::SetCursorPos([int]($x1 + ($x2 - $x1) * $i / 20), [int]($y1 + ($y2 - $y1) * $i / 20)) | Out-Null
            Start-Sleep -Milliseconds 20
        }
    } finally {
        [FolderSmokeMouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
    }
}
function Folder-Row($main, [string]$name) {
    $list = Find-Id $main 'ProjectsList'
    $element = Find-Name $list $name
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    while ($element -and $element.Current.ControlType -ne [System.Windows.Automation.ControlType]::ListItem) {
        $element = $walker.GetParent($element)
    }
    return $element
}
function Start-TestApp {
    $script:app = Start-Process -FilePath $exe -ArgumentList @('--project-storage', "`"$store`"") -PassThru
    return (Wait-For { Window-ForProcess 'dockerino-lamborgino' } 'dashboard')
}
function Stop-TestApp {
    if ($null -eq $app) { return }
    $app.Refresh()
    if (-not $app.HasExited) {
        $app.CloseMainWindow() | Out-Null
        if (-not $app.WaitForExit(5000)) { $app.Kill(); $app.WaitForExit() }
    }
    $script:app = $null
}
function Folder-Option($main, [string]$folderName, [string]$option) {
    $row = Wait-For { Folder-Row $main $folderName } "folder row $folderName"
    Click (Wait-For { Find-Name $row 'Folder options' } 'folder options button')
    # WPF context menus may be separate popup windows, so search the desktop,
    # but restrict the result to this application's process.
    $item = Wait-For {
        $condition = [System.Windows.Automation.AndCondition]::new(
            [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::NameProperty, $option),
            [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id))
        $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    } "folder menu item $option"
    Click $item
}
function Set-FolderName([string]$title, [string]$name) {
    $dialog = Wait-For { Window-ForProcess $title } "$title dialog"
    $field = Wait-For { Find-Id $dialog 'NameBox' } 'folder name field'
    $field.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($name)
    Click (Wait-For { Find-Name $dialog 'OK' } 'folder dialog OK')
}

try {
    New-Item -ItemType Directory -Path $store, $output | Out-Null
    $projectDir = Join-Path $root 'project'
    New-Item -ItemType Directory -Path $projectDir | Out-Null
    $projectId = [guid]::NewGuid().ToString()
    $projectFile = Join-Path $store "$projectId.json"
    $seed = @{ id = $projectId; name = 'Folder smoke project'; directory = $projectDir; repositories = @(); actions = @() } | ConvertTo-Json -Depth 8
    [IO.File]::WriteAllText($projectFile, $seed, [Text.UTF8Encoding]::new($false))
    $csproj = Join-Path $PSScriptRoot '..\..\src\DockerinoLamborgino.App\DockerinoLamborgino.App.csproj'
    & dotnet build $csproj --nologo "-p:OutputPath=$output\"
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    $exe = Join-Path $output 'DockerinoLamborgino.App.exe'

    $main = Start-TestApp
    Wait-For { Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project' } 'seed project' | Out-Null
    Click (Wait-For { Find-Name $main 'Create project folder' } 'create folder button')
    Set-FolderName 'Create folder' 'Smoke folder'
    Wait-For { Folder-Row $main 'Smoke folder' } 'created folder' | Out-Null
    Folder-Option $main 'Smoke folder' 'Rename folder'
    Set-FolderName 'Rename folder' 'Renamed folder'
    Wait-For { Folder-Row $main 'Renamed folder' } 'renamed folder' | Out-Null
    Drag-ToFolder $main 'Renamed folder'
    Wait-For { if (-not (Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project')) { $true } } 'project moved into closed folder' | Out-Null
    Stop-TestApp

    $layoutPath = Join-Path $store '.projects.layout'
    $layout = Get-Content -LiteralPath $layoutPath -Raw | ConvertFrom-Json
    $folder = @($layout | Where-Object { $_.Kind -eq 'folder' -and $_.Name -eq 'Renamed folder' })
    if ($folder.Count -ne 1) { throw 'Renamed folder was not persisted exactly once.' }
    if (@($folder[0].Projects) -notcontains $projectId -or $folder[0].Expanded) { throw 'Drag did not persist membership in the closed folder.' }
    $folder[0].Expanded = $true
    [IO.File]::WriteAllText($layoutPath, (ConvertTo-Json -InputObject @($layout) -Depth 8), [Text.UTF8Encoding]::new($false))

    $main = Start-TestApp
    Wait-For { Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project' } 'expanded folder project' | Out-Null
    $row = Wait-For { Folder-Row $main 'Renamed folder' } 'persisted folder'
    Click (Wait-For { Find-Name $row 'Expand or collapse folder' } 'folder collapse button')
    Wait-For { if (-not (Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project')) { $true } } 'project hidden by collapse' | Out-Null
    Stop-TestApp
    $main = Start-TestApp
    $row = Wait-For { Folder-Row $main 'Renamed folder' } 'folder after restart'
    if (Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project') { throw 'Collapsed state did not survive restart.' }
    Click (Wait-For { Find-Name $row 'Expand or collapse folder' } 'folder expand button')
    Wait-For { Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project' } 'project after expansion' | Out-Null
    Folder-Option $main 'Renamed folder' 'Delete folder'
    $confirm = Wait-For { Window-ForProcess 'Delete folder' } 'delete confirmation'
    Click (Wait-For { Find-Name $confirm 'Yes' } 'confirm deletion')
    Wait-For { if (-not (Folder-Row $main 'Renamed folder')) { $true } } 'folder deletion' | Out-Null
    Wait-For { Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project' } 'project retained after folder deletion' | Out-Null
    if (-not (Test-Path -LiteralPath $projectFile -PathType Leaf)) { throw 'Deleting the folder removed the project configuration.' }
    Stop-TestApp
    $main = Start-TestApp
    Wait-For { Find-Name (Find-Id $main 'ProjectsList') 'Folder smoke project' } 'project after final restart' | Out-Null
    if (Folder-Row $main 'Renamed folder') { throw 'Deleted folder returned after restart.' }
    Write-Host 'PASS: folder create, rename, drag into closed folder, collapse, restart, expand, delete, and project retention.'
}
finally {
    Stop-TestApp
    $env:DOCKERINO_PIPE_NAME = $oldPipeName
    # Retain this uniquely named fixture for inspection; no user data is removed.
    Write-Host "Isolated smoke files: $root"
}

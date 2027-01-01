# Run using Windows PowerShell -STA after Build.ps1. No live window or writes to Adobe.
param(
    [Parameter(Mandatory=$true,ParameterSetName='Installed')][string]$Original,
    [Parameter(ParameterSetName='Installed')][string]$Pack,
    [Parameter(Mandatory=$true,ParameterSetName='Preview')][switch]$PreviewOnly
)
$ErrorActionPreference = 'Stop'
function Require($ok) { if (!$ok) { throw "Desktop test failed at $((Get-PSCallStack)[1].ScriptLineNumber)" } }
function Click($item) { $item.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)) }
Add-Type -AssemblyName PresentationFramework
$exe = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\Splashcut.exe')).FullName
$assembly = [Reflection.Assembly]::LoadFrom($exe)
Require ($assembly.GetManifestResourceNames().Count -eq 23)
$gui = [Splashcut.Desktop]::new()
$window = $gui.Window
$catalog = [Splashcut.Installer]::Catalog()
if ($PreviewOnly) {
    # Only the version picker reads this stand-in. Never pass it to the installer.
    $source = (Get-Process -Id $PID).Path
} else {
    $source = (Get-Item -LiteralPath $Original).FullName
    $hash = (Get-FileHash -LiteralPath $source).Hash
}
$gui.Populate($catalog.Themes, [string[]]@())
$apply = $window.FindName('Apply')
Require (!$apply.IsEnabled)
# Two choices must never silently select a target.
$gui.Populate($catalog.Themes, [string[]]@($source,$exe))
$versions = $window.FindName('Versions')
Require ($versions.Items.Count -eq 2 -and $versions.SelectedIndex -eq -1 -and !$apply.IsEnabled)
$versions.SelectedIndex = 0
Require $apply.IsEnabled
$rail = $window.FindName('Rail')
Require ($rail.Children.Count -eq 7)
foreach ($item in $rail.Children) {
    Click $item
    Require ($window.FindName('Title').Text -eq $catalog.Themes[$item.Tag])
    Require ($window.FindName('Art').Source.PixelWidth -eq 1532)
}
Click $window.FindName('Next')
Require ($window.FindName('Title').Text -eq $catalog.Themes['wall'])
Click $window.FindName('Previous')
Require ($window.FindName('Title').Text -eq $catalog.Themes['goldfish'])
foreach ($item in $window.FindName('Swatches').Children) { Click $item }
$window.FindName('ShowText').IsChecked = $false
Require ($window.FindName('Overlay').Visibility -eq 'Hidden')
$field = $window.FindName('Credit')
foreach ($invalid in @('  ','bad$','bad=',('x'*33),([string][char]0x00E9 * 17))) {
    $field.Text = $invalid
    Require (!$apply.IsEnabled -and !$window.FindName('Check').IsEnabled)
}
$field.Text = 'Studio Test'
Require ($apply.IsEnabled -and $window.FindName('Byline').Text -eq 'Artwork by Studio Test')
$view = $window.Content
$view.Measure([Windows.Size]::new(1134,681))
$view.Arrange([Windows.Rect]::new(0,0,1134,681))
$view.UpdateLayout()
Require ($window.FindName('ContentScroll').ScrollableHeight -eq 0 -and $rail.ActualHeight -gt 100)
Click $apply
Require ($window.FindName('Review').Visibility -eq 'Visible')
Require ($window.FindName('ReviewPath').Text -eq $source -and !$window.FindName('ContentScroll').IsEnabled)
Click $window.FindName('Cancel')
Require ($window.FindName('Review').Visibility -eq 'Collapsed' -and $apply.IsEnabled)
if ($PreviewOnly) {
    'After Effects preview, selection, credit and review passed. Adobe library checks skipped.'
    return
}
[Splashcut.Installer]::Execute($source,'august',$field.Text,[Splashcut.Installer]::Pictures('august'),$true)
if ($Pack) {
    $images = [Splashcut.Installer]::ReadPack((Get-Item -LiteralPath $Pack).FullName)
    [Splashcut.Installer]::Execute($source,'custom',$field.Text,$images,$true)
}
Require ((Get-FileHash -LiteralPath $source).Hash -eq $hash)
'Desktop preview, selection, credit, layout and compatibility checks passed.'

param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
$source = Join-Path (Split-Path -Parent $PSScriptRoot) 'third_party\WPods\src'
$target = [IO.Path]::GetFullPath($Output)
[IO.Directory]::CreateDirectory($target) | Out-Null
foreach ($file in Get-ChildItem -LiteralPath $source -Filter '*.cs' -File -Recurse) {
    $relative = $file.FullName.Substring($source.Length + 1)
    if ($relative -in @('Program.cs', 'Ui\WebPane.cs')) { continue }
    $text = [IO.File]::ReadAllText($file.FullName)
    if ($relative -in @('Ui\MainWindow.cs', 'Ui\PopupWindow.cs')) {
        if (!$text.Contains(': Form')) { throw "Unexpected upstream window base: $relative" }
        $text = $text.Replace(': Form', ': HeadlessForm')
    }
    if ($relative -eq 'Ui\TrayApp.cs') {
        if (!$text.Contains('_tray.Visible = true;')) { throw 'Unexpected upstream tray initialization.' }
        $text = $text.Replace('_tray.Visible = true;', '_tray.Visible = false;')
        $text = $text.Replace('_tray.ShowBalloonTip(10_000, "", text, ToolTipIcon.None);', 'BridgeOutput.Notify(text);')
    }
    if ($relative -eq 'Ui\TrayApp.Hotkeys.cs') {
        $pattern = '(?s)    private void ToggleMainFromHotkey\(\).*?(?=    private void TrackModes)'
        if (![regex]::IsMatch($text, $pattern)) { throw 'Unexpected upstream hotkey handler.' }
        $replacement = '    private void ToggleMainFromHotkey() => BridgeOutput.Write("host", "{\"type\":\"show\"}");' + [Environment]::NewLine + [Environment]::NewLine
        $text = [regex]::Replace($text, $pattern, $replacement)
    }
    if ($relative -like 'Audio\*') {
        $text = $text.Replace('AppContext.BaseDirectory', 'WPods.EngineAssets.Directory')
    }
    $destination = Join-Path $target $relative
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
    if (![IO.File]::Exists($destination) -or [IO.File]::ReadAllText($destination) -cne $text) {
        [IO.File]::WriteAllText($destination, $text, [Text.UTF8Encoding]::new($false))
    }
}

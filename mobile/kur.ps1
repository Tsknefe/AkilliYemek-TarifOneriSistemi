$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
flutter create --org com.porsiyon --project-name porsiyon --platforms=android,ios .
if (Test-Path test/widget_test.dart) { Remove-Item test/widget_test.dart }
$manifest = Join-Path $PSScriptRoot "android/app/src/main/AndroidManifest.xml"
$xml = [IO.File]::ReadAllText($manifest)
if ($xml -notmatch "android.permission.INTERNET") {
    $xml = ([regex]"(<manifest[^>]*>)").Replace($xml, "`$1`n    <uses-permission android:name=`"android.permission.INTERNET`"/>", 1)
}
$xml = $xml -replace 'android:label="[^"]*"', 'android:label="Porsiyon"'
[IO.File]::WriteAllText($manifest, $xml)
flutter pub get
Write-Host "Hazir. Calistirmak icin: flutter run"

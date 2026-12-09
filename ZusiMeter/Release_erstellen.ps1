# Release_erstellen.ps1 - Version: 8.1.2 (2026-12-09) - Release-Note: beliebige Ueberschriften in History.cs, -AbVersion, -NurReleasenote
# Release_erstellen.ps1 - Version: 8.1.1 (2026-12-09) - ZusiMeter-Release bauen, verkleinern, als ZIP und za7 in den
#                                                       Download-Ordner legen (nach dem Vorbild von ZusiStart 8.8.5-osm.95)
#
# Ablauf:
#   1. (optional) Release-Build mit dem MSBuild von Visual Studio (sonst 'dotnet build'), baut ZusiMeterLib mit
#   2. Ausgabeordner bin\Release\net8.0-windows10.0.17763.0 in einen Arbeitsordner (%TEMP%) kopieren
#   3. Im Arbeitsordner Unnoetiges entfernen (der bin-Ordner selbst bleibt unveraendert)
#   4. ZIP ZusiMeter_<Version>.zip erzeugen (Version aus AssemblyInfo.cs) und in den Download-Ordner legen
#   5. Release-Note ZusiMeter_<Version>_Releasenote.txt (BBCode fuers Forum) aus dem Abschnitt der Version in
#      History.cs erzeugen und daneben legen - vor dem Posten bei Bedarf kuerzen
#   6. Zusi-Installationsdatei ZusiMeter_inst_<Version>.za7 fuer die Zusi-Dateiverwaltung erzeugen:
#      Programmdateien nach <Za7Ordner>\inst\_Tools\ZusiMeter kopieren (vorher leeren) und den ganzen Rahmen
#      (inst, owndata ...) mit 7-Zip packen: 7z-Format, LZMA, solid, ohne Exe-Filter. Die za7 landet ebenfalls im
#      Download-Ordner.
#
# Unterschiede zu ZusiStart:
#   - Version steht in AssemblyInfo.cs ([assembly: AssemblyVersion("8.1.1")]), nicht in Properties\BuildVersion.cs
#   - Aenderungen stehen in History.cs als Kommentare ("// 8.1.1 - 09.12.2026"), aelteste Version oben
#   - AnyCPU-Build ohne Laufzeit-Kennung: Ausgabe in bin\Release\net8.0-windows10.0.17763.0, runtimes\ enthaelt alle
#     Plattformen - behalten werden nur die in -Plattformen genannten
#   - Daten (GaugePool.xml, zusimeter.xsd, Beispiellayouts, Hilfe-PDF) kommen aus ZusiMeterLib und liegen im
#     Unterordner ZusiMeter\ der Ausgabe
#
# Aufruf (oder per Doppelklick auf Release_erstellen.bat):
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1                 # bauen + packen
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -OhneBuild      # nur vorhandenen Release-Ordner packen
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -Probelauf      # nur anzeigen, was entfernt wuerde, keine ZIP
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -Version 8.1.2  # anderer Versionsname in der ZIP
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -OhneZa7        # ohne za7-Datei
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -AbVersion 8.1.1   # Release-Note mit allen Versionen ab 8.1.1
#   powershell -ExecutionPolicy Bypass -File Release_erstellen.ps1 -NurReleasenote    # nur die Release-Note (mit -Probelauf nach %TEMP%)

param(
  [string]$ProjektOrdner  = $PSScriptRoot,
  [string]$DownloadOrdner = 'D:\Development\ZUSI-Tools\_webseite\zusi-tools.hlinke.de\downloads',
  [string]$Version        = '',
  [string]$Zielrahmen     = 'net8.0-windows10.0.17763.0',                    # Unterordner von bin\Release
  [string[]]$Sprachen     = @('de', 'en', 'fr'),   # Sprachordner (Satelliten-Ressourcen), die erhalten bleiben
  [string[]]$Plattformen  = @('win', 'win-x64'),   # Unterordner von runtimes\, die erhalten bleiben
  [string]$ReleaseArt     = 'Beta-Version',                                  # Text in der Release-Note, z.B. 'Version'
  [string]$DownloadUrl    = 'https://zusi-tools.de/downloads',
  [string]$Signatur       = 'Harold',
  [string]$Za7Ordner      = 'D:\Development\ZUSI-Tools\_releases\ZusiMeter_inst\ZusiMeter_inst',  # Rahmen der za7
  [string]$SiebenZip      = '',                                              # Pfad zu 7z.exe (leer = suchen)
  [string]$AbVersion      = '',                                              # 8.1.2 Release-Note mit allen Abschnitten ab dieser Version
  [switch]$NurReleasenote,                                                   # 8.1.2 nur die Release-Note erzeugen
  [switch]$OhneZa7,
  [switch]$OhneBuild,
  [switch]$Probelauf,
  [switch]$Ueberschreiben
)

$ErrorActionPreference = 'Stop'
$Programm = 'ZusiMeter'

function Groesse([long]$bytes) { '{0:N1} MB' -f ($bytes / 1MB) }
function OrdnerGroesse([string]$pfad) {
  $s = (Get-ChildItem -LiteralPath $pfad -Recurse -File -Force | Measure-Object -Property Length -Sum).Sum
  if ($null -eq $s) { 0 } else { [long]$s }
}

# 7z.exe suchen (Parameter, PATH, Programmordner)
function Finde7z([string]$vorgabe) {
  if ($vorgabe -ne '') {
    if (Test-Path -LiteralPath $vorgabe) { return $vorgabe }
    throw "7z.exe nicht gefunden: $vorgabe"
  }
  $cmd = Get-Command 7z.exe -ErrorAction SilentlyContinue
  if ($cmd) { return $cmd.Source }
  foreach ($p in (Join-Path $env:ProgramFiles '7-Zip\7z.exe'), (Join-Path ${env:ProgramFiles(x86)} '7-Zip\7z.exe')) {
    if (Test-Path -LiteralPath $p) { return $p }
  }
  throw '7z.exe nicht gefunden - 7-Zip installieren oder mit -SiebenZip "<Pfad zu 7z.exe>" aufrufen (oder -OhneZa7)'
}

# za7-Rahmen pruefen (auch im Probelauf)
function PruefeZa7Rahmen([string]$rahmen) {
  if (-not (Test-Path -LiteralPath $rahmen)) { throw "za7-Rahmen nicht gefunden: $rahmen" }
  foreach ($pflicht in 'owndata\temp\scriptnachinst.script.xml', 'owndata\temp\InstallInfo.htm') {
    if (-not (Test-Path -LiteralPath (Join-Path $rahmen $pflicht))) {
      Write-Host "Hinweis: $pflicht fehlt im za7-Rahmen" -ForegroundColor Yellow
    }
  }
  $script = Join-Path $rahmen 'owndata\temp\scriptnachinst.script.xml'
  if (Test-Path -LiteralPath $script) {
    try { [void]([xml](Get-Content -LiteralPath $script -Raw -Encoding UTF8)) }
    catch { Write-Host "Hinweis: $script ist kein gueltiges XML: $($_.Exception.Message)" -ForegroundColor Yellow }
  }
}

# Zusi-Installationsdatei (za7) aus dem Rahmen <Za7Ordner> und den Programmdateien erzeugen
function ErzeugeZa7([string]$programmOrdner, [string]$rahmen, [string]$version, [string]$zielOrdner) {
  PruefeZa7Rahmen $rahmen
  $siebenZ = Finde7z $SiebenZip

  # Programmdateien in den Rahmen kopieren (alter Stand wird vorher entfernt)
  $tools = Join-Path $rahmen "inst\_Tools\$Programm"
  if (Test-Path -LiteralPath $tools) { Remove-Item -LiteralPath $tools -Recurse -Force }
  New-Item -ItemType Directory -Path $tools -Force | Out-Null
  Copy-Item -Path (Join-Path $programmOrdner '*') -Destination $tools -Recurse -Force
  if (-not (Test-Path -LiteralPath (Join-Path $tools "$Programm.exe"))) { throw "$Programm.exe fehlt in $tools - keine za7 erzeugt" }

  $za7 = Join-Path $zielOrdner ("{0}_inst_{1}.za7" -f $Programm, ($version -replace '\.', '_'))
  if (Test-Path -LiteralPath $za7) {
    if (-not $Ueberschreiben) {
      $antwort = Read-Host "$za7 existiert bereits. Ueberschreiben? (j/n)"
      if ($antwort -ne 'j') { Write-Host 'za7 nicht erzeugt.'; return }
    }
    Remove-Item -LiteralPath $za7 -Force
  }

  # alles im Rahmen packen (inst, owndata, data ...), aber keine alten Archive
  $eintraege = @(Get-ChildItem -LiteralPath $rahmen -Force | Where-Object { $_.Extension -notin '.za7', '.7z', '.zip' } | ForEach-Object { $_.Name })
  Write-Host ("Packe za7 mit {0}: {1}" -f $siebenZ, ($eintraege -join ', ')) -ForegroundColor Cyan
  Push-Location -LiteralPath $rahmen
  try {
    # 7z-Format, LZMA (8 MB Woerterbuch), solid, Kopf komprimiert, ohne BCJ-Filter fuer exe/dll - wie bei ZusiStart
    & $siebenZ a -t7z '-m0=LZMA:d=8m' -mf=off -ms=on -mhc=on -bso0 -bsp1 $za7 @eintraege
    if ($LASTEXITCODE -ne 0) { throw "7-Zip fehlgeschlagen (Exitcode $LASTEXITCODE)" }
  }
  finally { Pop-Location }
  Write-Host ("Fertig: {0} ({1})" -f $za7, (Groesse (Get-Item -LiteralPath $za7).Length)) -ForegroundColor Green
}

# Release-Note aus History.cs
#   Die Eintraege stehen dort als Kommentare, aelteste Version oben:
#     // 8.1.2 - 09.12.2026
#     // Fehlerbehebung (ZusiMeterLib 8.0.9):
#     // - Punkt
#     //   Fortsetzung
#   Genommen wird der Abschnitt der angegebenen Version (sonst der neueste); mit -AbVersion alle Abschnitte von
#   AbVersion bis Version, jeweils mit eigener Kopfzeile (z.B. wenn die Vorversion nie veroeffentlicht wurde).
#   8.1.2: Jede nicht eingerueckte Zeile, die mit ":" endet und nicht mit "-" beginnt, ist eine Ueberschrift
#   (z.B. "Fehlerbehebung (ZusiMeterLib 8.0.9):", "Wieder wie in frueheren Versionen:"); "Neu:" -> "Neue Funktionen:",
#   "Hinweise:" -> "Wichtige Hinweise:". "- Punkt" -> [*]Punkt, eingerueckte "  - Punkt" -> Unterliste
function VersionsSchluessel([string]$v) {
  $teile = @(($v -replace '[^\d\.].*$', '').Split('.') | Where-Object { $_ -ne '' } | ForEach-Object { [int]$_ })
  while ($teile.Count -lt 4) { $teile += 0 }
  '{0:D5}.{1:D5}.{2:D5}.{3:D5}' -f $teile[0], $teile[1], $teile[2], $teile[3]
}

function ErzeugeReleasenote([string]$historyDatei, [string]$version, [string]$abVersion) {
  # nur Kommentarzeilen, ohne das fuehrende "//"
  $zeilen = @(Get-Content -LiteralPath $historyDatei -Encoding UTF8 | ForEach-Object {
    if ($_ -match '^\s*//\s?(.*)$') { $Matches[1] }
  })
  $kopf = '^\s*(\d+\.\d+\.\d+\S*)\s+-\s+(.*)$'

  # alle Versionsabschnitte einlesen
  $bloecke = New-Object System.Collections.Generic.List[object]
  $block = $null
  $aktuell = $null
  $letzter = $null
  foreach ($zeile in $zeilen) {
    $z = $zeile.TrimEnd()
    if ($z -match $kopf) {
      $block = [pscustomobject]@{ Version = $Matches[1]; Kopf = $z.Trim(); Abschnitte = [ordered]@{} }
      $bloecke.Add($block); $aktuell = 'Korrekturen und neue Funktionen'; $letzter = $null; continue
    }
    if (-not $block) { continue }
    if ($z -match '^\S' -and $z -notmatch '^-' -and $z -match ':\s*$') {      # Ueberschrift
      $name = $z.Trim().TrimEnd(':').Trim()
      if ($name -match '^(Neu|Neue Funktionen)$') { $name = 'Neue Funktionen' }
      elseif ($name -match '^Hinweise?$')        { $name = 'Wichtige Hinweise' }
      $aktuell = $name; $letzter = $null; continue
    }
    if ($z -match '^\s{2,}-\s+(.*)$' -and $letzter) { $letzter.Unter.Add($Matches[1]); continue }
    if ($z -match '^\s*-\s+(.*)$') {
      if (-not $block.Abschnitte.Contains($aktuell)) { $block.Abschnitte[$aktuell] = New-Object System.Collections.Generic.List[object] }
      $letzter = [pscustomobject]@{ Text = $Matches[1]; Unter = (New-Object System.Collections.Generic.List[string]) }
      $block.Abschnitte[$aktuell].Add($letzter); continue
    }
    if ($z.Trim() -ne '' -and $letzter) { $letzter.Text += ' ' + $z.Trim() }   # Fortsetzungszeile
  }
  if ($bloecke.Count -eq 0) { throw "Kein Versionsabschnitt in $historyDatei gefunden" }

  # Auswahl
  $bis = $bloecke | Where-Object { $_.Version -eq $version } | Select-Object -Last 1
  if (-not $bis) {
    $bis = $bloecke[$bloecke.Count - 1]
    Write-Host "Hinweis: kein Abschnitt fuer $version in History.cs - Release-Note aus Abschnitt $($bis.Version)" -ForegroundColor Yellow
  }
  $bisS = VersionsSchluessel $bis.Version
  if ($abVersion -ne '') {
    $abS = VersionsSchluessel $abVersion
    $auswahl = @($bloecke | Where-Object { $s = VersionsSchluessel $_.Version; $s -ge $abS -and $s -le $bisS })
  } else {
    $auswahl = @($bis)
  }
  [array]::Reverse($auswahl)                                                  # neueste zuerst

  $nl = "`r`n"
  $t = "Hallo Zusammen,$nl$nl" + "es gibt eine neue $ReleaseArt $Programm $version.$nl"
  foreach ($b in $auswahl) {
    $t += "$nl$($b.Kopf)$nl"
    foreach ($name in $b.Abschnitte.Keys) {
      $punkte = $b.Abschnitte[$name]
      if ($punkte.Count -eq 0) { continue }
      $t += "$nl$name`:$nl[list]"
      foreach ($p in $punkte) {
        $t += "[*]" + $p.Text
        if ($p.Unter.Count -gt 0) {
          $t += "$nl  [list]" + (($p.Unter | ForEach-Object { "[*]$_" }) -join "$nl  ") + "[/list]"
        }
        $t += $nl
      }
      $t += "[/list]$nl"
    }
  }
  $t += "$nl[url]$($DownloadUrl.TrimEnd('/'))/$($Programm)_$version.zip[/url]$nl$nl$Signatur$nl"
  return $t
}

$projektDatei = Join-Path $ProjektOrdner "$Programm.csproj"
$ausgabe      = Join-Path $ProjektOrdner "bin\Release\$Zielrahmen"
if (-not (Test-Path -LiteralPath $projektDatei)) { throw "$Programm.csproj nicht gefunden in $ProjektOrdner" }

# --- Version ---------------------------------------------------------------
if ($Version -eq '') {
  $ai = Join-Path $ProjektOrdner 'AssemblyInfo.cs'
  if (Test-Path -LiteralPath $ai) {
    # auskommentierte Zeilen ueberspringen
    $m = Select-String -LiteralPath $ai -Pattern '^\s*\[assembly:\s*AssemblyVersion\("([^"]+)"\)\]' | Select-Object -First 1
    if ($m) { $Version = $m.Matches[0].Groups[1].Value }
  }
  if ($Version -eq '') { throw 'Version nicht gefunden (AssemblyInfo.cs) - bitte -Version angeben' }
}
Write-Host "$Programm Version $Version" -ForegroundColor Cyan

# --- 8.1.2: nur Release-Note -----------------------------------------------
if ($NurReleasenote) {
  $rn = ErzeugeReleasenote (Join-Path $ProjektOrdner 'History.cs') $Version $AbVersion
  $zielRn = if ($Probelauf) { $env:TEMP } else { $DownloadOrdner }
  $rnDatei = Join-Path $zielRn "$($Programm)_$($Version)_Releasenote.txt"
  Set-Content -LiteralPath $rnDatei -Value $rn -Encoding UTF8 -NoNewline
  Write-Host "Release-Note: $rnDatei" -ForegroundColor Green
  return
}

# --- 1. Build --------------------------------------------------------------
if (-not $OhneBuild -and -not $Probelauf) {
  $msbuild = $null
  $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
  if (Test-Path -LiteralPath $vswhere) {
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
  }
  if ($msbuild) {
    Write-Host "Baue Release mit $msbuild ..." -ForegroundColor Cyan
    & $msbuild $projektDatei /restore /t:Rebuild /p:Configuration=Release /m /v:minimal /nologo
  } else {
    Write-Host 'MSBuild von Visual Studio nicht gefunden - baue mit dotnet build ...' -ForegroundColor Cyan
    & dotnet build $projektDatei -c Release --no-incremental -v minimal -nologo
  }
  if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen (Exitcode $LASTEXITCODE)" }
}

if (-not (Test-Path -LiteralPath (Join-Path $ausgabe "$Programm.exe"))) { throw "$Programm.exe nicht gefunden in $ausgabe" }
$exe = Get-Item -LiteralPath (Join-Path $ausgabe "$Programm.exe")
Write-Host ("Programmstand: {0} vom {1:dd.MM.yyyy HH:mm}" -f $exe.VersionInfo.FileVersion, $exe.LastWriteTime) -ForegroundColor Cyan
if ("$($exe.VersionInfo.FileVersion)" -notlike "$Version*") {
  Write-Host ("Achtung: {0}.exe im Release-Ordner hat Version {1}, nicht {2} - neu bauen (ohne -OhneBuild)" -f $Programm, $exe.VersionInfo.FileVersion, $Version) -ForegroundColor Yellow
}

# --- 2. Arbeitskopie -------------------------------------------------------
$arbeit = Join-Path $env:TEMP "$($Programm)_Release_$Version"
if (Test-Path -LiteralPath $arbeit) { Remove-Item -LiteralPath $arbeit -Recurse -Force }
New-Item -ItemType Directory -Path $arbeit | Out-Null
Copy-Item -Path (Join-Path $ausgabe '*') -Destination $arbeit -Recurse -Force
$vorher = OrdnerGroesse $arbeit

# --- 3. Aufraeumen ---------------------------------------------------------
$entfernt = New-Object System.Collections.Generic.List[object]
function Entferne($item, [string]$grund) {
  $len = if ($item.PSIsContainer) { OrdnerGroesse $item.FullName } else { $item.Length }
  $entfernt.Add([pscustomobject]@{ Datei = $item.FullName.Substring($arbeit.Length + 1); Groesse = $len; Grund = $grund })
  Remove-Item -LiteralPath $item.FullName -Recurse -Force
}

# a) Debug-Symbole
Get-ChildItem -LiteralPath $arbeit -Recurse -File -Filter *.pdb | ForEach-Object { Entferne $_ 'Debug-Symbole' }

# b) XML-Dokumentation der Bibliotheken: nur .xml, zu denen eine gleichnamige .dll existiert
#    (Datendateien wie ZusiMeter\GaugePool.xml bleiben)
Get-ChildItem -LiteralPath $arbeit -Recurse -File -Filter *.xml | Where-Object {
  Test-Path -LiteralPath ([IO.Path]::ChangeExtension($_.FullName, '.dll'))
} | ForEach-Object { Entferne $_ 'XML-Dokumentation' }

# c) Sprachordner fremder Sprachen (enthalten nur *.resources.dll)
Get-ChildItem -LiteralPath $arbeit -Directory | ForEach-Object {
  $name = $_.Name
  $istKultur = $false
  try { [void][Globalization.CultureInfo]::GetCultureInfo($name); $istKultur = ($name -cmatch '^[a-z]{2,3}(-[A-Za-z]{2,4})*$') } catch {}
  if ($istKultur) {
    $basis = $name.Split('-')[0].ToLower()
    $nurRessourcen = -not (Get-ChildItem -LiteralPath $_.FullName -Recurse -File | Where-Object { $_.Name -notlike '*.resources.dll' })
    if ($nurRessourcen -and ($Sprachen -notcontains $basis)) { Entferne $_ "Sprachressourcen ($name)" }
  }
}

# d) Laufzeitdateien anderer Plattformen (AnyCPU-Build bringt linux, osx, arm64 ... mit)
#    ZusiMeter.exe ist der 64-Bit-Starter und laeuft deshalb immer als x64-Prozess
$rt = Join-Path $arbeit 'runtimes'
if (Test-Path -LiteralPath $rt) {
  Get-ChildItem -LiteralPath $rt -Directory | Where-Object { $Plattformen -notcontains $_.Name } |
    ForEach-Object { Entferne $_ "andere Plattform ($($_.Name))" }
}

# e) Logs und Reste von Testlaeufen
#    (-Include wirkt zusammen mit -LiteralPath nicht als Filter, deshalb Where-Object)
Get-ChildItem -LiteralPath $arbeit -Recurse -File |
  Where-Object { $_.Name -like '*.log' -or $_.Name -like '*.log.*' -or $_.Name -like '*.tmp' -or $_.Name -like '*.bak' } |
  ForEach-Object { Entferne $_ 'Log/Temp' }

# f) Benutzerdaten von WebView2 (Ordner <exe>.WebView2 entsteht, wenn das Programm aus dem bin-Ordner gestartet wurde;
#    war versehentlich in ZusiMeter_inst_6.5.4.za7 enthalten)
Get-ChildItem -LiteralPath $arbeit -Recurse -Directory | Where-Object { $_.Name -like '*.WebView2' } |
  ForEach-Object { Entferne $_ 'WebView2-Benutzerdaten' }

$nachher = OrdnerGroesse $arbeit

# --- Bericht ---------------------------------------------------------------
Write-Host ''
Write-Host 'Entfernt:' -ForegroundColor Cyan
$entfernt | Group-Object Grund | ForEach-Object {
  '  {0,-35} {1,5} Dateien/Ordner  {2,10}' -f $_.Name, $_.Count, (Groesse (($_.Group | Measure-Object Groesse -Sum).Sum))
}
Write-Host ("Groesse vorher {0}, nachher {1}" -f (Groesse $vorher), (Groesse $nachher)) -ForegroundColor Cyan
Write-Host ''
Write-Host 'Die 15 groessten verbleibenden Dateien:' -ForegroundColor Cyan
Get-ChildItem -LiteralPath $arbeit -Recurse -File | Sort-Object Length -Descending | Select-Object -First 15 |
  ForEach-Object { '  {0,10}  {1}' -f (Groesse $_.Length), $_.FullName.Substring($arbeit.Length + 1) }

# Daten aus ZusiMeterLib (liegen im Unterordner ZusiMeter\)
Write-Host ''
$hilfe = @(Get-ChildItem -LiteralPath (Join-Path $arbeit "$Programm\help") -Filter *.pdf -File -ErrorAction SilentlyContinue)
if ($hilfe.Count -gt 0) { $hilfe | ForEach-Object { Write-Host ("Hilfe: {0} ({1})" -f $_.FullName.Substring($arbeit.Length + 1), (Groesse $_.Length)) -ForegroundColor Cyan } }
else { Write-Host "Hinweis: keine Hilfe-PDF in $Programm\help (kommt aus ZusiMeterLib\Daten\help)" -ForegroundColor Yellow }

# --- Release-Note ----------------------------------------------------------
$historyDatei = Join-Path $ProjektOrdner 'History.cs'
$releasenote = $null
if (Test-Path -LiteralPath $historyDatei) {
  try { $releasenote = ErzeugeReleasenote $historyDatei $Version $AbVersion }
  catch { Write-Host "Release-Note konnte nicht erzeugt werden: $($_.Exception.Message)" -ForegroundColor Yellow }
} else {
  Write-Host "History.cs nicht gefunden - keine Release-Note" -ForegroundColor Yellow
}

# Sicherheitspruefung - nie eine ZIP ohne Programm oder Daten erzeugen
$pflichtDateien = "$Programm.exe", "$Programm.dll", "$Programm.deps.json", "$Programm.runtimeconfig.json",
                  'ZusiMeterLib.dll', "$Programm\GaugePool.xml", "$Programm\zusimeter.xsd"
$fehlend = @($pflichtDateien | Where-Object { -not (Test-Path -LiteralPath (Join-Path $arbeit $_)) })

if ($Probelauf) {
  if ($fehlend.Count -gt 0) { Write-Host ("Fehlt nach dem Aufraeumen: {0}" -f ($fehlend -join ', ')) -ForegroundColor Red }
  if ($releasenote) {
    $rnDatei = Join-Path $env:TEMP "$($Programm)_$($Version)_Releasenote.txt"
    Set-Content -LiteralPath $rnDatei -Value $releasenote -Encoding UTF8 -NoNewline
    Write-Host ''
    Write-Host "Release-Note (Probelauf): $rnDatei" -ForegroundColor Yellow
  }
  if (-not $OhneZa7) {
    try {
      PruefeZa7Rahmen $Za7Ordner
      $siebenZ = Finde7z $SiebenZip
      Write-Host ("za7 (Probelauf): Rahmen {0}, 7-Zip {1} - wuerde {2}_inst_{3}.za7" -f $Za7Ordner, $siebenZ, $Programm, ($Version -replace '\.', '_')) -ForegroundColor Yellow
    }
    catch { Write-Host "za7 (Probelauf): $($_.Exception.Message)" -ForegroundColor Red }
  }
  Write-Host ''
  Write-Host "Probelauf - keine ZIP erzeugt. Arbeitskopie zum Ansehen: $arbeit" -ForegroundColor Yellow
  return
}

# --- 4. ZIP ----------------------------------------------------------------
if ($fehlend.Count -gt 0) { throw ("{0} fehlt nach dem Aufraeumen - keine ZIP erzeugt. Arbeitskopie: {1}" -f ($fehlend -join ', '), $arbeit) }
if (-not (Test-Path -LiteralPath $DownloadOrdner)) { throw "Download-Ordner nicht gefunden: $DownloadOrdner" }
$zip = Join-Path $DownloadOrdner "$($Programm)_$Version.zip"
if (Test-Path -LiteralPath $zip) {
  if (-not $Ueberschreiben) {
    $antwort = Read-Host "$zip existiert bereits. Ueberschreiben? (j/n)"
    if ($antwort -ne 'j') { Write-Host 'Abgebrochen.'; return }
  }
  Remove-Item -LiteralPath $zip -Force
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($arbeit, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)

Write-Host ''
Write-Host ("Fertig: {0} ({1})" -f $zip, (Groesse (Get-Item -LiteralPath $zip).Length)) -ForegroundColor Green

# --- 6. za7 fuer die Zusi-Dateiverwaltung ------------------------------------
if (-not $OhneZa7) {
  try { ErzeugeZa7 $arbeit $Za7Ordner $Version $DownloadOrdner }
  catch { Write-Host "za7 konnte nicht erzeugt werden: $($_.Exception.Message)" -ForegroundColor Red }
}
Remove-Item -LiteralPath $arbeit -Recurse -Force   # erst nach der za7

# --- 5. Release-Note neben die ZIP -----------------------------------------
if ($releasenote) {
  $rnDatei = Join-Path $DownloadOrdner "$($Programm)_$($Version)_Releasenote.txt"
  Set-Content -LiteralPath $rnDatei -Value $releasenote -Encoding UTF8 -NoNewline
  Write-Host "Release-Note: $rnDatei" -ForegroundColor Green
}

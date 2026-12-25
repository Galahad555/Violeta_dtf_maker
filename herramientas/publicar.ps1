# Publica la version de src/Version.cs en GitHub Releases, si todavia no existe. Lo corre GitHub Actions.
$ErrorActionPreference = 'Stop'
$v = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path dist/Violeta.exe)).Version
$n = if ($v.Build -gt 0) { "$($v.Major).$($v.Minor).$($v.Build)" } else { "$($v.Major).$($v.Minor)" }
$hay = gh release list --limit 200 --json tagName --jq '.[].tagName'
if ($LASTEXITCODE -ne 0) { throw 'No se pudieron leer las versiones publicadas' }
if ($hay -contains "v$n") { Write-Host "v$n ya estaba publicada"; "publicada=no" >> $env:GITHUB_OUTPUT; exit 0 }
$t = (Get-Content CAMBIOS.md -Raw -Encoding utf8) -replace "`r", ''
$m = [regex]::Match($t, "(?ms)^## $([regex]::Escape($n))\n(.*?)(?=^## |\z)")
if (-not $m.Success) { throw "Falta la seccion '## $n' en CAMBIOS.md" }
$es = [regex]::Matches($m.Groups[1].Value, '(?m)^- es: (.+)$') | ForEach-Object { $_.Groups[1].Value }
$en = [regex]::Matches($m.Groups[1].Value, '(?m)^- en: (.+)$') | ForEach-Object { $_.Groups[1].Value }
$sha = (Get-FileHash dist/Violeta.exe -Algorithm SHA256).Hash.ToLower()
New-Item -ItemType Directory -Force sale/Violeta | Out-Null
Copy-Item dist/Violeta.exe, LEEME.txt, README.txt sale/Violeta
Compress-Archive sale/Violeta sale/Violeta.zip -Force
Copy-Item dist/Violeta.exe sale/Violeta.exe
$l = @("version=$n", "sha256=$sha") + ($es | ForEach-Object { "es=$_" }) + ($en | ForEach-Object { "en=$_" })
[IO.File]::WriteAllText("$PWD/sale/version.txt", ($l -join "`n") + "`n")
$notas = (($es | ForEach-Object { "- $_" }) -join "`n") + "`n`n---`n`n" + (($en | ForEach-Object { "- $_" }) -join "`n") + "`n`n**Para instalar / To install:** Violeta.zip"
[IO.File]::WriteAllText("$PWD/sale/notas.md", $notas)
gh release create "v$n" sale/Violeta.zip sale/Violeta.exe sale/version.txt --target $env:GITHUB_SHA --title "Violeta $n" --notes-file sale/notas.md --latest
if ($LASTEXITCODE -ne 0) { throw 'No se pudo publicar' }
"publicada=si" >> $env:GITHUB_OUTPUT

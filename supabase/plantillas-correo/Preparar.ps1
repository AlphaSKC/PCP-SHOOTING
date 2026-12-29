# Validar las tres plantillas sin conexion. Solo -Copiar modifica el portapapeles.
[CmdletBinding()]
param(
    [ValidateSet('E01','E02','E03')]
    [string]$Copiar,
    [switch]$Asunto
)
$ErrorActionPreference = 'Stop'
if ($Asunto -and !$Copiar) { throw 'Indica -Copiar E01, E02 o E03 junto con -Asunto.' }

$archivos = [ordered]@{
    E01 = '01-confirmar-registro.html'
    E02 = '02-restablecer-contrasena.html'
    E03 = '03-cambiar-correo.html'
}
$plantillas = @{}
foreach ($id in $archivos.Keys) {
    $ruta = Join-Path $PSScriptRoot "../../docs/plantillas-correo/$($archivos[$id])"
    $fuente = [IO.File]::ReadAllText($ruta)
    $titulo = [regex]::Match($fuente, '(?m)^ +Asunto: (.+)$').Groups[1].Value.Trim()
    $inicio = $fuente.IndexOf('<!DOCTYPE html>', [StringComparison]::OrdinalIgnoreCase)
    if (!$titulo -or $inicio -lt 0) { throw "Falta asunto o HTML en $id." }
    $html = $fuente.Substring($inicio).Trim()
    $requeridos = @('{{ .SiteURL }}/logo-pcp-blanco.png', '{{ .Email }}', '{{ .ConfirmationURL }}')
    if ($id -eq 'E01') { $requeridos += '{{ .Data.nombre }}' }
    if ($id -eq 'E03') { $requeridos += '{{ .NewEmail }}' }
    foreach ($variable in $requeridos) {
        if (!$html.Contains($variable)) { throw "Falta $variable en $id." }
    }
    $enlaces = [regex]::Matches($html, 'href="([^"]+)"') | Where-Object { $_.Groups[1].Value -notlike 'mailto:*' }
    if (@($enlaces).Count -ne 2 -or @($enlaces | Where-Object { $_.Groups[1].Value -ne '{{ .ConfirmationURL }}' }).Count -gt 0) {
        throw "Comprueba el boton y el enlace alternativo de $id."
    }
    if ($html -match 'localhost|URL_DEL_LOGO|<script|\[\[') { throw "Contenido inesperado en $id." }
    $plantillas[$id] = @{ Html = $html; Titulo = $titulo }
    Write-Output "$id - $titulo"
}
if ($Copiar) {
    $valor = if ($Asunto) { $plantillas[$Copiar].Titulo } else { $plantillas[$Copiar].Html }
    Set-Clipboard -Value $valor
    Write-Output "Copiado $Copiar."
}

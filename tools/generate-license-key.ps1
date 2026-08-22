<#
    Genere une cle de licence BIMATIKA pour un client, a partir de son nom/email.
    Reproduit exactement l'algorithme de LicenseManager.ComputeKey (HMAC-SHA256).

    Usage :
        .\generate-license-key.ps1 -Name "jean.dupont@example.com"

    IMPORTANT : $Secret doit etre identique a LicenseSecret dans LicenseManager.cs.
    Si tu changes le secret dans le plugin, mets aussi a jour ce script.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Name
)

$Secret = "BIMATIKA-GROUPEBYROOM-2026-CHANGE-MOI"

$normalized = $Name.Trim().ToUpperInvariant()
$hmac = New-Object System.Security.Cryptography.HMACSHA256
$hmac.Key = [System.Text.Encoding]::UTF8.GetBytes($Secret)
$hash = $hmac.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($normalized))
$hex = ([BitConverter]::ToString($hash) -replace '-', '').Substring(0, 16).ToUpperInvariant()
$key = "{0}-{1}-{2}-{3}" -f $hex.Substring(0,4), $hex.Substring(4,4), $hex.Substring(8,4), $hex.Substring(12,4)

Write-Output "Nom/email  : $($Name.Trim())"
Write-Output "Cle a envoyer au client : $key"

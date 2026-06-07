param(
    [Parameter(Mandatory = $true)]
    [string]$PublishDirectory,

    [Parameter(Mandatory = $true)]
    [string]$PrivateKeyPemPath,

    [string]$OutputPath = "integrity-manifest.json"
)

$ErrorActionPreference = "Stop"
$resolvedPublish = Resolve-Path -LiteralPath $PublishDirectory
$resolvedKey = Resolve-Path -LiteralPath $PrivateKeyPemPath

$files = Get-ChildItem -LiteralPath $resolvedPublish -File |
    Where-Object { $_.Extension -in ".exe", ".dll" } |
    Sort-Object Name

$entries = foreach ($file in $files) {
    [ordered]@{
        name = $file.Name
        sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        length = $file.Length
    }
}

$payload = [ordered]@{
    generatedAtUtc = (Get-Date).ToUniversalTime().ToString("O")
    files = $entries
}

$payloadJson = $payload | ConvertTo-Json -Depth 5 -Compress

$ecdsa = [System.Security.Cryptography.ECDsa]::Create()
try {
    $pem = Get-Content -LiteralPath $resolvedKey -Raw
    $ecdsa.ImportFromPem($pem)
    $signature = $ecdsa.SignData([System.Text.Encoding]::UTF8.GetBytes($payloadJson), [System.Security.Cryptography.HashAlgorithmName]::SHA256)
    $manifest = [ordered]@{
        payload = $payload
        signatureAlgorithm = "ECDSA-P256-SHA256"
        signature = [Convert]::ToBase64String($signature)
    }

    $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
}
finally {
    $ecdsa.Dispose()
}

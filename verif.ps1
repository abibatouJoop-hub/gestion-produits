$kc  = "http://localhost:8080/realms/gestion/protocol/openid-connect/token"
$api = "https://localhost:7143"
function Check($label, $cond) { if ($cond) { Write-Host "[OK]    $label" -ForegroundColor Green } else { Write-Host "[ECHEC] $label" -ForegroundColor Red } }
function Token($u, $p) {
  (Invoke-RestMethod -Method Post -Uri $kc -Body @{ grant_type="password"; client_id="gestion-cli"; username=$u; password=$p }).access_token
}
function Call($method, $path, $token, $body) {
  $h = @{}; if ($token) { $h["Authorization"] = "Bearer $token" }
  try {
    $r = Invoke-WebRequest -UseBasicParsing -Method $method -Uri "$api$path" -Headers $h -ContentType "application/json" -Body $body
    return @{ Code = [int]$r.StatusCode; Content = $r.Content; Headers = $r.Headers }
  } catch {
    if ($_.Exception.Response) { return @{ Code = [int]$_.Exception.Response.StatusCode } }
    return @{ Code = 0 }
  }
}

Write-Host "`n=== KEYCLOAK ===" -ForegroundColor Cyan
$aby = Token "aby" "aby123"; $lala = Token "lala" "lala123"
Check "Jeton obtenu pour aby (admin)"  ([bool]$aby)
Check "Jeton obtenu pour lala (user)"  ([bool]$lala)
Check "Sans jeton -> 401"                    ((Call GET "/api/produits" $null $null).Code -eq 401)
Check "lala lit les produits -> 200"         ((Call GET "/api/produits" $lala $null).Code -eq 200)
Check "lala supprime -> 403"                 ((Call DELETE "/api/produits/1" $lala $null).Code -eq 403)
Check "lala consulte l'audit -> 403"         ((Call GET "/api/audits" $lala $null).Code -eq 403)
Check "aby consulte l'audit -> 200"          ((Call GET "/api/audits" $aby $null).Code -eq 200)

Write-Host "`n=== KAFKA ===" -ForegroundColor Cyan
$body = '{"nom":"Test verif","prix":10,"quantite":1}'
$r = Call POST "/api/produits" $aby $body
Check "Produit cree -> 201" ($r.Code -eq 201)
$cid = [string]$r.Headers["X-Correlation-Id"]
Start-Sleep -Seconds 5
$audit = Call GET "/api/audits" $aby $null
Check "Evenement retrouve dans l'audit (CorrelationId $cid)" ($cid -and $audit.Content -like "*$cid*")

Write-Host "`n=== SERILOG ===" -ForegroundColor Cyan
$logs = Get-ChildItem "GestionProduits.Api\logs\app-*.log" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
Check "Fichier de logs present" ([bool]$logs)
Check "CorrelationId present dans le fichier" ($logs -and $cid -and (Select-String -Path $logs.FullName -Pattern $cid -Quiet))
try { $s = Invoke-WebRequest -UseBasicParsing "http://localhost:5341/api" -TimeoutSec 5; Check "Seq accessible" ($s.StatusCode -eq 200) } catch { Check "Seq accessible" $false }
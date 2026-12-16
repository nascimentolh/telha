# Testa com os terminais (Windows Terminal) que já estão abertos e devolve cada um ao lugar.
# Só manda atalhos com Super, que o Telha intercepta: nada é digitado nos terminais. Nunca usa Super+W.
param([string]$Shots)
$ErrorActionPreference = 'Stop'
$exe = "$PSScriptRoot\..\bin\Release\telha.exe"
$script:Alvo = '\|CASCADIA_HOSTING_WINDOW_CLASS$'
. $PSScriptRoot\lib.ps1
function Raw($h) { $r = New-Object U+R; [void][U]::GetWindowRect($h, [ref]$r); "$($r.L),$($r.T),$($r.Rt),$($r.B)" }
WaitIdle
$terms = [U]::ByClass('CASCADIA_HOSTING_WINDOW_CLASS') | Where-Object { !(Cloak $_) }
"$(@($terms).Count) terminais abertos"
$before = @{}; foreach ($h in $terms) { $before[$h] = Raw $h }
$front = [U]::GetForegroundWindow()
$env:TELHA_SO = 'CASCADIA_HOSTING_WINDOW_CLASS'
$telha = Start-Process $exe -PassThru
function Key($k) { if ($telha.HasExited) { throw 'telha caiu' }; Press $k }
try {
  Start-Sleep 3
  $W = [U]::GetSystemMetrics(0); $alto = [U]::GetSystemMetrics(1)
  $f = foreach ($h in $terms) { Frame $h }
  $f | ForEach-Object { "  $($_.L),$($_.T) ate $($_.Rt),$($_.B)" }
  $overlap = 0
  for ($i = 0; $i -lt $f.Count; $i++) { for ($j = $i + 1; $j -lt $f.Count; $j++) {
    if ($f[$i].L -lt $f[$j].Rt -and $f[$j].L -lt $f[$i].Rt -and $f[$i].T -lt $f[$j].B -and $f[$j].T -lt $f[$i].B) { $overlap++ } } }
  Check 'nenhum terminal em cima do outro' ($overlap -eq 0)
  Check 'todos dentro da tela' (@($f | Where-Object { $_.L -lt 0 -or $_.T -lt 26 -or $_.Rt -gt $W -or $_.B -gt [U]::Work().B }).Count -eq 0)
  $fundo = [U]::FindWindowW([NullString]::Value, 'Telha Wallpaper')
  Check 'fundo atras de todos' (@($terms | Where-Object { !([U]::Above($_, $fundo)) }).Count -eq 0)
  Shot 'terminais'
  if ([U]::FrontClass() -ne 'CASCADIA_HOSTING_WINDOW_CLASS') {
    # com o foco fora dos terminais, Super+seta foca o primeiro; a seta é interceptada, o app em foco não a recebe
    $alvo = $script:Alvo; $script:Alvo = '.'; Key 'Super+Left'; $script:Alvo = $alvo
    Check 'Super+seta traz o foco para um terminal' ([U]::FrontClass() -eq 'CASCADIA_HOSTING_WINDOW_CLASS')
  }
  $h = [U]::GetForegroundWindow()
  Key 'Super+Shift+2'
  Check 'terminal vai sozinho ao workspace 2' (!(Cloak $h) -and @($terms | Where-Object { $_ -ne $h -and !(Cloak $_) }).Count -eq 0)
  Check 'ocupa a tela toda' ((Frame $h).L -eq 10 -and (Frame $h).Rt -eq $W - 10)
  Key 'Super+F'; Shot 'terminal-cheia'; $r = Frame $h; Check "tela cheia ($($r.L),$($r.T) ate $($r.Rt),$($r.B), foco $([U]::FrontClass()))" ((Frame $h).T -le 0 -and (Frame $h).B -ge $alto); Key 'Super+F'
  Key 'Super+1'
  Check 'volta ao workspace 1 com os outros' ((Cloak $h) -and @($terms | Where-Object { $_ -ne $h -and (Cloak $_) }).Count -eq 0)
  Key 'Super+Right'; Key 'Super+Left'
  Check 'foco continua num terminal' ([U]::FrontClass() -eq 'CASCADIA_HOSTING_WINDOW_CLASS')
} catch { "ERRO $_"; $script:fail++ } finally {
  [void][U]::PostMessageW([U]::FindWindowW([NullString]::Value, 'Telha Bar'), 0x10, 0, 0)
  if (!$telha.WaitForExit(5000)) { $telha.Kill(); $telha.WaitForExit(); 'telha nao fechou limpo'; $script:fail++ }
  Start-Process $exe '--restaurar' -Wait
  Start-Sleep 1
  foreach ($h in $terms) { Check "terminal $h vivo, visivel e no lugar ($($before[$h]) -> $(Raw $h))" ([U]::IsWindow($h) -and !(Cloak $h) -and (Raw $h) -eq $before[$h]) }
  [U]::mouse_event(1, 0, 0, 0, 0)   # sem input recente o Windows recusa a troca de foco
  [void][U]::SetForegroundWindow($front)
}
"$script:fail falha(s)"; exit $script:fail

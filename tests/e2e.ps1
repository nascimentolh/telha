# Teste de ponta a ponta no desktop real, isolado: o Telha só enxerga janelas "telha-teste*".
# Espera o PC ficar 15s parado, dura ~30s e usa o teclado; aborta se o foco sair das janelas de teste.  pwsh tests/e2e.ps1 [-Shots pasta]
param([string]$Shots)
$ErrorActionPreference = 'Stop'
$exe = "$PSScriptRoot\..\bin\Release\telha.exe"
$script:Alvo = '^(telha-teste|Telha Menu)'
. $PSScriptRoot\lib.ps1
function Win($n) { [U]::FindWindowW([NullString]::Value, "telha-teste $n") }
function Rect($n) { Frame (Win $n) }
function Cloaked($n) { Cloak (Win $n) }
$procs = @()
function Spawn($n, $setup = '') {
  $code = "Add-Type -A System.Windows.Forms; `$f=[Windows.Forms.Form]@{Text='telha-teste $n';Width=500;Height=400;BackColor='#16161e'}; `$f.Controls.Add([Windows.Forms.Label]@{Text='janela $n';ForeColor='#c0caf5';Font='Consolas,28';Dock='Fill';TextAlign='MiddleCenter'}); $setup; [Windows.Forms.Application]::Run(`$f)"
  $i = [Diagnostics.ProcessStartInfo]::new('powershell', "-NoProfile -EncodedCommand " + [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code)))
  $i.UseShellExecute = $false; $i.CreateNoWindow = $true   # sem SW_HIDE, que esconderia a janela também
  $script:procs += [Diagnostics.Process]::Start($i)
  for ($i = 0; $i -lt 60 -and (Win $n) -eq 0; $i++) { Start-Sleep -Milliseconds 100 }
  if ((Win $n) -eq 0) { throw "janela $n nao abriu" }
  Start-Sleep -Milliseconds 800
}
WaitIdle
$env:TELHA_SO = 'telha-teste'
$telha = Start-Process $exe -PassThru
try {
  Start-Sleep 2
  Spawn 1; Spawn 2; Spawn 3
  $W = [U]::GetSystemMetrics(0); $H = [U]::GetSystemMetrics(1)
  $work = [U]::Work()   # a barra do Windows está visível no teste: ninguém pode passar dela
  $a = Rect 1; $b = Rect 2; $c = Rect 3
  "  1=$($a.L),$($a.T),$($a.Rt),$($a.B)  2=$($b.L),$($b.T),$($b.Rt),$($b.B)  3=$($c.L),$($c.T),$($c.Rt),$($c.B)"
  Check 'margem externa de 10px' ($a.L -eq 10 -and $a.B -eq $work.B - 10 -and $c.Rt -eq $W - 10)
  Check 'gap de 10px entre janelas' ($b.L - $a.Rt -eq 10 -or $c.L - $a.Rt -eq 10)
  Check 'janela nova recebe foco' ([U]::GetForegroundWindow() -eq (Win 3))
  Shot 'tiling'
  Check 'janela sem foco fica transparente, a em foco nao' ((Layered (Win 1)) -and -not (Layered (Win 3)))
  $ring = [U]::FindWindowW([NullString]::Value, 'Telha Ring'); $rr = New-Object U+R; [void][U]::GetWindowRect($ring, [ref]$rr)
  Check 'anel em volta da janela em foco' ([U]::IsWindowVisible($ring) -and $rr.L -eq $c.L - 1 -and $rr.B -eq $c.B + 1)
  Drag ($a.Rt - 100) 500 ($a.Rt - 300) 500 8
  Check 'Super+arrastar direito redimensiona' ([math]::Abs((Rect 1).Rt - ($a.Rt - 200)) -le 3 -and [math]::Abs((Rect 2).L - ($b.L - 200)) -le 3)
  Drag ($a.Rt - 300) 500 ($a.Rt - 100) 500 8
  Drag 300 400 2200 500
  Check 'Super+arrastar troca de lugar' ((Rect 1).L -gt 1900 -and (Rect 3).L -eq 10)
  Drag 2200 500 300 400
  Check 'e volta' ((Rect 1).L -eq 10)
  Press 'Super+Alt+Right'
  Check 'juntar em abas' (@(1,2,3 | Where-Object { Cloaked $_ }).Count -eq 1 -and -not (Cloaked 1) -and (Rect 1).T -gt 50)
  Shot 'abas'
  Press 'Super+Alt+Tab'
  Check 'trocar de aba' (Cloaked 1)
  Press 'Super+2'; Press 'Super+1'
  Check 'grupo sobrevive a troca de workspace' (Cloaked 1)
  Press 'Super+Alt+Tab'; Press 'Super+A'
  Check 'desfazer grupo' (@(1,2,3 | Where-Object { Cloaked $_ }).Count -eq 0)
  Press 'Super+Right'; Press 'Super+Right'
  Press 'Super+Left'
  Check 'Super+seta move o foco' ([U]::Front() -like 'telha-teste*')
  Press 'Super+1'; Press 'Super+Left'; Press 'Super+Left'
  Check 'foco chega na janela 1' ([U]::GetForegroundWindow() -eq (Win 1))
  Press 'Super+Shift+Right'
  Check 'Super+Shift+seta troca de lugar' ((Rect 1).L -gt 10)
  $b = Rect 1
  Press 'Super+Minus'
  Check 'Super+- redimensiona' ((Rect 1).Rt - (Rect 1).L -ne $b.Rt - $b.L)
  Press 'Super+Shift+2'
  Check 'janela vai ao workspace 2' ((-not (Cloaked 1)) -and (Cloaked 2) -and (Cloaked 3))
  Check 'sozinha ocupa a tela' ((Rect 1).L -eq 10 -and (Rect 1).Rt -eq $W - 10)
  Press 'Super+1'
  Check 'voltar ao workspace 1' ((Cloaked 1) -and -not (Cloaked 2) -and -not (Cloaked 3))
  Press 'Super+Tab'
  Check 'Super+Tab avança' (-not (Cloaked 1))
  [void][U]::ShowWindow((Win 1), 3); Start-Sleep -Milliseconds 800
  Check 'maximizar para abaixo da barra' ((Rect 1).T -eq 26 -and (Rect 1).L -eq 0 -and (Rect 1).Rt -eq $W -and (Rect 1).B -eq $work.B)
  [void][U]::ShowWindow((Win 1), 3); Start-Sleep -Milliseconds 800
  Check 'maximizar de novo volta' ((Rect 1).L -eq 10 -and (Rect 1).T -eq 36)
  Press 'Super+Ctrl+W'; Start-Sleep 4; Shot 'wifi'
  Check 'menu de wifi' ([U]::Front() -eq 'Telha Menu'); Press 'Esc'
  Press 'Super+Ctrl+A'; Start-Sleep 2; Shot 'som'
  Check 'menu de som' ([U]::Front() -eq 'Telha Menu'); Press 'Esc'
  $antes = [U]::GetForegroundWindow()
  [U]::keybd_event(0x12, 0, 0, 0); Start-Sleep -Milliseconds 40; [U]::keybd_event(9, 0, 0, 0); [U]::keybd_event(9, 0, 2, 0); Start-Sleep -Milliseconds 500
  Shot 'alttab'
  Check 'alt+tab aparece sem roubar o foco' ([U]::IsWindowVisible([U]::FindWindowW([NullString]::Value, 'Telha Switcher')) -and [U]::GetForegroundWindow() -eq $antes)
  [U]::keybd_event(0x12, 0, 2, 0); Start-Sleep -Milliseconds 800
  Check 'alt+tab troca, ate de outro espaco' ([U]::GetForegroundWindow() -ne $antes -and [U]::Front() -like 'telha-teste*')
  Press 'Alt+Tab'
  Check 'alt+tab de novo volta' ([U]::GetForegroundWindow() -eq $antes)
  Press 'Super+F'
  Check 'tela cheia' ((Rect 1).T -le 0 -and (Rect 1).B -ge $H)
  Press 'Super+F'
  Press 'Super+T'; Shot 'flutuante'
  Check 'flutuante centralizada' ((Rect 1).L -gt 300)
  Press 'Super+T'
  Press 'Super+Alt+S'
  Check 'scratchpad esconde' (Cloaked 1)
  Press 'Super+1'; Press 'Super+S'; Shot 'scratchpad'
  Check 'scratchpad aparece por cima' (-not (Cloaked 1) -and -not (Cloaked 2))
  Press 'Super+S'
  Check 'scratchpad some' (Cloaked 1)
  Press 'Super+Space'; Shot 'launcher'
  Check 'launcher abre' ([U]::GetForegroundWindow() -eq [U]::FindWindowW([NullString]::Value, 'Telha Menu'))
  Press 'Esc'
  Press 'Super+K'; Shot 'atalhos'; Press 'Esc'
  Press 'Super+Ctrl+Shift+Space'; Shot 'temas'; Press 'Esc'
  # jogo de mentira: sem borda, tela inteira
  Spawn 'game 1' "`$f.FormBorderStyle='None'; `$f.StartPosition='Manual'; `$f.Bounds=[Windows.Forms.Screen]::PrimaryScreen.Bounds"
  [void][U]::SetForegroundWindow((Win 'game 1')); Start-Sleep 1
  $bar = [U]::FindWindowW([NullString]::Value, 'Telha Bar'); $panel = [U]::FindWindowW([NullString]::Value, 'Telha Overlay')
  $g = Rect 'game 1'; Shot 'jogo'
  Check 'jogo fica do tamanho que pediu' ($g.L -eq 0 -and $g.T -eq 0 -and $g.Rt -eq $W -and $g.B -eq $H)
  Check 'barra e anel somem no jogo' (-not [U]::IsWindowVisible($bar) -and -not [U]::IsWindowVisible($ring))
  Check 'jogo sem transparencia' (-not (Layered (Win 'game 1')))
  Check 'painel aparece por cima, sem tomar o foco' ([U]::IsWindowVisible($panel) -and [U]::Above($panel, (Win 'game 1')) -and [U]::GetForegroundWindow() -eq (Win 'game 1'))
  Press 'Super+F'; Press 'Super+T'; $g = Rect 'game 1'
  Check 'comandos de mosaico nao mexem no jogo' ($g.L -eq 0 -and $g.T -eq 0 -and $g.Rt -eq $W -and $g.B -eq $H)
  Press 'Super+Shift+P'
  Check 'Super+Shift+P esconde o painel' (-not [U]::IsWindowVisible($panel)); Press 'Super+Shift+P'
  Press 'Super+3'
  Check 'sair para outro espaco esconde jogo e painel, barra volta' ((Cloaked 'game 1') -and -not [U]::IsWindowVisible($panel) -and [U]::IsWindowVisible($bar))
  Press 'Super+1'; $g = Rect 'game 1'
  Check 'voltar devolve o jogo inteiro' (-not (Cloaked 'game 1') -and $g.T -eq 0 -and $g.B -eq $H -and [U]::IsWindowVisible($panel))
  Press 'Super+W'
  Check 'fechar o jogo devolve a barra' ([U]::IsWindowVisible($bar) -and -not [U]::IsWindowVisible($panel))
  $h2 = Win 2; $fg = [U]::GetForegroundWindow()
  Press 'Super+W'
  Check 'Super+W fecha e foca a outra' (((Win 2) -eq 0) -xor ((Win 3) -eq 0))
  Check 'fechar não pula de workspace' (Cloaked 1)
  $telha.Kill(); $telha.WaitForExit()
  Check 'depois de morto a janela segue escondida' (Cloaked 1)
  Start-Process $exe '--restore' -Wait
  Check '--restore devolve a janela' (-not (Cloaked 1))
} catch { "ERRO $_"; $script:fail++ } finally {
  if (!$telha.HasExited) { $telha.Kill(); $telha.WaitForExit() }
  Start-Process $exe '--restore' -Wait
  $procs | Where-Object { !$_.HasExited } | Stop-Process
}
"$script:fail falha(s)"; exit $script:fail

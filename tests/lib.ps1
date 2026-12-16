# Funções comuns dos testes.
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class U {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rt,B; }
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint f, IntPtr x);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowW(string c, string t);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, System.Text.StringBuilder s, int n);
  [StructLayout(LayoutKind.Sequential)] public struct L { public uint Size, Time; }
  [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref L l);
  public static double Idle() { var l = new L { Size = 8 }; GetLastInputInfo(ref l); return (uint)(Environment.TickCount - (int)l.Time) / 1000.0; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassNameW(IntPtr h, System.Text.StringBuilder s, int n);
  public static string FrontClass() { var s = new System.Text.StringBuilder(256); GetClassNameW(GetForegroundWindow(), s, 256); return s.ToString(); }
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  public static bool Above(IntPtr a, IntPtr b) { bool r = false, done = false; EnumWindows((h, l) => { if (!done && (h == a || h == b)) { r = h == a; done = true; } return true; }, IntPtr.Zero); return r; }
  public static string FrontProcess() { uint p; GetWindowThreadProcessId(GetForegroundWindow(), out p); return System.Diagnostics.Process.GetProcessById((int)p).ProcessName; }
  public static string Front() { var s = new System.Text.StringBuilder(256); GetWindowTextW(GetForegroundWindow(), s, 256); return s.ToString(); }
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool SystemParametersInfoW(uint a, uint p, out R r, uint f);
  [DllImport("user32.dll")] public static extern IntPtr GetWindowLongPtrW(IntPtr h, int i);
  public static R Work() { R r; SystemParametersInfoW(0x30, 0, out r, 0); return r; }
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  public delegate bool E(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(E p, IntPtr l);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
  public static System.Collections.Generic.List<IntPtr> ByClass(string c) {
    var all = new System.Collections.Generic.List<IntPtr>();
    EnumWindows((h, l) => { var s = new System.Text.StringBuilder(256); GetClassNameW(h, s, 256); if (s.ToString() == c && IsWindowVisible(h) && !IsIconic(h)) all.Add(h); return true; }, IntPtr.Zero);
    return all;
  }
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out R r, int s);
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int r, int s);
}
'@
[void][U]::SetProcessDpiAwarenessContext([IntPtr]-4)
$VK = @{ Super=0x5B; Shift=0x10; Ctrl=0x11; Alt=0x12; Left=0x25; Up=0x26; Right=0x27; Down=0x28; Tab=9; Space=0x20; Esc=0x1B; Minus=0xBD }
function Press([string]$keys) {
  # nunca digitar numa janela do usuário
  if ("$([U]::Front())|$([U]::FrontClass())" -notmatch $script:Alvo) { throw "abortado antes de $($keys): o foco foi para outra janela ($([U]::FrontClass()), $([U]::FrontProcess()), ocioso ha $([U]::Idle())s)" }
  $codes = $keys.Split('+') | ForEach-Object { if ($VK[$_]) { $VK[$_] } else { [int][char]$_ } }
  foreach ($c in $codes) { [U]::keybd_event($c, 0, $(if ($c -in 0x5B,0x25,0x26,0x27,0x28) {1} else {0}), 0); Start-Sleep -Milliseconds 15 }
  [array]::Reverse($codes)
  foreach ($c in $codes) { [U]::keybd_event($c, 0, $(if ($c -in 0x5B,0x25,0x26,0x27,0x28) {3} else {2}), 0); Start-Sleep -Milliseconds 15 }
  Start-Sleep -Milliseconds 650
}
$script:fail = 0
function Check($what, [bool]$ok) { if ($ok) { "ok    $what" } else { "FALHA $what"; $script:fail++ } }
function Cloak($h) { $c = 0; [void][U]::DwmGetWindowAttribute($h, 14, [ref]$c, 4); $c -ne 0 }
function Frame($h) { $r = New-Object U+R; [void][U]::DwmGetWindowAttribute($h, 9, [ref]$r, 16); $r }
function Shot($name) {
  if (!$Shots) { return }
  $w = [U]::GetSystemMetrics(0); $h = [U]::GetSystemMetrics(1)
  $b = [Drawing.Bitmap]::new($w, $h); $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$Shots\$name.png"); $g.Dispose(); $b.Dispose()
}
function MouseTo($x, $y) { [U]::mouse_event(0x8001, [int]($x * 65535 / ([U]::GetSystemMetrics(0) - 1)), [int]($y * 65535 / ([U]::GetSystemMetrics(1) - 1)), 0, 0); Start-Sleep -Milliseconds 30 }
# Super + arrastar de um ponto a outro. 2/4 = botão esquerdo, 8/16 = direito.
function Drag($x1, $y1, $x2, $y2, $down = 2) {
  if ("$([U]::Front())|$([U]::FrontClass())" -notmatch $script:Alvo) { throw 'abortado antes de arrastar: foco fora das janelas de teste' }
  MouseTo $x1 $y1; [U]::keybd_event(0x5B, 0, 1, 0); Start-Sleep -Milliseconds 30
  [U]::mouse_event($down, 0, 0, 0, 0); Start-Sleep -Milliseconds 80
  1..8 | ForEach-Object { MouseTo ($x1 + ($x2 - $x1) * $_ / 8) ($y1 + ($y2 - $y1) * $_ / 8) }
  [U]::mouse_event($down * 2, 0, 0, 0, 0); Start-Sleep -Milliseconds 30; [U]::keybd_event(0x5B, 0, 3, 0); Start-Sleep -Milliseconds 600
}
function Layered($h) { ([long][U]::GetWindowLongPtrW($h, -20) -band 0x80000) -ne 0 }
function WaitIdle { for ($i = 0; [U]::Idle() -lt 15; $i++) { if ($i -gt 500) { throw 'PC em uso; teste nao rodou' }; Start-Sleep 1 } }

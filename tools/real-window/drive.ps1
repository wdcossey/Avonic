# Opens the real sample window and uses it with real mouse and keyboard input, and touch through Windows' touch injection.
# Checks what it can, saves a frame of everything, and exits 1 if a check fails. See README.md here.
#
# It takes over the cursor and focus for about four minutes, so ask before running it on someone's PC.
# Windows only, and PowerShell 5.1 or later: powershell -ExecutionPolicy Bypass -File tools\real-window\drive.ps1
param(
    # The build to run, built first from the repo. A Debug build also has the performance line to check.
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    # Run the build as it is, without building it first. A stale build runs the old code, and its failures look like the new
    # code's.
    [switch]$NoBuild,
    # A sample to run as it is, instead, with no build: another build or copy of it.
    [string]$Exe = '',
    # Where the frames go. By default a new folder for each run, so that an old frame can't pass for a new one.
    [string]$Out = (Join-Path ([IO.Path]::GetTempPath()) ('avonic-real-window\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    # Runs only the sections whose title is like one of these, such as 'ion-picker,ion-re*', to work on them. The whole run is the gate.
    [string]$Only = '*'
)

$ErrorActionPreference = 'Stop'
function Step([string]$text) { Write-Host "-- $text" }

# The build step is CornflowerUI's, from its copy of this driver.
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $repo 'samples\Avonic.Sample.Desktop'
if ($Exe) {
    if (-not (Test-Path $Exe)) { throw "No sample at $Exe." }
} else {
    $Exe = Join-Path $project "bin\$Configuration\net10.0\Avonic.Sample.Desktop.exe"
    if (-not $NoBuild) {
        # A sample left open locks its files, and the build would fail with only MSBuild's copy errors to say why.
        $open = @(Get-Process -Name 'Avonic.Sample.Desktop' -ErrorAction SilentlyContinue |
            Where-Object { $_.Path -and ($_.Path -ieq $Exe) })
        if ($open.Count) {
            throw "The $Configuration sample is open (process $($open[0].Id)), which locks its files. Close it, or pass -NoBuild."
        }
        Step "Building the $Configuration desktop sample"
        # From the repo, so that its global.json picks the SDK. 'Continue', as Windows PowerShell 5.1 turns a line dotnet
        # writes to a redirected stderr into a stopping error; the exit code is what counts.
        Push-Location $repo
        $ErrorActionPreference = 'Continue'
        try {
            & dotnet build $project -c $Configuration -nologo -v q
            $built = $LASTEXITCODE
        } finally {
            $ErrorActionPreference = 'Stop'
            Pop-Location
        }
        if ($built -ne 0) { throw "dotnet build failed ($built)." }
        if (-not (Test-Path $Exe)) {
            throw "Built, but there's no sample at $Exe. Has the sample's target framework or output path changed?"
        }
    } elseif (-not (Test-Path $Exe)) {
        throw "No sample at $Exe. Build it, or leave out -NoBuild."
    }
}
New-Item -ItemType Directory -Force $Out | Out-Null
$Exe = (Resolve-Path $Exe).Path
$debugBuild = $Exe -match '\\Debug\\'

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class RealInput {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  // Moves a window without sizing it, changing its z-order or activating it.
  public static bool MoveTo(IntPtr h, int x, int y) { return SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10); }
  public static void Down() { mouse_event(2, 0, 0, 0, IntPtr.Zero); }
  public static void Up() { mouse_event(4, 0, 0, 0, IntPtr.Zero); }
  public static void RightDown() { mouse_event(8, 0, 0, 0, IntPtr.Zero); }
  public static void RightUp() { mouse_event(0x10, 0, 0, 0, IntPtr.Zero); }
  public static void Wheel(int d) { mouse_event(0x800, 0, 0, unchecked((uint)d), IntPtr.Zero); }

  [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
  [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; }
  [StructLayout(LayoutKind.Sequential)] struct PI {
    public uint type, id, frame, flags; public IntPtr device, hwnd;
    public PT px, him, pxRaw, himRaw; public uint time, history; public int data; public uint keys;
    public ulong perf; public int change; }
  [StructLayout(LayoutKind.Sequential)] struct TI { public PI p; public uint tf, mask; public RC c, cr; public uint orient, press; }
  [DllImport("user32.dll", SetLastError = true)] static extern bool InitializeTouchInjection(uint n, uint mode);
  [DllImport("user32.dll", SetLastError = true)] static extern bool InjectTouchInput(uint n, ref TI t);
  public static bool TouchInit() { return InitializeTouchInjection(1, 3); }
  // The pointer id has to be below the count given to InitializeTouchInjection.
  static void Send(int x, int y, uint flags) {
    var t = new TI();
    t.p.type = 2; t.p.id = 0; t.p.flags = flags; t.p.px.x = x; t.p.px.y = y;
    t.mask = 7; t.orient = 90; t.press = 32000;
    t.c.l = x - 2; t.c.r = x + 2; t.c.t = y - 2; t.c.b = y + 2;
    if (!InjectTouchInput(1, ref t)) throw new InvalidOperationException("Touch injection failed: " + Marshal.GetLastWin32Error());
  }
  public static void TouchDown(int x, int y) { Send(x, y, 0x10000 | 2 | 4); }
  public static void TouchMove(int x, int y) { Send(x, y, 0x20000 | 2 | 4); }
  public static void TouchUp(int x, int y) { Send(x, y, 0x40000); }
}
'@
# Under PowerShell 7, System.Drawing is a facade that forwards Bitmap to System.Drawing.Common.
$drawing = if ($PSVersionTable.PSEdition -eq 'Core') { 'System.Drawing.Common', 'System.Drawing.Primitives' } else { 'System.Drawing' }
Add-Type -ReferencedAssemblies $drawing @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Pixels {
  // How many of every other pixel differ by more than 4 levels in a channel between two regions of one size. The checks look
  // for a glyph or a spinner coming or going, dozens of levels; a shadow's fall-off can come back a level or two off once the
  // window has redrawn under it (the header's, at the top of ion-refresher's content, measured 1).
  const int Tolerance = 4;
  static bool Same(int p, int q) {
    for (int s = 0; s < 32; s += 8)
      if (Math.Abs(((p >> s) & 0xFF) - ((q >> s) & 0xFF)) > Tolerance) return false;
    return true;
  }
  public static int Differ(Bitmap a, Bitmap b) {
    if (a.Width != b.Width || a.Height != b.Height) throw new ArgumentException("The regions differ in size");
    var r = new Rectangle(0, 0, a.Width, a.Height);
    var da = a.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    var db = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    try {
      int n = 0;
      for (int y = 0; y < a.Height; y += 2)
        for (int x = 0; x < a.Width; x += 2)
          if (!Same(Marshal.ReadInt32(da.Scan0, y * da.Stride + x * 4), Marshal.ReadInt32(db.Scan0, y * db.Stride + x * 4))) n++;
      return n;
    } finally { a.UnlockBits(da); b.UnlockBits(db); }
  }
  // How many of every other pixel are the primary colour, rgb(0, 84, 233), as a spinner draws it: a white icon or a shadow isn't.
  public static int Primary(Bitmap a) {
    var r = new Rectangle(0, 0, a.Width, a.Height);
    var d = a.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    try {
      int n = 0;
      for (int y = 0; y < a.Height; y += 2)
        for (int x = 0; x < a.Width; x += 2) {
          int p = Marshal.ReadInt32(d.Scan0, y * d.Stride + x * 4);
          if ((p & 0xFF) > 200 && ((p >> 8) & 0xFF) < 120 && ((p >> 16) & 0xFF) < 60) n++;
        }
      return n;
    } finally { a.UnlockBits(d); }
  }
}
'@
# Windows' touch keyboard, as the taskbar's keyboard button opens and closes it: ITipInvocation on TabTip's COM server, which needs
# TabTip.exe running. For the ion-app section (#189).
Add-Type @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("37c994e7-432b-4834-a2f7-dce1f13b834b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITipInvocation { void Toggle(IntPtr hwnd); }
public static class TouchKeyboard {
  [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
  public static void Toggle() {
    var tip = (ITipInvocation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("4ce576fa-83dc-4f88-951c-9d0782b4e376")));
    try { tip.Toggle(GetDesktopWindow()); } finally { Marshal.ReleaseComObject(tip); }
  }
}
'@
[void][RealInput]::SetProcessDPIAware()
$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]
$SendKeys = [System.Windows.Forms.SendKeys]
$cursor = [System.Windows.Forms.Cursor]::Position
$script:failures = 0
$script:checks = 0
$script:sections = 0

function Check($name, [bool]$ok, $detail = '') {
    $script:checks++
    if ($ok) { "  ok    $name" } else { $script:failures++; "  FAIL  $name $detail" }
}

# From the screen, not PrintWindow, which offsets a window with no frame of its own by its invisible border.
function Shot($name) {
    $r = $win.Current.BoundingRectangle
    $bmp = New-Object Drawing.Bitmap ([int]$r.Width), ([int]$r.Height)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $bmp.Size)
    $g.Dispose()
    $bmp.Save((Join-Path $Out "$name.png"))
    $bmp.Dispose()
}
function Pixel($x, $y) {
    $bmp = New-Object Drawing.Bitmap 1, 1
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen([int]$x, [int]$y, 0, 0, $bmp.Size)
    $g.Dispose()
    $c = $bmp.GetPixel(0, 0).ToArgb()
    $bmp.Dispose()
    $c
}
function All($type) {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type
    $win.FindAll($TS::Descendants, $cond) | ForEach-Object { $_ }
}
# All, with a FindAll that fails with UIA's E_FAIL tried once more 300 ms later, and the retry printed. It's Avalonia's (#254,
# docs/infra/avalonia-issues.md): a search under way when a page leaves the tree meets elements with no fragment root. Only the
# sections that search while a page or an overlay leaves the tree meet it (ion-nav, ion-back-button: 5 and 2 retries in a run of each;
# ion-toast, which stopped at it in 4 of 5 runs, 2026-11-24; ion-menu, after its touch swipe, in 5 of 5 on a Windows 10 VM, 2026-12-01),
# and each opts in with its own All that calls this, so every other section still stops at the first failure. Any other error,
# or a second failure, still stops the section.
function AllRetryingOnce($type) {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type
    try { $found = @($win.FindAll($TS::Descendants, $cond)) }
    catch {
        $com = $_.Exception.InnerException
        # E_FAIL (0x80004005) only, the one #254 gives: any other COM error is a real one, and stops the section.
        if ($com -isnot [System.Runtime.InteropServices.COMException] -or $com.HResult -ne -2147467259) { throw }
        Write-Host "  note  FindAll failed ($('0x{0:X8}' -f $com.HResult)), tried again after 300 ms"
        Start-Sleep -Milliseconds 300
        $found = @($win.FindAll($TS::Descendants, $cond))
    }
    $found | ForEach-Object { $_ }
}
function Named($type, $like) { All $type | Where-Object { $_.Current.Name -like $like } | Select-Object -First 1 }
function Texts { (All $CT::Text | ForEach-Object { $_.Current.Name } | Where-Object { $_ }) }
function FirstText($like) { Texts | Where-Object { $_ -like $like } | Select-Object -First 1 }
# Throws rather than aim at the corner of the screen, where a double click could close someone's app.
function Centre($el) {
    if (-not $el) { throw 'Nothing to aim at: the element was not found' }
    $b = $el.Current.BoundingRectangle
    if ([double]::IsInfinity($b.Width) -or [double]::IsInfinity($b.Height) -or [double]::IsNaN($b.Width) -or $b.Width -le 0 -or $b.Height -le 0) { throw "Nothing to aim at: $($el.Current.Name) has no size" }
    [int]($b.X + $b.Width / 2), [int]($b.Y + $b.Height / 2)
}
function Fore { [void][RealInput]::SetForegroundWindow($p.MainWindowHandle); Start-Sleep -Milliseconds 150 }
# Called before any input, so that nothing lands in another app if something else takes the focus.
function Guard {
    if ([RealInput]::GetForegroundWindow() -ne $p.MainWindowHandle) {
        Fore
        if ([RealInput]::GetForegroundWindow() -ne $p.MainWindowHandle) { throw 'The sample is not in front, so no input was sent' }
    }
}
# Throws rather than send input to a point outside the sample's window, where it would land in another app, or off the screen.
function Within($x, $y) {
    if (-not $win.Current.BoundingRectangle.Contains((New-Object Windows.Point $x, $y))) { throw "$x, $y is outside the window, so no input was sent" }
}
# Where a press may go once the sample holds it, and Windows still takes a touch: anywhere on the screens.
function OnScreen($x, $y) {
    if (-not [System.Windows.Forms.SystemInformation]::VirtualScreen.Contains([int]$x, [int]$y)) { throw "$x, $y is off the screen, so no input was sent" }
}
function Away { $r = $win.Current.BoundingRectangle; [void][RealInput]::SetCursorPos(([int]$r.X + 4), ([int]$r.Y + 4)); Start-Sleep -Milliseconds 150 }
function Key($text, $ms = 250) { Guard; $SendKeys::SendWait($text); Start-Sleep -Milliseconds $ms }
function Press { Guard; $script:held = $true; [RealInput]::Down() }
function Release { [RealInput]::Up(); $script:held = $false }
# Lets go of whatever an exception left held, on the user's desktop as well as in the sample.
function LetGo {
    if ($script:held) { Release }
    if ($script:touching) {
        $script:touching = $false
        try { [RealInput]::TouchUp($script:touchX, $script:touchY) } catch { }
    }
}
function TouchDown($x, $y) { Guard; Within $x $y; $script:touching = $true; $script:touchX = $x; $script:touchY = $y; [RealInput]::TouchDown($x, $y) }
function TouchUp($x, $y) { [RealInput]::TouchUp($x, $y); $script:touching = $false }
# A finger held still. Windows drops an injected contact with no update for about 100 ms (TouchUp then fails, 1460), and a real
# screen keeps reporting a still finger, so the contact is updated at the same place every 40 ms.
function TouchHold($x, $y, $ms) {
    $until = (Get-Date).AddMilliseconds($ms)
    while ((Get-Date) -lt $until) { Start-Sleep -Milliseconds 40; [RealInput]::TouchMove($x, $y) }
}
# What a page reports comes after layout, so it can take a moment.
function WaitForText($like, $seconds = 5) {
    $until = (Get-Date).AddSeconds($seconds)
    do {
        $found = FirstText $like
        if ($found) { return $found }
        Start-Sleep -Milliseconds 100
    } while ((Get-Date) -lt $until)
}
function EndedAt {
    $text = WaitForText 'Ended at*'
    if ($text -match '^Ended at (\d+)$') { [int]$Matches[1] } else { -1 }
}
function Invoke-Element($el) { $el.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Index {
    $back = Named $CT::Button 'Back'
    if ($back) { Invoke-Element $back; Start-Sleep -Milliseconds 300 }
}
function Open($title) {
    Index
    $link = Named $CT::Button $title
    if (-not $link) { throw "$title isn't on the index" }
    Invoke-Element $link
    Start-Sleep -Milliseconds 800
    Fore
}
function Click($x, $y) {
    Guard
    Within $x $y
    [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    Press; Start-Sleep -Milliseconds 50; Release; Start-Sleep -Milliseconds 250
}
function ClickOn($el) { $x, $y = Centre $el; Click $x $y }
function ClickTwice {
    Press; Start-Sleep -Milliseconds 40; Release; Start-Sleep -Milliseconds 60
    Press; Start-Sleep -Milliseconds 40; Release; Start-Sleep -Milliseconds 300
}
function Tap($x, $y) {
    TouchDown $x $y; Start-Sleep -Milliseconds 40
    [RealInput]::TouchMove($x, $y); Start-Sleep -Milliseconds 40
    TouchUp $x $y; Start-Sleep -Milliseconds 250
}
function Drag($x, $y, $dy, $steps = 15, $ms = 16) { TouchDrag $x $y 0 $dy $steps $ms }
function Wheel($notches) { Guard; 1..$notches | ForEach-Object { [RealInput]::Wheel(-120); Start-Sleep -Milliseconds 50 }; Start-Sleep -Milliseconds 350 }
function WheelUp($notches) { Guard; 1..$notches | ForEach-Object { [RealInput]::Wheel(120); Start-Sleep -Milliseconds 50 }; Start-Sleep -Milliseconds 350 }
# A drag in any direction, in screen pixels, by touch and by the mouse.
function TouchDrag($x, $y, $dx, $dy, $steps = 15, $ms = 16) {
    # Windows refuses a touch off the screen (87) partway through.
    OnScreen ($x + $dx) ($y + $dy)
    TouchDown $x $y
    for ($i = 1; $i -le $steps; $i++) {
        Start-Sleep -Milliseconds $ms
        [RealInput]::TouchMove([int]($x + $dx * $i / $steps), [int]($y + $dy * $i / $steps))
    }
    TouchUp ([int]($x + $dx)) ([int]($y + $dy))
}
function MouseDrag($x, $y, $dx, $dy, $steps = 15, $ms = 16) {
    Guard
    Within $x $y; OnScreen ($x + $dx) ($y + $dy)
    [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    Press
    for ($i = 1; $i -le $steps; $i++) {
        Start-Sleep -Milliseconds $ms
        [void][RealInput]::SetCursorPos([int]($x + $dx * $i / $steps), [int]($y + $dy * $i / $steps))
    }
    Start-Sleep -Milliseconds 60
    Release
}
# Device-independent pixels to the screen's.
function Px($dip) { [int]($dip * $scale) }
function Value($el) { $el.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value }
function IsFocused($el) { $f = $AE::FocusedElement; [bool]($f -and $el -and [Windows.Automation.Automation]::Compare($f, $el)) }
function Region($x, $y, $wd, $ht) {
    $bmp = New-Object Drawing.Bitmap ([int]$wd), ([int]$ht)
    $g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen([int]$x, [int]$y, 0, 0, $bmp.Size); $g.Dispose(); $bmp
}
# How many of every other pixel differ (by more than 4 levels) between a region taken earlier, which the caller keeps, and one taken now, which this
# disposes of. A disposed bitmap's size reads as nothing in PowerShell, so a reused one would compare nothing and pass.
function Changed($before, $now) {
    try { [Pixels]::Differ($before, $now) } finally { $now.Dispose() }
}
# How many of every other pixel of a region taken now, which this disposes of, are the primary colour.
function PrimaryIn($now) {
    try { [Pixels]::Primary($now) } finally { $now.Dispose() }
}
function Section($title, [scriptblock]$body) {
    if (-not @($Only -split ',' | Where-Object { $title -like $_.Trim() })) { return }
    $script:sections++
    "== $title"
    try { & $body }
    catch { LetGo; $script:failures++; "  FAIL  the section stopped: $($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
    if ($p.HasExited) { throw "The app exited during $title, with code $($p.ExitCode)" }
}

$p = Start-Process $Exe -PassThru
try {
    $win = $null
    for ($i = 0; $i -lt 40 -and -not $win; $i++) {
        Start-Sleep -Milliseconds 500
        $p.Refresh()
        if ($p.MainWindowHandle -ne 0) { $win = $AE::FromHandle($p.MainWindowHandle) }
    }
    if (-not $win) { throw 'The window never appeared' }
    Fore
    Start-Sleep -Milliseconds 500
    $r = $win.Current.BoundingRectangle
    $area = [System.Windows.Forms.Screen]::FromHandle($p.MainWindowHandle).WorkingArea
    if ($r.Bottom -gt $area.Bottom -or $r.Right -gt $area.Right -or $r.Y -lt $area.Y -or $r.X -lt $area.X) {
        throw "The window ($r) doesn't fit on the screen ($area), so clicks would miss and frames would be cut off. Lower the display scale, or move it."
    }
    $scale = $r.Width / 390
    # Before starting injection, which adds a contact of its own.
    $contacts = [RealInput]::GetSystemMetrics(95)
    $touch = [RealInput]::TouchInit()
    "$Exe"
    "window $($r.Width) x $($r.Height), scale $([math]::Round($r.Width / 390, 2)), touch hardware contacts $contacts, touch injection $touch"
    "frames in $Out"
    # The index scrolls once it outgrows the window, and its scroll bar's buttons are Buttons too.
    $titles = @(All $CT::Button | ForEach-Object { $_.Current.Name } | Where-Object { $_ -and $_ -notin 'Line up', 'Page up', 'Page down', 'Line down' })
    Shot 'index'

    Section 'Every page on the index' {
        foreach ($title in $titles) {
            Open $title
            Shot $title
            # A control with no size is invisible, as the fixed slot's button once was. Page up on a scroll bar is meant to
            # have none at the top of a page, and so are its other parts at the ends.
            $empty = @(All $CT::Button | Where-Object { $_.Current.Name -notin 'Line up', 'Page up', 'Page down', 'Line down' } | Where-Object {
                $b = $_.Current.BoundingRectangle
                [double]::IsInfinity($b.Width) -or [double]::IsInfinity($b.Height) -or $b.Width -eq 0 -or $b.Height -eq 0
            } | ForEach-Object { $_.Current.Name })
            Check "$title has no button without a size" ($empty.Count -eq 0) ($empty -join ', ')
            if ($debugBuild) {
                $line = WaitForText "${title}: * ms, *"
                Check "$title reports its cost" ([bool]$line) ''
                if ($line) { "        $line" }
            }
        }
        if ($debugBuild) {
            Index
            Start-Sleep -Milliseconds 200
            Check 'the index has no performance line' (-not (FirstText '*: * ms, *'))
        }
    }

    Section 'ion-button' {
        Open 'ion-button'
        $x, $y = Centre (Named $CT::Button 'Solid')
        [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 250
        Press; Start-Sleep -Milliseconds 180
        Shot 'ion-button-press'
        Release; Start-Sleep -Milliseconds 400
        Check 'a click counts once' ((FirstText 'Clicks:*') -eq 'Clicks: 1') (FirstText 'Clicks:*')
        ClickTwice
        Check 'a double click counts twice' ((FirstText 'Clicks:*') -eq 'Clicks: 3') (FirstText 'Clicks:*')
        Press; Start-Sleep -Milliseconds 60
        [void][RealInput]::SetCursorPos($x, ($y + 300)); Start-Sleep -Milliseconds 100
        Release; Start-Sleep -Milliseconds 250
        Check 'pressing, dragging off and releasing does not count' ((FirstText 'Clicks:*') -eq 'Clicks: 3') (FirstText 'Clicks:*')
        [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 100
        Press; Start-Sleep -Milliseconds 60
        [void][RealInput]::SetCursorPos(($x + 3), ($y + 3)); Start-Sleep -Milliseconds 60
        Release; Start-Sleep -Milliseconds 300
        Check 'a shaky click counts' ((FirstText 'Clicks:*') -eq 'Clicks: 4') (FirstText 'Clicks:*')
        Key '{ENTER}' 300
        Check 'Enter counts' ((FirstText 'Clicks:*') -eq 'Clicks: 5') (FirstText 'Clicks:*')
        Key ' ' 300
        Check 'Space counts' ((FirstText 'Clicks:*') -eq 'Clicks: 6') (FirstText 'Clicks:*')
        Open 'ion-button'
        $x, $y = Centre (Named $CT::Button 'Solid')
        Tap $x $y
        Check 'a touch tap counts once' ((FirstText 'Clicks:*') -eq 'Clicks: 1') (FirstText 'Clicks:*')
    }

    Section 'ion-card' {
        Open 'ion-card'
        $x, $y = Centre (Named $CT::Button 'Button:*')
        $right = [int]($win.Current.BoundingRectangle.X + 300 * $scale)
        $plain = Pixel $right $y
        Click $x $y
        Check 'a click counts once' ((FirstText 'Clicks:*') -eq 'Clicks: 1') (FirstText 'Clicks:*')
        ClickTwice
        Check 'a double click counts twice' ((FirstText 'Clicks:*') -eq 'Clicks: 3') (FirstText 'Clicks:*')
        Away
        Start-Sleep -Milliseconds 700
        Check 'focus from a click does not show' ($plain -eq (Pixel $right $y))
        Key '{TAB}'
        Key '+{TAB}'
        Shot 'ion-card-keyboard-focus'
        Check 'keyboard focus shows' ((Pixel $right $y) -ne $plain)
        Key 'a'
        Shot 'ion-card-letter-clears'
        Check 'a letter key clears it' ((Pixel $right $y) -eq $plain)
        Open 'ion-card'
        $x, $y = Centre (Named $CT::Button 'Button:*')
        Tap $x $y
        Check 'a touch tap counts once' ((FirstText 'Clicks:*') -eq 'Clicks: 1') (FirstText 'Clicks:*')
        Start-Sleep -Milliseconds 700
        $before = Pixel $right $y
        Drag $x $y 90 8 16
        Start-Sleep -Milliseconds 300
        Check 'a touch drag does not click' ((FirstText 'Clicks:*') -eq 'Clicks: 1') (FirstText 'Clicks:*')
        Start-Sleep -Milliseconds 1200
        Check 'the ripple goes after a drag' ((Pixel $right $y) -eq $before)
    }

    Section 'ion-content' {
        Open 'ion-content'
        $fixed = Named $CT::Button 'Fixed'
        $f = $fixed.Current.BoundingRectangle
        $w = $win.Current.BoundingRectangle
        Check 'the fixed button is in the window' (($f.Height -gt 0) -and ($f.Bottom -le $w.Bottom) -and ($f.Right -le $w.Right)) "$f"
        $fx, $fy = Centre $fixed
        Click $fx $fy
        Check 'the fixed button clicks' ((FirstText '*fixed button*') -ne $null)
        $bx, $by = Centre (Named $CT::Button 'By 200')
        Click $bx $by
        Start-Sleep -Milliseconds 500
        Check 'ScrollByPoint ends where it should' ((FirstText 'Ended at*') -eq 'Ended at 200') (FirstText 'Ended at*')
        Shot 'ion-content-scrolled'
        $f2 = (Named $CT::Button 'Fixed').Current.BoundingRectangle
        Check 'the fixed button stays put' ($f2.Y -eq $f.Y) "$($f2.Y) against $($f.Y)"
        Check 'the status has moved on from the first click' (-not (FirstText '*fixed button*'))
        Tap $fx $fy
        Check 'a touch tap on the fixed button clicks' ([bool](WaitForText '*fixed button*' 2))
        $tx, $ty = Centre (Named $CT::Button 'Top')
        Click $tx $ty
        Start-Sleep -Milliseconds 700
        Check 'ScrollToTop gets there' ((EndedAt) -eq 0) (FirstText 'Ended at*')
        $cx = [int]($w.X + $w.Width / 2)
        [void][RealInput]::SetCursorPos($cx, ([int]($w.Y + $w.Height / 2))); Start-Sleep -Milliseconds 150
        Wheel 4
        Check 'the wheel scrolls' ((FirstText 'Ended at*') -eq 'Ended at 200') (FirstText 'Ended at*')
        Drag $cx ([int]($w.Y + $w.Height * 0.7)) (-300)
        Start-Sleep -Milliseconds 800
        Shot 'ion-content-touch-drag'
        "        800 ms after a drag: $(FirstText 'Top *')$(FirstText 'Ended at*')"
        Start-Sleep -Milliseconds 2500
        $ended = EndedAt
        Check 'a touch drag scrolls, then ends' ($ended -gt 200) "at $ended"
        "        once it stops: $ended"
    }

    # A browser's keys and scroll indicator on ion-content (#67): positions from the page's 'Ended at' line, and the indicator by whether
    # a strip at the end edge changes, never by exact pixels.
    Section 'ion-content: keys and the scroll indicator' {
        Open 'ion-content'
        ClickOn (Named $CT::Button 'Top')
        Start-Sleep -Milliseconds 700
        $fixed = Named $CT::Button 'Fixed'
        $f = $fixed.Current.BoundingRectangle
        # The fixed button is 16 in from the content's end edge. The strip is the track, from the top row to above the button, as
        # where the thumb is depends on the scroll: one notch from the top puts it at the top.
        $right = [int]($f.Right + (Px 16))
        $rx, $ry = Centre (Named $CT::Text 'Row 2')
        $stripX = $right - (Px 6); $stripY = [int]($ry - (Px 30)); $stripW = Px 6; $stripH = [int]($f.Top - (Px 8) - $stripY)
        # The thumb is there from the load, before any input but the Top button's script, at the top of the track (#182). Compared
        # below with the same strip at the top again, once a wheel has ended the load's thumb and it has faded.
        $atLoad = Region $stripX $stripY $stripW $stripH
        # A press on a row, which can't take focus, focuses the content, so the keys scroll it.
        Click $rx $ry
        Key '{DOWN}' 600
        Check 'Down scrolls 40' ((EndedAt) -eq 40) (FirstText 'Ended at*')
        Key '{HOME}' 600
        Check 'Home goes to the top' ((EndedAt) -eq 0) (FirstText 'Ended at*')
        Key '{PGDN}' 600
        $page = EndedAt
        $viewport = ($f.Bottom - $win.Current.BoundingRectangle.Top) / $scale
        Check 'Page Down goes most of a viewport' (($page -gt 100) -and ($page -lt $viewport)) "$page of under $viewport"
        Key ' ' 600
        Check 'Space goes another page' ([math]::Abs((EndedAt) - 2 * $page) -le 1) "$(FirstText 'Ended at*') against $(2 * $page)"
        Key '+ ' 600
        Check 'Shift+Space goes back a page' ([math]::Abs((EndedAt) - $page) -le 1) "$(FirstText 'Ended at*') against $page"
        Key '{END}' 600
        $end = EndedAt
        Check 'End goes to the bottom' ($end -gt 2 * $page) "at $end"
        Key '{DOWN}' 600
        Check 'Down at the bottom stays there' ((EndedAt) -eq $end) (FirstText 'Ended at*')
        Key '{HOME}' 600
        Check 'Home comes back' ((EndedAt) -eq 0) (FirstText 'Ended at*')

        # The indicator: a wheel shows it, and it's gone 1.5 s later, at the same place. A key shows none.
        [void][RealInput]::SetCursorPos($rx, $ry); Start-Sleep -Milliseconds 150
        Guard; [RealInput]::Wheel(-120); Start-Sleep -Milliseconds 120
        $during = Region $stripX $stripY $stripW $stripH
        Start-Sleep -Milliseconds 1500
        $shown = Changed $during (Region $stripX $stripY $stripW $stripH)
        Check 'a wheel shows the indicator, and it fades' ($shown -gt 0) "$shown pixels"
        Key '{DOWN}' 250
        $afterKey = Region $stripX $stripY $stripW $stripH
        Start-Sleep -Milliseconds 1500
        $keyShown = Changed $afterKey (Region $stripX $stripY $stripW $stripH)
        Check 'a key shows no indicator' ($keyShown -eq 0) "$keyShown pixels"
        $during.Dispose(); $afterKey.Dispose()
        Key '{HOME}' 600
        $loadShown = Changed $atLoad (Region $stripX $stripY $stripW $stripH)
        Check 'the indicator shows from the load until a wheel' ($loadShown -gt 0) "$loadShown pixels"
        $atLoad.Dispose()
    }

    # A scroll bar to drag on ion-content, by its ScrollBars extension (#175), from the page's toggle. The bar is at the content's end
    # edge, 15 wide, and the content's right is 16 past the fixed button's; the thumb starts 18 down, so at the top it covers Row 1.
    Section 'ion-content: the scroll bar' {
        Open 'ion-content'
        # A page just opened has scrolled nowhere, so it shows no "Ended at": a notch down, then Top, gives it one.
        $r1x, $r1y = Centre (Named $CT::Text 'Row 1')
        [void][RealInput]::SetCursorPos($r1x, $r1y); Start-Sleep -Milliseconds 150
        Wheel 1
        Start-Sleep -Milliseconds 400
        ClickOn (Named $CT::Button 'Top')
        Start-Sleep -Milliseconds 700
        $toggle = Named $CT::Button 'Scroll bar'
        ClickOn $toggle
        Start-Sleep -Milliseconds 400
        $f = (Named $CT::Button 'Fixed').Current.BoundingRectangle
        $barX = [int]($f.Right + (Px 16) - (Px 7.5))
        $rx, $ry = Centre (Named $CT::Text 'Row 1')
        Check 'the scroll bar starts at the top' ((EndedAt) -eq 0) (FirstText 'Ended at*')
        MouseDrag $barX $ry 0 (Px 100)
        Start-Sleep -Milliseconds 700
        $dragged = EndedAt
        Shot 'ion-content-scroll-bar'
        Check 'dragging the thumb scrolls the content' ($dragged -gt 100) "at $dragged"
        Click $barX ([int]($f.Bottom + (Px 16) - (Px 9)))
        Start-Sleep -Milliseconds 700
        $arrow = EndedAt
        Check 'the down arrow scrolls 40' ([math]::Abs($arrow - $dragged - 40) -le 1) "$dragged, then $arrow"
        ClickOn $toggle
        Start-Sleep -Milliseconds 300
    }

    Section 'ion-list: sticky dividers' {
        Open 'ion-list'
        $w = $win.Current.BoundingRectangle
        $cx = [int]($w.X + $w.Width / 2)
        [void][RealInput]::SetCursorPos($cx, ([int]($w.Y + $w.Height / 2))); Start-Sleep -Milliseconds 150
        # Where a stuck divider's text is, in the window: below the header, and above anything else in the page.
        function DividerY { (Named $CT::Text "The next group's divider").Current.BoundingRectangle.Y - $win.Current.BoundingRectangle.Y }
        function IsStuck($y) { $y -ge 0 -and $y -le (130 * $scale) }
        # Stays put, to a pixel. With Roboto's 18.75 lines a row's top isn't a whole pixel, and at a scale such as 125% UI
        # Automation rounds the stuck divider to 92 one time and 91 the next, where the screen draws the same pixels (compared:
        # rows 0 to 130 of both frames are identical). One that doesn't stick moves by a wheel notch, 50 px or more.
        function Same($a, $b) { [math]::Abs($a - $b) -le 1 }
        Wheel 20
        Shot 'ion-list-stuck'
        $first = DividerY
        Wheel 2
        $second = DividerY
        Check 'a divider sticks under the wheel' ((IsStuck $first) -and (Same $first $second)) "$first, then $second"
        Open 'ion-list'
        Drag $cx ([int]($w.Y + $w.Height * 0.8)) (-600) 20 16
        Start-Sleep -Milliseconds 1500
        Drag $cx ([int]($w.Y + $w.Height * 0.8)) (-300)
        Start-Sleep -Milliseconds 1500
        $first = DividerY
        Drag $cx ([int]($w.Y + $w.Height * 0.8)) (-200)
        Start-Sleep -Milliseconds 1500
        $second = DividerY
        Shot 'ion-list-stuck-touch'
        Check 'a divider sticks under touch' ((IsStuck $first) -and (Same $first $second)) "$first, then $second"
    }

    Section 'ion-label: Tab' {
        Open 'ion-label'
        Key '{TAB}' 450
        Shot 'ion-label-tab-1'
        Key '{TAB}' 450
        Shot 'ion-label-tab-2'
        Key '{TAB}' 450
        Shot 'ion-label-tab-3'
        'frames only: look at them'
    }

    # #188, Ionic 8.8.17: the keyboard focus circle. Focus from automation shows none, and Shift+Tab then Tab brings it back by
    # keyboard. The checkbox's circle reaches 9 past its box, which is at the end of the default slot, so a pixel 5 past the host
    # shows only through the item's room. The toggle's circle is 14 above the handle's middle, outside the track and the handle.
    Section 'focus indicators' {
        Open 'ion-checkbox'
        $multi = Named $CT::CheckBox 'Multi-input*'
        $multi.SetFocus(); Start-Sleep -Milliseconds 400
        $b = $multi.Current.BoundingRectangle
        $x = [int]($b.Right + 5 * $scale); $y = [int]($b.Y + $b.Height / 2)
        $plain = Pixel $x $y
        Key '+{TAB}' 300
        Key '{TAB}' 450
        Shot 'focus-checkbox-multi-input'
        Check 'a checkbox in a multi-input item shows its circle past the slot' ((IsFocused $multi) -and (Pixel $x $y) -ne $plain) "$plain, then $(Pixel $x $y)"
        Key 'a'
        Check 'a letter key clears it' ((Pixel $x $y) -eq $plain)

        Open 'ion-toggle'
        $toggle = Named $CT::Button 'Multi-input: a circle too*'
        $toggle.SetFocus(); Start-Sleep -Milliseconds 400
        $b = $toggle.Current.BoundingRectangle
        $x = [int]($b.Right - 26 * $scale); $y = [int]($b.Y + $b.Height / 2 - 14 * $scale)
        # The item shows focus too, as the toggle makes it focusable, so the circle is told from the row 40 to its left.
        $away = [int]($x - 40 * $scale)
        Key '+{TAB}' 300
        Key '{TAB}' 450
        Shot 'focus-toggle-multi-input'
        Check 'a toggle in a multi-input item shows its circle by the handle' ((IsFocused $toggle) -and (Pixel $x $y) -ne (Pixel $away $y)) "$(Pixel $away $y), then $(Pixel $x $y)"
    }

    Section 'ion-item: touch' {
        Open 'ion-item'
        $x, $y = Centre (Named $CT::Button 'Button with detail')
        Tap $x $y
        $name = (All $CT::Button | ForEach-Object { $_.Current.Name } | Where-Object { $_ -like 'Clicks:*' }) | Select-Object -First 1
        Check 'a touch tap counts once' ($name -eq 'Clicks: 1') $name
    }

    # Headless tests run the bars on a test clock; this is the real one. The indeterminate bars and the buffer's dots move,
    # so two frames of the bars a moment apart differ; and a new value eases in.
    Section 'ion-progress-bar: on the real clock' {
        Open 'ion-progress-bar'
        Away
        function Grab($x, $y, $wd, $ht) {
            $bmp = New-Object Drawing.Bitmap ([int]$wd), ([int]$ht)
            $g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen([int]$x, [int]$y, 0, 0, $bmp.Size); $g.Dispose(); $bmp
        }
        $w = $win.Current.BoundingRectangle
        $rtl = (Named $CT::Text 'Right to left').Current.BoundingRectangle
        $top = [int]($w.Y + 80 * $scale)
        $ht = [int]($rtl.Y - $top)
        $a = Grab $w.X $top $w.Width $ht
        Start-Sleep -Milliseconds 300
        $b = Grab $w.X $top $w.Width $ht
        $diff = 0
        for ($y = 0; $y -lt $ht; $y += 2) { for ($x = 0; $x -lt [int]$w.Width; $x += 3) { if ($a.GetPixel($x, $y).ToArgb() -ne $b.GetPixel($x, $y).ToArgb()) { $diff++ } } }
        $a.Dispose(); $b.Dispose()
        Check 'the bars move on their own' ($diff -gt 40) "$diff sampled pixels differ"

        $ease = (Named $CT::Text 'Changes ease*').Current.BoundingRectangle
        $vx, $vy = Centre (Named $CT::Button 'Value')
        $by = [int](($ease.Bottom + ($vy - 22 * $scale)) / 2)
        $bx = [int]($w.X + (16 + 0.3 * ($w.Width / $scale - 32)) * $scale)
        $before = Pixel $bx $by
        Click $vx $vy
        Start-Sleep -Milliseconds 500
        $after = [Drawing.Color]::FromArgb((Pixel $bx $by))
        Shot 'ion-progress-bar-value'
        Check 'a new value fills the bar to it' (($after.ToArgb() -ne $before) -and ($after.B -gt 180) -and ($after.R -lt 80)) ('{0:X8} from {1:X8}' -f $after.ToArgb(), $before)
    }

    # A chip is ion-activatable: hover for a mouse only, and a ripple from a press. Read from a pixel in the chip's padding,
    # left of its label.
    Section 'ion-chip' {
        Open 'ion-chip'
        Away
        Start-Sleep -Milliseconds 400
        function Inside($label) {
            $b = (Named $CT::Text $label).Current.BoundingRectangle
            if (-not $b -or $b.Width -le 0) { throw "No chip labelled $label" }
            [int]($b.X - 6 * $scale), [int]($b.Y + $b.Height / 2), [int]($b.X + $b.Width / 2)
        }
        $px, $py, $cx = Inside 'Default'
        $plain = Pixel $px $py

        Guard
        [void][RealInput]::SetCursorPos($cx, $py); Start-Sleep -Milliseconds 400
        $hover = Pixel $px $py
        Check 'a mouse over it shows the hover' ($hover -ne $plain) ('{0:X8}' -f $hover)
        Press; Start-Sleep -Milliseconds 250
        $pressed = Pixel $px $py
        Shot 'ion-chip-pressed'
        Release
        Check 'a press shows more than the hover' (($pressed -ne $hover) -and ($pressed -ne $plain)) ('{0:X8}' -f $pressed)
        Away
        Start-Sleep -Milliseconds 1200
        $gone = Pixel $px $py
        Check 'the ripple and the hover go after it' ($gone -eq $plain) ('{0:X8} against {1:X8}' -f $gone, $plain)

        # A touch tap shows the ripple. Not checked while held: with injected touch, nothing shows until the finger moves or
        # lifts, though Activatable lights up 100 ms after a press. Nor afterwards: Windows moves the cursor to the touch
        # point and, in about half the runs, promotes the touch to a mouse move a second later, which hovers the chip.
        TouchDown $cx $py; Start-Sleep -Milliseconds 120
        [RealInput]::TouchMove($cx, $py); Start-Sleep -Milliseconds 40
        TouchUp $cx $py
        $seen = $false
        for ($i = 0; $i -lt 12 -and -not $seen; $i++) { Start-Sleep -Milliseconds 50; $seen = (Pixel $px $py) -ne $plain }
        Check 'a touch tap shows the ripple' $seen
        Away
        Start-Sleep -Milliseconds 1500

        # Unlike the card, a chip has no ion-focusable: Ionic styles :host(:focus), so once an app makes it focusable, any
        # focus shows, a click's included, and a key doesn't clear it (measured in Chromium: clickPlainFocus, tabFocusAfterClick).
        $fx, $fy, $fcx = Inside 'Focusable'
        $unfocused = Pixel $fx $fy
        Click $fcx $fy
        Away
        Start-Sleep -Milliseconds 1200
        Shot 'ion-chip-after-click'
        $clicked = Pixel $fx $fy
        Check 'a click on a focusable chip shows its focus' ($clicked -ne $unfocused) ('{0:X8}' -f $clicked)
        Key 'a'
        Start-Sleep -Milliseconds 300
        $p1 = Pixel $fx $fy
        Check 'a letter key leaves it' (($p1 -eq $clicked) -and ($p1 -ne $unfocused)) ('{0:X8} against {1:X8}' -f $p1, $clicked)
        Key '{TAB}'
        Start-Sleep -Milliseconds 300
        $p2 = Pixel $fx $fy
        Check 'Tab away clears it' (($p2 -eq $unfocused) -and ($clicked -ne $unfocused)) ('{0:X8} against {1:X8}' -f $p2, $unfocused)
        Key '+{TAB}'
        Start-Sleep -Milliseconds 300
        Shot 'ion-chip-keyboard-focus'
        $p3 = Pixel $fx $fy
        Check 'and Shift+Tab back shows it' (($p3 -eq $clicked) -and ($p3 -ne $unfocused)) ('{0:X8} against {1:X8}' -f $p3, $clicked)
    }

    # The sample's knob is a sideways gesture on a track, in a content that scrolls: a sideways drag moves the knob and
    # leaves the page, and a drag up the track leaves the knob and scrolls the page, as a pan with direction x does in Ionic.
    Section 'gesture: sideways on a page that scrolls' {
        Open 'gesture'
        function Blue($x, $y) { $c = [Drawing.Color]::FromArgb((Pixel $x $y)); ($c.B -gt 180) -and ($c.R -lt 90) -and ($c.G -lt 150) }
        function RowY { (Named $CT::Text 'Row 5').Current.BoundingRectangle.Y }
        $w = $win.Current.BoundingRectangle
        $kx = [int]($w.X + 44 * $scale)   # the knob's centre: 16 of margin and half its 56
        $from = [int](Named $CT::Text 'Drag the knob*').Current.BoundingRectangle.Bottom
        $to = [int](Named $CT::Text 'Row 1').Current.BoundingRectangle.Y
        $ky = $null
        for ($y = $from; $y -lt $to -and -not $ky; $y += 2) { if (Blue $kx $y) { $ky = $y + [int](28 * $scale) } }
        if (-not $ky) { throw "The knob isn't between the status and the rows" }
        $rowY = RowY
        $move = [int](150 * $scale)

        Guard
        [void][RealInput]::SetCursorPos($kx, $ky); Start-Sleep -Milliseconds 150
        Press
        for ($i = 1; $i -le 15; $i++) { Start-Sleep -Milliseconds 16; [void][RealInput]::SetCursorPos(($kx + [int]($move * $i / 15)), ($ky + [int](4 * $i / 15))) }
        Start-Sleep -Milliseconds 80
        Release; Start-Sleep -Milliseconds 300
        Shot 'gesture-mouse-drag'
        Check 'a mouse drag sideways starts and ends the gesture' ([bool](FirstText 'Ended')) ((Texts | Select-Object -First 3) -join ' | ')
        Check 'the knob follows the mouse' ((Blue ($kx + $move) $ky) -and -not (Blue $kx $ky))
        Check 'the page stays put under the mouse' ((RowY) -eq $rowY) "$(RowY) against $rowY"

        $x0 = $kx + $move
        $back = [int](100 * $scale)
        TouchDown $x0 $ky
        for ($i = 1; $i -le 15; $i++) { Start-Sleep -Milliseconds 16; [RealInput]::TouchMove(($x0 - [int]($back * $i / 15)), $ky) }
        Start-Sleep -Milliseconds 80
        TouchUp ($x0 - $back) $ky; Start-Sleep -Milliseconds 300
        Shot 'gesture-touch-drag'
        $detail = FirstText 'delta *'
        Check 'a touch drag sideways ends the gesture, moving back' ((FirstText 'Ended') -and ($detail -like 'delta -*')) $detail
        Check 'the knob follows the finger' ((Blue ($x0 - $back) $ky) -and -not (Blue ($x0 + [int](20 * $scale)) $ky))
        Check 'the page stays put under the finger' ((RowY) -eq $rowY) "$(RowY) against $rowY"

        $kx2 = $x0 - $back
        Drag $kx2 $ky (-300)
        Start-Sleep -Milliseconds 1500
        Shot 'gesture-touch-up'
        Check 'a touch drag up the track scrolls the page' ((RowY) -lt ($rowY - 150)) "$(RowY) against $rowY"
        # Ionic's abortGesture calls notCaptured, with the detail at the moment the pan was detected.
        $up = FirstText 'delta *'
        Check 'and the gesture gives it up, calling NotCaptured' ((FirstText 'Not captured') -and ($up -like 'delta 0, -*')) "$((Texts | Select-Object -First 3) -join ' | ')"
    }

    # A button in a header's toolbar is still a native button and ion-activatable: a click and a touch tap each count once,
    # and a mouse over it shows md's hover, which goes when it leaves. The sample's Edit button reports in the footer.
    Section 'ion-toolbar: a button in the header' {
        Open 'ion-toolbar'
        Away
        Start-Sleep -Milliseconds 400
        $edit = Named $CT::Button 'Edit'
        $x, $y = Centre $edit
        $b = $edit.Current.BoundingRectangle
        # In the button's padding, left of its label.
        $hx = [int]($b.X + 3 * $scale)
        $plain = Pixel $hx $y

        Guard
        [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 400
        $hover = Pixel $hx $y
        Shot 'ion-toolbar-hover'
        Check 'a mouse over it shows the hover' ($hover -ne $plain) ('{0:X8} against {1:X8}' -f $hover, $plain)
        Press; Start-Sleep -Milliseconds 50; Release; Start-Sleep -Milliseconds 300
        Check 'a click counts once' ([bool](FirstText 'Edit tapped 1 time')) "$((Texts | Where-Object { $_ -like 'Edit tapped*' -or $_ -eq 'Footer' }) -join ' | ')"
        Away
        Start-Sleep -Milliseconds 1200
        $gone = Pixel $hx $y
        Check 'the hover and the ripple go once it leaves' ($gone -eq $plain) ('{0:X8} against {1:X8}' -f $gone, $plain)

        Tap $x $y
        Start-Sleep -Milliseconds 300
        Check 'a touch tap counts once' ([bool](FirstText 'Edit tapped 2 times')) "$((Texts | Where-Object { $_ -like 'Edit tapped*' }) -join ' | ')"
        Away
    }

    # The overlay system's test vehicle (#5): present with a real click, then Escape, a click on the backdrop, the backdrop that
    # can't dismiss, Tab staying inside, and two stacked. The status line says what each overlay was dismissed with.
    Section 'overlays: present, Escape, backdrop, focus trap, stacking' {
        Open 'overlays'
        function PresentWith($name) {
            $x, $y = Centre (Named $CT::Button $name)
            Click $x $y
            Start-Sleep -Milliseconds 500
        }
        $w = $win.Current.BoundingRectangle
        # Above the box, which is in the middle: the backdrop.
        $bx = [int]($w.X + 20 * $scale)
        $by = [int]($w.Y + $w.Height * 0.15)

        PresentWith 'Present an overlay'
        Shot 'overlays-presented'
        Check 'a click presents the overlay' ([bool](WaitForText 'Overlay 1 presented')) ((Texts | Select-Object -First 4) -join ' | ')
        Key '{ESC}' 600
        Check 'Escape dismisses it with the backdrop role' ([bool](WaitForText 'Overlay 1 dismissed, role backdrop')) (FirstText 'Overlay 1*')

        PresentWith 'Present an overlay'
        Click $bx $by
        Start-Sleep -Milliseconds 500
        Check 'a click on the backdrop dismisses it' ([bool](WaitForText 'Overlay 2 dismissed, role backdrop')) (FirstText 'Overlay 2*')

        PresentWith "Present one the backdrop can't dismiss"
        Click $bx $by
        Key '{ESC}' 600
        Check "the backdrop and Escape don't dismiss one that doesn't allow it" ([bool](FirstText 'Overlay 3 presented')) (FirstText 'Overlay 3*')
        1..4 | ForEach-Object { Key '{TAB}' 200 }
        # The box's buttons, or its text box: the page under it has no text box.
        $focused = $AE::FocusedElement.Current
        Check 'Tab stays inside the overlay' (($focused.Name -in @('Stack another', 'Dismiss')) -or ($focused.ControlType -eq $CT::Edit)) "$($focused.Name) $($focused.ControlType.ProgrammaticName)"
        Shot 'overlays-trapped'
        $x, $y = Centre (Named $CT::Button 'Dismiss')
        Click $x $y
        Start-Sleep -Milliseconds 500
        Check 'its own button dismisses it' ([bool](WaitForText 'Overlay 3 dismissed, role cancel')) (FirstText 'Overlay 3*')

        PresentWith 'Present an overlay'
        $x, $y = Centre (Named $CT::Button 'Stack another')
        Click $x $y
        Start-Sleep -Milliseconds 500
        Shot 'overlays-stacked'
        Check 'a second overlay stacks on the first' ([bool](WaitForText 'Overlay 5 presented')) ((Texts | Where-Object { $_ -like 'Overlay*' }) -join ' | ')
        Key '{ESC}' 600
        Key '{ESC}' 600
        Check 'Escape dismisses the top one, then the next' ([bool](WaitForText 'Overlay 4 dismissed, role backdrop')) (FirstText 'Overlay 4*')
        Away
    }

    # ion-modal (#42): an inline modal opened by its trigger with a real click, the focus trap, Escape, Back (Alt+Left), and
    # with a nested modal open, the nested one's button that closes the modal under it (whose own Close the full-screen nested
    # modal covers); one that CanDismiss holds until its box is ticked, tapped on the backdrop with a finger; and one made in code.
    # The status lines say what each was dismissed with: the nested modal has its own, as it goes at the same time.
    Section 'ion-modal: trigger, focus trap, Escape, back, backdrop, canDismiss' {
        Open 'ion-modal'
        function OpenWith($name) {
            $x, $y = Centre (Named $CT::Button $name)
            Click $x $y
            Start-Sleep -Milliseconds 600
        }

        OpenWith 'Open the modal'
        Shot 'modal-presented'
        Check 'a click on the trigger presents the modal' ([bool](FirstText 'Full screen on a phone*')) ((Texts | Select-Object -First 4) -join ' | ')
        1..5 | ForEach-Object { Key '{TAB}' 200 }
        $focused = $AE::FocusedElement.Current
        Check 'Tab stays inside the modal' (($focused.Name -in @('Close', 'Open a nested modal')) -or ($focused.ControlType -eq $CT::Edit)) "$($focused.Name) $($focused.ControlType.ProgrammaticName)"
        Key '{ESC}' 700
        Check 'Escape dismisses it with the backdrop role' ([bool](WaitForText 'TriggerModal dismissed, role backdrop')) (FirstText 'TriggerModal*')

        OpenWith 'Open the modal'
        Key '%{LEFT}' 700
        Check 'Back dismisses it, and it is back in the page' ([bool](WaitForText 'TriggerModal dismissed, role backdrop')) (FirstText 'TriggerModal*')

        OpenWith 'Open the modal'
        OpenWith 'Open a nested modal'
        Shot 'modal-nested'
        Key '{ESC}' 700
        Check 'Escape dismisses the nested one first' ([bool](WaitForText 'NestedModal dismissed, role backdrop')) (FirstText '*dismissed*')
        OpenWith 'Open a nested modal'
        $x, $y = Centre (Named $CT::Button 'Close the modal under this one')
        Click $x $y
        Start-Sleep -Milliseconds 700
        Check 'the nested modal closes the one under it' ([bool](WaitForText 'TriggerModal dismissed, role cancel')) ((Texts | Where-Object { $_ -like '*dismissed*' }) -join ' | ')
        Check 'and goes with it, parent-dismissed' ([bool](WaitForText 'NestedModal dismissed, role parent-dismissed')) (FirstText 'NestedModal*')
        Check 'leaving neither open' (-not (FirstText 'Closing the modal under this one*') -and -not (FirstText 'Full screen on a phone*')) ''

        # IsOpen opens the guarded dialog, 320 wide in the middle: a touch tap near the top left of the window is on the backdrop.
        $x, $y = Centre (Named $CT::Button 'IsOpen')
        Click $x $y
        Start-Sleep -Milliseconds 600
        Shot 'modal-guarded'
        $w = $win.Current.BoundingRectangle
        $bx = [int]($w.X + 20 * $scale)
        $by = [int]($w.Y + $w.Height * 0.12)
        Tap $bx $by
        Start-Sleep -Milliseconds 600
        Check 'CanDismiss holds it while the box is unticked' ([bool](FirstText 'CanDismiss asks first')) ''
        $x, $y = Centre (Named $CT::CheckBox 'Can be dismissed')
        Click $x $y
        Tap $bx $by
        Start-Sleep -Milliseconds 600
        Check 'a touch tap on the backdrop dismisses it once it can' ([bool](WaitForText 'GuardedModal dismissed, role backdrop')) (FirstText 'GuardedModal*')

        OpenWith 'Present a modal from code'
        $x, $y = Centre (Named $CT::Button 'Close')
        Click $x $y
        Start-Sleep -Milliseconds 600
        Check 'a modal made in code dismisses with its data' ([bool](WaitForText 'The modal from code was dismissed with closed, role cancel')) (FirstText 'The modal from code*')
        Away
    }

    # ion-modal's sheet (#42): breakpoints 0, 0.25, 0.5, 0.75 and 1, opening at 0.5. The page's line says where it is
    # (IonBreakpointDidChange). Real clicks on the handle cycle it; a real finger drags its header down and it settles at a
    # breakpoint, with its header where that breakpoint puts it; a mouse drag up takes it higher; a fast finger drag down closes it
    # with the gesture role. The sheet is 834 high, 10 below the window's top, so at a breakpoint b its top is 10 + (1 - b) * 834.
    Section 'ion-modal: the sheet' {
        Open 'ion-modal'
        $w = $win.Current.BoundingRectangle
        function SheetAt {
            $t = FirstText 'The sheet is*'
            if ($t -match 'at ([0-9.]+)$') { [double]$Matches[1] } else { -1 }
        }
        # The sheet's top in dips from the window's, from its title, centred in md's 56-high toolbar at the sheet's top.
        function SheetTop { $b = (Named $CT::Text 'Sheet').Current.BoundingRectangle; [math]::Round(($b.Y + $b.Height / 2 - $w.Y) / $scale - 28) }
        function Expected($b) { 10 + (1 - $b) * 834 }
        ClickOn (Named $CT::Button 'Open the sheet')
        Start-Sleep -Milliseconds 900
        Shot 'modal-sheet'
        Check 'the trigger opens the sheet at 0.5' ((SheetAt) -eq 0.5) (FirstText 'The sheet is*')
        Check 'with its top half way' ([math]::Abs((SheetTop) - (Expected 0.5)) -le 12) "top $(SheetTop), expected $(Expected 0.5)"

        $handle = Named $CT::Button 'Activate to adjust the size*'
        Check 'the handle is a button to automation' ([bool]$handle) ''
        $seen = @()
        foreach ($i in 1..4) {
            ClickOn (Named $CT::Button 'Activate to adjust the size*')
            Start-Sleep -Milliseconds 800
            $seen += SheetAt
        }
        Check 'clicks on the handle cycle 0.75, 1, 0.25, 0.5, never 0' (($seen -join ',') -eq '0.75,1,0.25,0.5') ($seen -join ',')

        # A slow finger drag down from 0.5 by 170, held still 200 ms before the lift, so that the speed the snap projects has
        # gone: 0.5 - 170 / 834 is 0.296, nearest 0.25.
        $tx, $ty = Centre (Named $CT::Text 'Sheet')
        TouchDown $tx $ty
        for ($i = 1; $i -le 20; $i++) { Start-Sleep -Milliseconds 16; [RealInput]::TouchMove($tx, [int]($ty + (Px 170) * $i / 20)) }
        TouchHold $tx ([int]($ty + (Px 170))) 200
        TouchUp $tx ([int]($ty + (Px 170)))
        Start-Sleep -Milliseconds 900
        Shot 'modal-sheet-dragged'
        $at = SheetAt
        Check 'a finger drag down settles it at a lower breakpoint' ($at -in @(0.25)) "at $at"
        Check 'where that breakpoint puts it' ([math]::Abs((SheetTop) - (Expected $at)) -le 12) "top $(SheetTop), expected $(Expected $at)"

        # A mouse drag up by most of the window takes it to the top.
        $tx, $ty = Centre (Named $CT::Text 'Sheet')
        MouseDrag $tx $ty 0 (Px (-560)) 20 16
        Start-Sleep -Milliseconds 900
        Check 'a mouse drag up takes it to 1' ((SheetAt) -eq 1) "at $(SheetAt)"
        Check 'at the top' ([math]::Abs((SheetTop) - (Expected 1)) -le 12) "top $(SheetTop), expected $(Expected 1)"

        # A fast finger drag down from the top, past the lowest breakpoint, closes it.
        $tx, $ty = Centre (Named $CT::Text 'Sheet')
        TouchDrag $tx $ty 0 (Px 700) 10 16
        Start-Sleep -Milliseconds 900
        Shot 'modal-sheet-closed'
        Check 'a fast drag down closes it with the gesture role' ([bool](WaitForText 'SheetModal dismissed, role gesture')) (FirstText 'SheetModal*')
        Check 'and the page says so' ((FirstText 'The sheet is*') -eq 'The sheet is closed') (FirstText 'The sheet is*')
        Away
    }

    # Ionic's item-swipe gesture (x, 5 px): released past half the options it rests open, 30 px past them it's a full swipe,
    # and pressing another sliding item closes the open one (canStart). The item's offset is read from its label's bounds,
    # which follow its transform; an option is in the tree only while its side is open.
    Section 'ion-item-sliding' {
        Open 'ion-item-sliding'
        $w = $win.Current.BoundingRectangle
        function Log { Texts | Where-Object { $_ -match '^(Clicked|Full swipe|Closed the|None was|Swipe an item)' } | Select-Object -First 1 }
        # How far the row's item has moved, in dips: negative with the end options showing.
        function Offset($label) { [math]::Round(((Named $CT::Text $label).Current.BoundingRectangle.X - $w.X) / $scale - 16) }
        function RowY($label) { $b = (Named $CT::Text $label).Current.BoundingRectangle; [int]($b.Y + $b.Height / 2) }
        $first = 'Options on both sides'
        $y1 = RowY $first

        TouchDrag ($w.X + (Px 300)) $y1 (Px (-150)) 0
        Start-Sleep -Milliseconds 700
        Shot 'ion-item-sliding-touch-open'
        $o = Offset $first
        Check 'a touch swipe left opens the end options' (($o -lt -100) -and (Named $CT::Button 'Favorite')) "offset $o"
        $fx, $fy = Centre (Named $CT::Button 'Favorite')
        Tap $fx $fy
        Check 'a tap on an option clicks it' ((Log) -eq 'Clicked Favorite') (Log)
        $lx, $ly = Centre (Named $CT::Text 'Clicked Favorite')
        Tap $lx $ly
        Start-Sleep -Milliseconds 600
        Check 'a tap outside any sliding item leaves it open, as in Ionic' ((Offset $first) -eq $o) "offset $(Offset $first)"
        Tap ($w.X + (Px 200)) (RowY 'Icons')
        Start-Sleep -Milliseconds 800
        Check 'a press on another sliding item closes it' ((Offset $first) -eq 0) "offset $(Offset $first)"

        MouseDrag ($w.X + (Px 100)) $y1 (Px 150) 0
        Start-Sleep -Milliseconds 700
        Shot 'ion-item-sliding-mouse-open'
        $o = Offset $first
        Check 'a mouse drag right opens the start options' (($o -gt 50) -and (Named $CT::Button 'Archive')) "offset $o"
        ClickOn (Named $CT::Button 'Close opened')
        Start-Sleep -Milliseconds 800
        Check 'CloseOpened() closes it' (((Log) -eq 'Closed the open item') -and ((Offset $first) -eq 0)) "$(Log), offset $(Offset $first)"

        TouchDrag ($w.X + (Px 370)) $y1 (Px (-330)) 0 25
        [void](WaitForText 'Full swipe*' 2)
        Shot 'ion-item-sliding-full-swipe'
        Check 'a full swipe raises IonSwipe on the end options' ((Log) -eq 'Full swipe to the End options') (Log)
        Check 'and leaves the item open' ((Offset $first) -lt -100) "offset $(Offset $first)"
        ClickOn (Named $CT::Button 'Close opened')
        Start-Sleep -Milliseconds 800

        $yd = RowY 'Disabled'
        TouchDrag ($w.X + (Px 300)) $yd (Px (-150)) 0
        Start-Sleep -Milliseconds 700
        Check "the disabled row doesn't slide" (((Offset 'Disabled') -eq 0) -and -not (Named $CT::Button 'Never')) "offset $(Offset 'Disabled')"
        Tap ($w.X + (Px 200)) $yd
        Check 'but its item still clicks' ((Log) -eq "Clicked the disabled row's item") (Log)

        $y2 = RowY 'Row 2'
        TouchDrag ($w.X + (Px 200)) $y2 0 (Px (-250))
        Start-Sleep -Milliseconds 1200
        Shot 'ion-item-sliding-scrolled'
        Check 'a drag up a sliding item scrolls the page' ((RowY 'Row 2') -lt ($y2 - (Px 150))) "$(RowY 'Row 2') against $y2"
        Check 'and leaves it closed' ((Offset 'Row 2') -eq 0) "offset $(Offset 'Row 2')"
    }

    # Ionic's reorder gesture (y, threshold 0) starts only on a handle in an enabled group; the finger's place in the group is
    # the new index, and within 60 px of the content's edge each move scrolls it 10 px. The page completes in ionReorderEnd.
    Section 'ion-reorder' {
        Open 'ion-reorder'
        $w = $win.Current.BoundingRectangle
        # Read once: where it's meant to be absent, a wait would only cost time.
        function Status { FirstText 'ionReorderEnd*' }
        function Top($label) { (Named $CT::Text $label).Current.BoundingRectangle.Y }
        # The handle at the end of a row, as the handles have no name of their own.
        function HandleOf($label) {
            $t = (Named $CT::Text $label).Current.BoundingRectangle
            $cy = $t.Y + $t.Height / 2
            Centre (All $CT::Image | Where-Object { $b = $_.Current.BoundingRectangle; ($b.X -gt $w.X + (Px 300)) -and ([math]::Abs($b.Y + $b.Height / 2 - $cy) -lt (Px 20)) } | Select-Object -First 1)
        }
        $row = 48

        $hx, $hy = HandleOf 'Item 1'
        TouchDrag $hx $hy 0 (Px (2 * $row + 10)) 20
        Start-Sleep -Milliseconds 500
        Shot 'ion-reorder-touch'
        Check 'a touch drag on a handle moves the item' (((WaitForText 'ionReorderEnd: from 0 to 2' 2) -eq 'ionReorderEnd: from 0 to 2') -and ((Top 'Item 1') -gt (Top 'Item 3'))) (Status)
        $hx, $hy = HandleOf 'Item 2'
        MouseDrag $hx $hy 0 (Px ($row + 10)) 20
        Start-Sleep -Milliseconds 500
        Check 'and so does a mouse drag' (((WaitForText 'ionReorderEnd: from 0 to 1' 2) -eq 'ionReorderEnd: from 0 to 1') -and ((Top 'Item 2') -gt (Top 'Item 3'))) (Status)

        Open 'ion-reorder'
        $bottom = (All $CT::Group | Where-Object { $_.Current.ClassName -eq 'AvonicContent' } | Select-Object -First 1).Current.BoundingRectangle.Bottom
        $hx, $hy = HandleOf 'Item 5'
        $statusY = Top 'Drag a handle.'
        $to = [int]($bottom - (Px 25))
        TouchDown $hx $hy
        for ($i = 1; $i -le 20; $i++) { Start-Sleep -Milliseconds 16; [RealInput]::TouchMove($hx, [int]($hy + ($to - $hy) * $i / 20)) }
        for ($i = 0; $i -lt 40; $i++) { Start-Sleep -Milliseconds 16; [RealInput]::TouchMove($hx, ($to - ($i % 2))) }
        # Lifted where it last was, and before reading anything: lifting elsewhere after a pause failed with 87.
        TouchUp $hx ($to - 1)
        Start-Sleep -Milliseconds 500
        Shot 'ion-reorder-auto-scroll'
        $scrolled = $statusY - (Top 'Drag a handle.')
        $end = WaitForText 'ionReorderEnd*' 2
        Check 'held near the bottom, the drag scrolls the page' ($scrolled -gt (Px 150)) "by $scrolled px"
        Check 'and the item goes further down' ($end -match '^ionReorderEnd: from 4 to (\d+)$' -and [int]$Matches[1] -gt 8) $end

        Open 'ion-reorder'
        $y0 = Top 'Item 1'
        TouchDrag ($w.X + (Px 120)) ($y0 + (Px 12)) 0 (Px (-150))
        Start-Sleep -Milliseconds 1200
        Check "a drag that doesn't start on a handle scrolls the page" (((Top 'Item 1') -lt ($y0 - (Px 100))) -and -not (Status)) "$(Top 'Item 1') against $y0, $(Status)"

        Open 'ion-reorder'
        $hx, $hy = HandleOf 'Item 1'
        $y0 = Top 'Item 1'
        ClickOn (Named $CT::Button 'Reorder enabled')
        Start-Sleep -Milliseconds 400
        Shot 'ion-reorder-off'
        $left = @(All $CT::Image | Where-Object { $_.Current.BoundingRectangle.X -gt $w.X + (Px 300) })
        Check 'turning reorder off hides the handles' ($left.Count -eq 0) "$($left.Count) left"
        TouchDrag $hx $hy 0 (Px (-150))
        Start-Sleep -Milliseconds 1200
        Check 'and a drag where a handle was scrolls instead' (((Top 'Item 1') -lt ($y0 - (Px 100))) -and -not (Status)) "$(Top 'Item 1') against $y0, $(Status)"
    }

    # md's native refresher: a pull from the top past 0.4 of it refreshes until the app completes (the page takes 2 s and adds a
    # row); a shorter one cancels; it starts only at the top; and Disabled turns it off. The page says each ionPullEnd.
    Section 'ion-refresher' {
        Open 'ion-refresher'
        $w = $win.Current.BoundingRectangle
        $content = (All $CT::Group | Where-Object { $_.Current.ClassName -eq 'AvonicContent' } | Select-Object -First 1).Current.BoundingRectangle
        $cx = [int]($w.X + $w.Width / 2)
        $iconArea = { Region ($cx - (Px 40)) $content.Y (Px 80) (Px 110) }
        function Top($label) { (Named $CT::Text $label).Current.BoundingRectangle.Y }
        $plain = & $iconArea

        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 250) 25
        Start-Sleep -Milliseconds 300
        $refreshing = WaitForText 'Refreshing*' 1
        Shot 'ion-refresher-refreshing'
        $spinning = Changed $plain (& $iconArea)
        Check 'a pull past the threshold refreshes' ([bool]$refreshing) (FirstText 'Pull*')
        Check 'with the spinner showing' ($spinning -gt 50) "$spinning sampled pixels differ"
        Check 'it completes, with a new row' ([bool](WaitForText 'Refreshed*' 4) -and (Named $CT::Text 'Item 21')) ((Texts | Select-Object -Last 1))
        Start-Sleep -Milliseconds 1000
        $after = Changed $plain (& $iconArea)
        Shot 'ion-refresher-done'
        Check 'and the spinner goes' ($after -lt 10) "$after sampled pixels differ"
        $plain.Dispose()

        # #167: no icon is left after any kind of cancel. Ionic's cancel() shows both icons for its 700 ms fallback, the pulling one
        # as wide as the content with its spinner at the start (x 9 to 33, from 3 above the content's top), and the refreshing one
        # below the middle. The spinners are looked for by their primary colour, as the pulling icon's white pill changes the
        # pixels at the start without its spinner, and the content's whole width is compared with before for anything left. Text can
        # have a few fringe pixels of the primary colour, so the counts are compared with the page's before anything happened.
        $strip = { Region $content.X $content.Y $content.Width (Px 110) }
        $start = { Region ($content.X + (Px 4)) $content.Y (Px 36) (Px 24) }
        $plainStrip = & $strip
        $plainBlue = [Pixels]::Primary($plainStrip)
        $plainStartBlue = PrimaryIn (& $start)
        $plainIconBlue = PrimaryIn (& $iconArea)

        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 80) 10
        Start-Sleep -Milliseconds 800
        Check 'a short pull snaps back and cancels' (((WaitForText 'Cancelled' 2) -eq 'Cancelled') -and -not (Named $CT::Text 'Item 22')) ((Texts | Select-Object -Last 1))
        $left = Changed $plainStrip (& $strip)
        $blue = PrimaryIn (& $strip)
        Check 'and leaves no icon' ($left -lt 10 -and $blue -le $plainBlue) "$left sampled pixels differ, $blue primary"

        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 250) 25
        Start-Sleep -Milliseconds 300
        $refreshing = WaitForText 'Refreshing*' 1
        ClickOn (Named $CT::Button 'Cancel the refresh')
        Start-Sleep -Milliseconds 250
        Shot 'ion-refresher-cancelling'
        $atStart = PrimaryIn (& $start)
        $inMiddle = PrimaryIn (& $iconArea)
        # Ionic shows the pulling icon too, as wide as the content with its spinner at the start; Avonic hides it (#167)
        Check 'Cancel during a refresh shows no pulling spinner at the start, a deviation from Ionic' ([bool]$refreshing -and $atStart -le $plainStartBlue + 5) "$atStart primary pixels sampled; $refreshing"
        Check 'and the refreshing spinner in the middle' ($inMiddle -gt $plainIconBlue + 5) "$inMiddle primary pixels sampled"
        Check 'then cancels' ((WaitForText 'Cancelled' 2) -eq 'Cancelled') ((Texts | Select-Object -Last 1))
        Start-Sleep -Milliseconds 1200
        Shot 'ion-refresher-cancelled'
        $left = Changed $plainStrip (& $strip)
        $blue = PrimaryIn (& $strip)
        Check 'and leaves no icon, and no row' ($left -lt 10 -and $blue -le $plainBlue -and -not (Named $CT::Text 'Item 22')) "$left sampled pixels differ, $blue primary"

        ClickOn (Named $CT::Button 'Cancel the refresh')
        Start-Sleep -Milliseconds 250
        $atStart = PrimaryIn (& $start)
        $inMiddle = PrimaryIn (& $iconArea)
        Check 'Cancel with no pull shows only the refreshing spinner, as Ionic' ($inMiddle -gt $plainIconBlue + 5 -and $atStart -le $plainStartBlue) "$inMiddle primary in the middle, $atStart at the start"
        Start-Sleep -Milliseconds 1200
        $left = Changed $plainStrip (& $strip)
        $blue = PrimaryIn (& $strip)
        Check 'and leaves no icon either' ($left -lt 10 -and $blue -le $plainBlue) "$left sampled pixels differ, $blue primary"
        $plainStrip.Dispose()

        [void][RealInput]::SetCursorPos($cx, ([int]($content.Y + $content.Height / 2))); Start-Sleep -Milliseconds 150
        Wheel 6
        $scrolledTop = Top 'Item 21'
        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 150) 15
        Start-Sleep -Milliseconds 1500
        Check 'a pull when scrolled down only scrolls' (((Top 'Item 21') -gt $scrolledTop + (Px 60)) -and -not (FirstText 'Refreshing*') -and -not (Named $CT::Text 'Item 22')) "$(Top 'Item 21') against $scrolledTop; $(Texts | Select-Object -Last 1)"

        ClickOn (Named $CT::Button 'Disabled')
        [void][RealInput]::SetCursorPos($cx, ([int]($content.Y + $content.Height / 2))); Start-Sleep -Milliseconds 150
        WheelUp 10
        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 250) 25
        Start-Sleep -Milliseconds 800
        Shot 'ion-refresher-disabled'
        Check 'Disabled stops it' ((-not (FirstText 'Refreshing*')) -and -not (Named $CT::Text 'Item 22')) ((Texts | Select-Object -Last 1))

        # #176: two of Ionic's bugs, fixed. C3: a pull that the cancel's end (700 ms) overtakes, held still past it and let go, left
        # Ionic's refresher off for good; here the next pull refreshes. C9: a refresh begun while cancelling was ended by the
        # cancel's end, as cancelled, while the app loaded; here it goes on until the page completes it, 2 s after it began.
        ClickOn (Named $CT::Button 'Disabled')
        Start-Sleep -Milliseconds 300
        ClickOn (Named $CT::Button 'Cancel the refresh')
        $px = $cx; $py = [int]($content.Y + (Px 40))
        TouchDown $px $py
        for ($i = 1; $i -le 10; $i++) { Start-Sleep -Milliseconds 16; [RealInput]::TouchMove($px, [int]($py + (Px 100) * $i / 10)) }
        TouchHold $px ([int]($py + (Px 100))) 1000
        TouchUp $px ([int]($py + (Px 100)))
        Start-Sleep -Milliseconds 800
        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 250) 25
        Start-Sleep -Milliseconds 300
        Check 'a pull the cancel''s end overtook leaves it on: the next pull refreshes (#176, C3)' ([bool](WaitForText 'Refreshing*' 1)) ((Texts | Select-Object -Last 1))
        Check 'and that refresh completes' ([bool](WaitForText 'Refreshed*' 4)) ((Texts | Select-Object -Last 1))
        Start-Sleep -Milliseconds 1000
        ClickOn (Named $CT::Button 'Cancel the refresh')
        TouchDrag $cx ($content.Y + (Px 40)) 0 (Px 250) 5
        Start-Sleep -Milliseconds 900
        Check 'a refresh begun while cancelling goes on past the cancel''s end (#176, C9)' ([bool](FirstText 'Refreshing*')) ((Texts | Select-Object -Last 1))
        Check 'until the page completes it' ([bool](WaitForText 'Refreshed*' 4)) ((Texts | Select-Object -Last 1))
        Start-Sleep -Milliseconds 1000
        Shot 'ion-refresher-after-cancels'
    }

    # The page says each ionChange. A wheel notch scrolls 100 px and snaps to the nearest option (Chromium: three rows of 34),
    # a tap on an option selects it, the focused column takes the arrows (a disabled option is skipped), and a touch drag
    # scrolls and snaps when it ends.
    Section 'ion-picker' {
        Open 'ion-picker'
        $cols = @(All $CT::Slider | Where-Object { $_.Current.ClassName -eq 'AvonicPickerColumn' })
        $colours, $numbers = $cols[0], $cols[1]
        function Said($change) { [bool](WaitForText "ionChange: $change" 2) }
        function Status { FirstText 'ionChange:*' }
        function Centred($name, $column = $colours) {
            $c = $column.Current.BoundingRectangle
            $o = (Named $CT::Button $name).Current.BoundingRectangle
            [math]::Abs(($o.Y + $o.Height / 2) - ($c.Y + $c.Height / 2)) -le (Px 3)
        }
        $x, $y = Centre $colours

        Guard
        [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 150
        Wheel 1
        Start-Sleep -Milliseconds 400
        Shot 'ion-picker-wheel'
        Check 'a wheel notch down settles three rows on, as in Chromium' ((Said 'Violet') -and (Centred 'Violet')) (Status)
        WheelUp 1
        Start-Sleep -Milliseconds 400
        Check 'and a notch up comes back' ((Said 'Green') -and (Centred 'Green')) (Status)

        $ox, $oy = Centre (Named $CT::Button 'Orange')
        Tap $ox $oy
        Start-Sleep -Milliseconds 600
        Check 'a tap on an option selects it and centres it' ((Said 'Orange') -and (Centred 'Orange')) (Status)

        Click $x $y
        Check 'a click focuses the column' (IsFocused $colours) "$($AE::FocusedElement.Current.ClassName)"
        Key '{DOWN}' 600
        Check 'Down moves on one, past the disabled option' (Said 'Green') (Status)
        Shot 'ion-picker-keys'
        Key '{UP}' 600
        Check 'Up moves back' ((Said 'Orange') -and (Centred 'Orange')) (Status)

        $nx, $ny = Centre $numbers
        TouchDrag $nx $ny 0 (Px (-100)) 15
        # Avalonia's inertia goes on for a second or two after the finger lifts, and the value comes 250 ms after it stops.
        $lifted = Get-Date
        do { Start-Sleep -Milliseconds 100; $now = Status } while ($now -notmatch '^ionChange: \d+$' -and ((Get-Date) - $lifted).TotalSeconds -lt 4)
        "        ionChange $([math]::Round(((Get-Date) - $lifted).TotalSeconds, 1)) s after the finger lifted"
        $snapped = $false
        if ($now -match '^ionChange: (\d+)$') {
            $snapped = ([int]$Matches[1] -gt 5) -and (Centred $Matches[1] $numbers)
        }
        Shot 'ion-picker-touch'
        Check 'a touch drag up scrolls the numbers and snaps' $snapped $now
    }

    # Ionic's clear button clears and keeps the focus, md's cancel button (an arrow, in place of the search icon while focused)
    # cancels and blurs, and Escape clears, as Chromium's search input does. The last searchbar logs its events, debounced.
    Section 'ion-searchbar' {
        Open 'ion-searchbar'
        $edit = @(All $CT::Edit | Where-Object { $_.Current.Name -eq 'search text' })[-1]
        $e = $edit.Current.BoundingRectangle
        $iy = [int]($e.Y + $e.Height / 2)
        $icon = { Region $e.X ($e.Y + (Px 5)) (Px 45) ($e.Height - (Px 10)) }
        function Log { @((Texts | Where-Object { $_ -match '^ion(Input|Change|Clear|Cancel)' } | Select-Object -First 1) -split "`n") }
        $clearX = [int]($e.Right - (Px 24))
        $cancelX = [int]($e.X + (Px 20))

        $plain = & $icon
        ClickOn $edit
        Start-Sleep -Milliseconds 300
        Check 'a click focuses it' (IsFocused $edit)
        $focused = & $icon
        Shot 'ion-searchbar-focused'
        Check 'focus shows the cancel button in place of the search icon' ((Changed $plain $focused) -gt 10)
        Key 'abc' 700
        Check 'typing sets its value' ((Value $edit) -eq 'abc') (Value $edit)
        $inputs = @(Log | Where-Object { $_ -like 'ionInput:*' })
        Check 'and IonInput comes once, after the debounce' (($inputs.Count -eq 1) -and ($inputs[0] -eq 'ionInput: abc')) ((Log) -join ' | ')

        Click $clearX $iy
        Start-Sleep -Milliseconds 500
        Check 'a click on the clear button clears it' (((Value $edit) -eq '') -and ((Log) -contains 'ionClear')) "'$(Value $edit)', $((Log) -join ' | ')"
        Check 'and keeps the focus' (IsFocused $edit) "$($AE::FocusedElement.Current.ClassName)"
        Key 'de' 300
        Tap $clearX $iy
        Start-Sleep -Milliseconds 300
        Check 'a touch tap on it clears too, keeping the focus' (((Value $edit) -eq '') -and (IsFocused $edit)) "'$(Value $edit)'"
        Key 'fg' 300
        Key '{ESC}' 400
        Check 'Escape clears it' ((Value $edit) -eq '') "'$(Value $edit)'"

        Key 'hi' 300
        Click $cancelX $iy
        Start-Sleep -Milliseconds 500
        Shot 'ion-searchbar-cancelled'
        Check 'the cancel button cancels and clears' (((Log) -contains 'ionCancel') -and ((Value $edit) -eq '')) "'$(Value $edit)', $((Log) -join ' | ')"
        Check 'and takes the focus away' (-not (IsFocused $edit))
        Away
        Start-Sleep -Milliseconds 300
        Check 'and the search icon is back' ((Changed $plain (& $icon)) -lt 5)
        $plain.Dispose()
    }

    Section 'ion-textarea' {
        Open 'ion-textarea'
        $grow = Named $CT::Edit 'Auto grow'
        $h0 = $grow.Current.BoundingRectangle.Height
        ClickOn $grow
        Check 'a click focuses it' (IsFocused $grow)
        Key 'one{ENTER}two{ENTER}three{ENTER}four' 500
        $v = Value $grow
        $lines = @($v -split "`r?`n")
        Check 'Enter makes a new line' (($lines.Count -eq 4) -and ($lines[3] -eq 'four')) ($v -replace "`r", '\r' -replace "`n", '\n')
        $h1 = (Named $CT::Edit 'Auto grow').Current.BoundingRectangle.Height
        Shot 'ion-textarea-auto-grow'
        Check 'auto grow grows by the two lines more than its rows' ($h1 -ge $h0 + (Px 30)) "$h0 to $h1"

        $c = Named $CT::Edit 'Comment, at least 10 characters'
        $cb = $c.Current.BoundingRectangle
        $counter = { Region ($cb.Right - (Px 70)) ($cb.Bottom + (Px 2)) (Px 70) (Px 24) }
        $empty = & $counter
        ClickOn $c
        Key 'hello' 400
        Check 'the counter counts' ([bool](FirstText 'The counter shows 5 / 200')) (FirstText 'The counter shows*')
        Check 'and shows it' ((Changed $empty (& $counter)) -gt 5)
        $empty.Dispose()

        $w = $win.Current.BoundingRectangle
        [void][RealInput]::SetCursorPos(($w.X + (Px 6)), ([int]($w.Y + $w.Height / 2))); Start-Sleep -Milliseconds 150
        Wheel 3
        $clear = Named $CT::Edit 'Clear on edit'
        ClickOn $clear
        Key 'x' 300
        Check 'with clear on edit the first key clears it' ((Value $clear) -eq 'x') "'$(Value $clear)'"
        Key 'y' 300
        Check 'and the next one types' ((Value $clear) -eq 'xy') "'$(Value $clear)'"
        Shot 'ion-textarea-typed'
    }

    Section 'ion-input-otp' {
        Open 'ion-input-otp'
        $code = Named $CT::Group 'One-time password input'
        function Box($n) { $code.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::NameProperty, "Input $n of 4")) | Select-Object -First 1 }
        function Boxes { (1..4 | ForEach-Object { $b = Box $_; if ($b) { Value $b } else { '-' } }) -join ',' }
        function Status { Texts | Where-Object { $_ -match '^ion(Complete|Change): ' } | Select-Object -First 1 }

        ClickOn (Box 1)
        Key '12' 300
        Check 'typing fills a box and moves on' (((Boxes) -like '1,2,*') -and (IsFocused (Box 3))) "$(Boxes), focus $($AE::FocusedElement.Current.Name)"
        Key '{BACKSPACE}' 300
        Check 'Backspace in an empty box goes back and deletes there' (((Boxes) -like '1,,*' -or (Boxes) -like '1,-*') -and (IsFocused (Box 2))) "$(Boxes), focus $($AE::FocusedElement.Current.Name)"
        Key '234' 300
        Shot 'ion-input-otp-complete'
        Check 'the last box raises IonComplete' ((Status) -eq 'ionComplete: 1234') (Status)

        # The user's clipboard is put back afterwards; anything but plain text isn't touched, and the check is skipped.
        $data = [Windows.Forms.Clipboard]::GetDataObject()
        $formats = @(if ($data) { $data.GetFormats() })
        $plainText = @($formats | Where-Object { $_ -notin 'Text', 'UnicodeText', 'System.String', 'OEMText', 'Locale' }).Count -eq 0
        if (-not $plainText) { "  skip  a paste fills the boxes: the clipboard holds $($formats -join ', '), which this won't replace" }
        else {
            $saved = if ([Windows.Forms.Clipboard]::ContainsText()) { [Windows.Forms.Clipboard]::GetText() } else { $null }
            try {
                [Windows.Forms.Clipboard]::SetText('5678')
                Key '^v' 100
                # The paste reads the clipboard asynchronously: put the user's back only once it has.
                $until = (Get-Date).AddSeconds(3)
                while ((Boxes) -ne '5,6,7,8' -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
            }
            finally { if ($null -ne $saved) { [Windows.Forms.Clipboard]::SetText($saved) } else { [Windows.Forms.Clipboard]::Clear() } }
            Check 'a paste fills the boxes' (((Boxes) -eq '5,6,7,8') -and ((Status) -eq 'ionComplete: 5678')) "$(Boxes), $(Status)"
        }
        Key '{TAB}' 400
        Check 'leaving it raises IonChange' ((Status) -like 'ionChange: *') (Status)
    }

    # ion-alert (#39): one in the page opened by its trigger with a real click, Tab staying inside, Escape; a radio alert made in
    # code, a pick and OK; a text alert whose Save handler returns false while the name is empty, Enter in a field doing nothing
    # (as in Ionic, which has no form), and Enter on Save submitting; IsOpen with BackdropDismiss off. The status line says what
    # each was dismissed with. Only what's on top is aimed at: a click lands on the overlay that covers the page.
    Section 'ion-alert' {
        Open 'ion-alert'
        function OpenWith($name) {
            ClickOn (Named $CT::Button $name)
            Start-Sleep -Milliseconds 500
        }
        function Status { FirstText '*dismissed with*' }

        OpenWith 'Open the alert'
        Shot 'alert-presented'
        Check 'a click on the trigger presents the alert' ([bool](FirstText 'This is an alert!')) ((Texts | Select-Object -First 6) -join ' | ')
        1..6 | ForEach-Object { Key '{TAB}' 200 }
        $focused = $AE::FocusedElement.Current
        Check 'Tab stays inside the alert' ($focused.Name -in @('Cancel', 'OK', 'Alert Important message')) "$($focused.Name) $($focused.ControlType.ProgrammaticName)"
        Key '{ESC}' 600
        Check 'Escape dismisses it with the backdrop role' ([bool](WaitForText 'BasicAlert dismissed with nothing, role backdrop')) (Status)

        OpenWith 'Pick a color'
        Shot 'alert-radios'
        ClickOn (Named $CT::RadioButton 'Red')
        ClickOn (Named $CT::Button 'OK')
        Start-Sleep -Milliseconds 400
        Check 'a radio picked and OK return its value' ([bool](WaitForText 'Color dismissed with {values: "red"}, role none')) (Status)

        OpenWith 'Enter your name'
        ClickOn (Named $CT::Button 'Save')
        Check 'a handler returning false keeps it open' (([bool](FirstText "Save kept it open*")) -and [bool](Named $CT::Button 'Save')) (FirstText 'Save kept*')
        ClickOn (Named $CT::Edit 'Name')
        Key 'Ann' 300
        Key '{ENTER}' 500
        Check 'Enter in a text field does nothing' ([bool](Named $CT::Button 'Save')) (Status)
        # Nickname, Age, the textarea, Cancel, then Save.
        1..5 | ForEach-Object { Key '{TAB}' 200 }
        Check 'Tab reaches Save' ($AE::FocusedElement.Current.Name -eq 'Save') $AE::FocusedElement.Current.Name
        Shot 'alert-inputs'
        Key '{ENTER}' 600
        Check 'Enter on Save submits the text' ([bool](WaitForText 'Name dismissed with {values: {name: "Ann"*saved: True}, role none')) (Status)

        ClickOn (Named $CT::Button 'IsOpen')
        Start-Sleep -Milliseconds 500
        Shot 'alert-three'
        Key '{ESC}' 500
        Check 'BackdropDismiss off: Escape leaves it open' ([bool](Named $CT::Button 'Update')) (Status)
        ClickOn (Named $CT::Button 'Update')
        Start-Sleep -Milliseconds 400
        Check 'a button of the IsOpen alert dismisses it' ([bool](WaitForText 'ThreeAlert dismissed with {values: null}, role none')) (Status)
        Away
    }

    # ion-action-sheet (#40): the page's sheet opened by its trigger with a real click, a button dismissing it with its data and role,
    # a handler returning false keeping one open, Cancel, Escape and a tap on the backdrop dismissing with cancel and backdrop, a radio
    # sheet as ion-select builds one, and IsOpen with BackdropDismiss off. The status line says what each was dismissed with, and each
    # check waits for a line that differs from the one before, so that it sees the input arrive. Only what's on top is aimed at.
    Section 'ion-action-sheet' {
        Open 'ion-action-sheet'
        function OpenWith($name) {
            ClickOn (Named $CT::Button $name)
            Start-Sleep -Milliseconds 700
        }
        function Status { FirstText '*dismissed with*' }

        OpenWith 'Open the action sheet'
        Shot 'action-sheet-presented'
        Check 'a click on the trigger presents the sheet, named by its header' ([bool]($win.FindFirst([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Albums')))) -and [bool](Named $CT::Button 'Favorite')) ((Texts | Select-Object -First 6) -join ' | ')
        ClickOn (Named $CT::Button 'Share')
        Check 'a button dismisses it with its data and no role' ([bool](WaitForText 'BasicSheet dismissed with share, role none')) (Status)

        OpenWith 'Open the action sheet'
        ClickOn (Named $CT::Button 'Delete')
        Check 'a destructive button dismisses it with its data and role' ([bool](WaitForText 'BasicSheet dismissed with delete, role destructive')) (Status)

        OpenWith 'A handler that says no'
        Shot 'action-sheet-keep-open'
        ClickOn (Named $CT::Button 'Not yet')
        Start-Sleep -Milliseconds 600
        Check 'a handler returning false keeps it open' (([bool](FirstText 'Not yet kept it open')) -and [bool](Named $CT::Button 'Done')) (FirstText 'Not yet*')
        ClickOn (Named $CT::Button 'Cancel')
        Check 'Cancel dismisses it with the cancel role' ([bool](WaitForText 'KeepOpen dismissed with nothing, role cancel')) (Status)

        OpenWith 'Open the action sheet'
        Key '{ESC}' 700
        Check 'Escape dismisses it with the backdrop role' ([bool](WaitForText 'BasicSheet dismissed with nothing, role backdrop')) (Status)

        OpenWith 'Pick a fruit'
        Shot 'action-sheet-radios'
        $banana = Named $CT::RadioButton 'Banana'
        $checked = $banana -and ($banana.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState -eq 'On')
        Check 'the checked radio is Banana' $checked
        ClickOn (Named $CT::RadioButton 'Cherry')
        Check 'a radio picked dismisses it with its data' ([bool](WaitForText 'Fruit dismissed with cherry, role none')) (Status)

        # The backdrop: near the top of the window, above the sheet, which is at the bottom.
        OpenWith 'Open the action sheet'
        $w = $win.Current.BoundingRectangle
        Click ([int]($w.X + $w.Width / 2)) ([int]($w.Y + $w.Height * 0.15))
        Check 'a tap on the backdrop dismisses it with the backdrop role' ([bool](WaitForText 'BasicSheet dismissed with nothing, role backdrop')) (Status)

        ClickOn (Named $CT::Button 'IsOpen')
        Start-Sleep -Milliseconds 700
        Shot 'action-sheet-isopen'
        Key '{ESC}' 600
        Check 'BackdropDismiss off: Escape leaves it open' ([bool](Named $CT::Button 'Archive')) (Status)
        ClickOn (Named $CT::Button 'Close')
        Check 'its cancel button dismisses the IsOpen sheet' ([bool](WaitForText 'IsOpenSheet dismissed with nothing, role cancel')) (Status)
        Away
    }

    # ion-popover (#43): the menu below its button from a real click, the arrow keys through its items (the disabled Delete
    # skipped), ArrowRight on More opening the submenu with focus in it, ArrowLeft closing it alone, Escape, a click on an item
    # (dismissOnSelect) and on the backdrop; a hover trigger after 100 ms; a right click opening the context menu at the pointer.
    # The status line says what each was dismissed with. Only what's on top is aimed at: a click lands on the overlay over the page.
    Section 'ion-popover' {
        Open 'ion-popover'
        $w = $win.Current.BoundingRectangle
        function PopStatus { FirstText '*dismissed*' }
        function OpenMenu {
            ClickOn (Named $CT::Button 'Open the menu')
            Start-Sleep -Milliseconds 600
        }
        # The backdrop: the window's bottom right, below everything the page's popovers put there.
        function Backdrop { Click ([int]($w.Right - 10 * $scale)) ([int]($w.Bottom - 10 * $scale)); Start-Sleep -Milliseconds 400 }

        OpenMenu
        Shot 'popover-menu'
        $trigger = (Named $CT::Button 'Open the menu').Current.BoundingRectangle
        $copy = (Named $CT::Button 'Copy').Current.BoundingRectangle
        Check 'a click on the trigger presents the menu below it, at its left' (($copy.X - $trigger.X) -ge -2 -and ($copy.X - $trigger.X) -le 2 -and ($copy.Y - $trigger.Bottom) -ge 0 -and ($copy.Y - $trigger.Bottom) -le (Px 12)) "trigger $trigger, Copy $copy"
        Key '{DOWN}' 200
        Key '{DOWN}' 200
        Check 'ArrowDown twice from the popover focuses the second item' (IsFocused (Named $CT::Button 'Paste')) $AE::FocusedElement.Current.Name
        Key '{END}' 200
        Check 'End skips the disabled last item' (IsFocused (Named $CT::Button 'More')) $AE::FocusedElement.Current.Name
        Key '{RIGHT}' 700
        Shot 'popover-submenu'
        Check 'ArrowRight on More opens the submenu and focuses its first item' (IsFocused (Named $CT::Button 'Share')) $AE::FocusedElement.Current.Name
        Key '{LEFT}' 600
        Check 'ArrowLeft closes the submenu alone' ([bool](WaitForText 'SubmenuPopover dismissed, role none')) (PopStatus)
        Check 'and focus is back on More' (IsFocused (Named $CT::Button 'More')) $AE::FocusedElement.Current.Name
        Key '{ESC}' 600
        Check 'Escape dismisses the menu with the backdrop role' ([bool](WaitForText 'MenuPopover dismissed, role backdrop')) (PopStatus)

        OpenMenu
        ClickOn (Named $CT::Button 'Paste')
        Start-Sleep -Milliseconds 500
        Check 'a click on an item dismisses it (dismissOnSelect), with no role' ([bool](WaitForText 'MenuPopover dismissed, role none')) (PopStatus)
        # The pointer rests where Paste was, over the hover trigger once the menu has gone, which opens the hover popover (as
        # Chromium's mouse events after a layout change would): move away, and close it if it opened.
        Away
        if (FirstText 'Opened by hovering*') { Key '{ESC}' 600 }
        OpenMenu
        Backdrop
        Check 'a click on the backdrop dismisses it' ([bool](WaitForText 'MenuPopover dismissed, role backdrop')) (PopStatus)

        $x, $y = Centre (Named $CT::Button 'Hover over me')
        Guard; Within $x $y
        [void][RealInput]::SetCursorPos($x, $y)
        Start-Sleep -Milliseconds 600
        Shot 'popover-hover'
        Check 'resting on the hover trigger presents its popover' ([bool](FirstText 'Opened by hovering*')) ((Texts | Select-Object -First 6) -join ' | ')
        Backdrop
        Check 'and its backdrop dismisses it' ([bool](WaitForText 'HoverPopover dismissed, role backdrop')) (PopStatus)

        # A right click 30 dips into the area, where the 250-wide menu fits without being pushed in from the right.
        $area = (Named $CT::Text 'Right-click or long-press here').Current.BoundingRectangle
        $cx = [int]($w.X + 46 * $scale); $cy = [int]($area.Y + $area.Height / 2)
        Guard; Within $cx $cy
        [void][RealInput]::SetCursorPos($cx, $cy); Start-Sleep -Milliseconds 120
        [RealInput]::RightDown(); Start-Sleep -Milliseconds 50; [RealInput]::RightUp(); Start-Sleep -Milliseconds 600
        Shot 'popover-context'
        $cut = Named $CT::Button 'Cut'
        $cb = if ($cut) { $cut.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'a right click opens the context menu at the pointer' ($cut -and [math]::Abs($cb.X - $cx) -le (Px 2) -and ($cb.Y - $cy) -ge (Px 8) -and ($cb.Y - $cy) -le (Px 11)) "click $cx, $cy; Cut $cb"
        Key '{ESC}' 500
        Away
    }

    # ion-select (#45): each interface from a real click on its select, named by its label and its text as a screen reader reads
    # it: the alert's radio and OK, Escape as a cancel, the action sheet's radio, the popover's radio by a click and then by the
    # keys (ArrowDown moves focus and chooses nothing, Enter chooses), the modal's radio, and the multiple popover's checkboxes,
    # which leave it open. The status line says what each chose. Only what's on top is aimed at: each interface covers the page,
    # or sits over the rows below its select, and every click is on one of its own options.
    Section 'ion-select' {
        Open 'ion-select'
        function SelStatus { FirstText '*Select: *' }
        function OpenSelect($name) {
            ClickOn (Named $CT::Button $name)
            Start-Sleep -Milliseconds 800
        }

        OpenSelect 'Alert, Pick one'
        Shot 'select-alert'
        Check 'a click on the select presents its alert of radios' ([bool](Named $CT::RadioButton 'Banana')) ((Texts | Select-Object -First 6) -join ' | ')
        ClickOn (Named $CT::RadioButton 'Banana')
        Start-Sleep -Milliseconds 200
        ClickOn (Named $CT::Button 'OK')
        Check 'a radio and OK set the value' ([bool](WaitForText 'AlertSelect: banana')) (SelStatus)
        Start-Sleep -Milliseconds 500
        Check 'the select is named by its label and its text now' ([bool](Named $CT::Button 'Alert, Banana'))

        OpenSelect 'Alert, Banana'
        Key '{ESC}' 700
        Check 'Escape on the alert is a cancel' ([bool](WaitForText 'AlertSelect: cancelled')) (SelStatus)

        OpenSelect 'Action sheet, Pick one'
        Shot 'select-action-sheet'
        ClickOn (Named $CT::RadioButton 'Grape')
        Check 'a radio of the action sheet sets the value' ([bool](WaitForText 'SheetSelect: grape')) (SelStatus)
        Start-Sleep -Milliseconds 500

        OpenSelect 'Popover, Pick one'
        Shot 'select-popover'
        $popover = Named $CT::Button 'Popover, Pick one'
        $expanded = $popover -and ($popover.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Current.ExpandCollapseState -eq 'Expanded')
        Check 'the select says it is expanded while its popover is open' $expanded
        ClickOn (Named $CT::RadioButton 'Apple')
        Check 'a radio of the popover sets the value and dismisses it' ([bool](WaitForText 'PopoverSelect: apple')) (SelStatus)
        Start-Sleep -Milliseconds 500

        OpenSelect 'Popover, Apple'
        Check 'the chosen option has focus when the popover opens' (IsFocused (Named $CT::RadioButton 'Apple')) $AE::FocusedElement.Current.Name
        Key '{DOWN}' 300
        Check 'ArrowDown moves focus to Banana' (IsFocused (Named $CT::RadioButton 'Banana')) $AE::FocusedElement.Current.Name
        Check 'and chooses nothing' ([bool](FirstText 'PopoverSelect: apple')) (SelStatus)
        Key '{ENTER}' 700
        Check 'Enter chooses Banana and dismisses' ([bool](WaitForText 'PopoverSelect: banana')) (SelStatus)
        Start-Sleep -Milliseconds 300

        OpenSelect 'Modal, Pick one'
        Shot 'select-modal'
        Check 'the modal has the header from its interface options' ([bool](FirstText 'Fruits')) ((Texts | Select-Object -First 6) -join ' | ')
        ClickOn (Named $CT::RadioButton 'Grape')
        Check 'a radio of the modal sets the value' ([bool](WaitForText 'ModalSelect: grape')) (SelStatus)
        Start-Sleep -Milliseconds 600

        OpenSelect 'Several, popover, Pick some'
        Shot 'select-popover-multiple'
        ClickOn (Named $CT::CheckBox 'Apple')
        Check 'a checkbox sets the values' ([bool](WaitForText 'MultiplePopoverSelect: apple')) (SelStatus)
        ClickOn (Named $CT::CheckBox 'Grape')
        Check 'and a second adds to them, the popover still open' ([bool](WaitForText 'MultiplePopoverSelect: apple, grape')) (SelStatus)
        Key '{ESC}' 700

        $disabled = Named $CT::Button 'Disabled, Apple'
        Check 'the disabled select is disabled to automation' ($disabled -and -not $disabled.Current.IsEnabled)
        Away
    }

    # ion-menu (#44): the start menu from a real click on its menu button (named `menu`), closed by a click on the backdrop, by
    # Escape, by a toggle in it (Outbox), by Alt+Left (the menu's back at 99, over the shell's 0, so the page stays), and opened and
    # closed by touch swipes from the window's left edge; the end menu from its own menu button (named `End menu`) and closed by the
    # toggle in it; and the start menu's button hidden while the menu is disabled. The status line says how each opened and closed.
    # Only what's on top is aimed at: while a menu is open the backdrop covers the page, so every click then is on the menu or the
    # backdrop.
    Section 'ion-menu' {
        # FindAll tried once more on UIA's E_FAIL (#254, AllRetryingOnce): the check after the touch swipe searches while the open
        # menu's backdrop leaves the tree; a Windows 10 VM met it in 5 runs of 5 there, 2026-12-01.
        function All($type) { AllRetryingOnce $type }
        Open 'ion-menu'
        $w = $win.Current.BoundingRectangle
        function MenuStatus { Texts | Where-Object { $_ -cmatch '^(Start|End)Menu ' } | Select-Object -First 1 }
        $midY = [int]($w.Y + $w.Height / 2)
        # The backdrop: the window's right, beyond the 304-wide start menu, half way down.
        function Backdrop { Click ([int]($w.Right - 30 * $scale)) $midY; Start-Sleep -Milliseconds 500 }
        function OpenStart {
            ClickOn (Named $CT::Button 'menu')
            Check 'and the start menu opens' ([bool](WaitForText 'StartMenu open')) (MenuStatus)
            Start-Sleep -Milliseconds 200
        }

        OpenStart
        Shot 'menu-start'
        $inbox = Named $CT::Button 'Inbox'
        $ib = if ($inbox) { $inbox.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'its items are at the left, within 304' ($inbox -and $ib.X -ge $w.X -and $ib.Right -le ($w.X + (Px 306))) "window $w, Inbox $ib"
        Backdrop
        Check 'a click on the backdrop closes it with the backdrop role' ([bool](WaitForText 'StartMenu closed, role backdrop')) (MenuStatus)

        OpenStart
        Key '{ESC}' 600
        Check 'Escape closes it with the backdrop role' ([bool](WaitForText 'StartMenu closed, role backdrop')) (MenuStatus)

        OpenStart
        ClickOn (Named $CT::Button 'Outbox')
        Start-Sleep -Milliseconds 500
        Check 'a click on an item in a toggle closes it, with no role' ([bool](WaitForText 'StartMenu closed, role none')) (MenuStatus)

        # A swipe from 6 dips in from the left edge, well within maxEdgeStart's 50, then one back from the open menu.
        TouchDrag ([int]($w.X + 6 * $scale)) $midY (Px 220) 0 15 16
        Check 'a touch swipe from the left edge opens it' ([bool](WaitForText 'StartMenu open')) (MenuStatus)
        Start-Sleep -Milliseconds 300
        Shot 'menu-swiped'
        TouchDrag ([int]($w.X + 280 * $scale)) $midY (- (Px 220)) 0 15 16
        Check 'and a swipe back closes it with the gesture role' ([bool](WaitForText 'StartMenu closed, role gesture')) (MenuStatus)
        Start-Sleep -Milliseconds 300

        OpenStart
        Fore
        Key '%{LEFT}' 600
        Check 'Alt+Left (back) closes the open menu, with no role' ([bool](WaitForText 'StartMenu closed, role none')) (MenuStatus)
        Check 'and the page stays' ([bool](Named $CT::Button 'Back'))

        ClickOn (Named $CT::Button 'End menu')
        Check 'the end menu opens from its own button' ([bool](WaitForText 'EndMenu open')) (MenuStatus)
        Start-Sleep -Milliseconds 200
        Shot 'menu-end'
        $close = Named $CT::Button 'Close the end menu'
        $cb = if ($close) { $close.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'its content is at the right' ($close -and $cb.X -ge ($w.Right - (Px 306))) "window $w, Close $cb"
        ClickOn $close
        Start-Sleep -Milliseconds 500
        Check 'the toggle in it closes it' ([bool](WaitForText 'EndMenu closed, role none')) (MenuStatus)

        # Disabling the start menu hides its button (autoHide); enabling it shows it again.
        ClickOn (Named $CT::Button 'Enabled*')
        Start-Sleep -Milliseconds 400
        $button = Named $CT::Button 'menu'
        Check 'the start menu disabled hides its button' (-not $button -or $button.Current.IsOffscreen -or $button.Current.BoundingRectangle.IsEmpty)
        ClickOn (Named $CT::Button 'Enabled*')
        Start-Sleep -Milliseconds 400
        $button = Named $CT::Button 'menu'
        Check 'and enabled shows it again' ($button -and -not $button.Current.BoundingRectangle.IsEmpty)
        Away
    }

    # ion-split-pane (#78): the page opens with When="xs", so the side menu is beside the main content in the 390-wide window, 270
    # wide with its border, and the main content's menu button (named `menu`) is hidden; a real click on the side's `md` radio hides
    # the side (390 is under 768), so the menu button shows and opens the side as an ordinary overlay menu, 304 wide; a click on `xs`
    # in that open menu shows the side again, closing the menu; the `Disabled` toggle hides it, and in the menu opened again, turns it
    # back on. The status line, from IonSplitPaneVisible, says which. The radios and the toggle are in the side menu, so every click
    # is on what's on top: the side, the open menu, or the main content's toolbar. Not yet run.
    Section 'ion-split-pane' {
        Open 'ion-split-pane'
        $w = $win.Current.BoundingRectangle
        function PaneStatus { FirstText 'Side pane *' }
        function MenuButton { All $CT::Button | Where-Object { $_.Current.Name -eq 'menu' -and -not $_.Current.IsOffscreen -and -not $_.Current.BoundingRectangle.IsEmpty } | Select-Object -First 1 }
        function Radio($like) { Named $CT::RadioButton $like }

        Check 'it opens with the side shown' ([bool](WaitForText 'Side pane shown')) (PaneStatus)
        Shot 'split-pane-shown'
        $inbox = Named $CT::Button 'Inbox'
        $ib = if ($inbox) { $inbox.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the side is at the left, within 270' ($inbox -and $ib.X -ge $w.X -and $ib.Right -le ($w.X + (Px 271))) "window $w, Inbox $ib"
        $title = Named $CT::Text 'Main'
        $tb = if ($title) { $title.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the main content is beside it, from 270' ($title -and $tb.X -ge ($w.X + (Px 270))) "window $w, Main $tb"
        Check 'and its menu button is hidden' (-not (MenuButton))

        ClickOn (Radio 'md:*')
        Check 'md hides the side in a 390-wide window' ([bool](WaitForText 'Side pane hidden*')) (PaneStatus)
        Start-Sleep -Milliseconds 300
        Shot 'split-pane-hidden'
        $button = MenuButton
        $bb = if ($button) { $button.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'and the menu button shows, at the left of the main content' ($button -and $bb.X -lt ($w.X + (Px 60))) "window $w, menu $bb"

        ClickOn $button
        Start-Sleep -Milliseconds 600
        $xs = Radio 'xs:*'
        $xb = if ($xs) { $xs.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the menu button opens the side as an ordinary menu, 304 wide' ($xs -and -not $xb.IsEmpty -and $xb.Right -le ($w.X + (Px 305))) "window $w, xs $xb"
        Shot 'split-pane-menu-open'
        ClickOn $xs
        Check 'xs in the open menu shows the side again' ([bool](WaitForText 'Side pane shown')) (PaneStatus)
        Start-Sleep -Milliseconds 400
        Check 'and the menu button hides' (-not (MenuButton))

        ClickOn (Named $CT::Button 'Disabled*')
        Check 'Disabled hides the side' ([bool](WaitForText 'Side pane hidden*')) (PaneStatus)
        Start-Sleep -Milliseconds 300
        $button = MenuButton
        Check 'and the menu button shows' ([bool]$button)
        ClickOn $button
        Start-Sleep -Milliseconds 600
        ClickOn (Named $CT::Button 'Disabled*')
        Check 'turned off in the open menu, the side shows again' ([bool](WaitForText 'Side pane shown')) (PaneStatus)
        Start-Sleep -Milliseconds 400
        Shot 'split-pane-enabled-again'
        Check 'and the menu button hides' (-not (MenuButton))
        Away
    }

    # ion-toast (#38): the page's toast from its trigger with a real click, at the bottom, which doesn't block the page (a click on
    # a page button beside it shows a top toast) or take Escape; its icon-only and cancel buttons by their names; a handler returning
    # false keeping one open; real touch swipes dismissing a middle and a stacked toast with the gesture role; and a duration's
    # timeout. The status line says what each was dismissed with; each check waits for a line that differs from the one before.
    # Only what's on top is aimed at: the toasts never cover the page buttons clicked here. Durations are 0 but the last, 2 s.
    Section 'ion-toast' {
        # FindAll tried once more on UIA's E_FAIL (#254, AllRetryingOnce): a dismissed toast leaves the tree while the next search runs.
        function All($type) { AllRetryingOnce $type }
        Open 'ion-toast'
        $w = $win.Current.BoundingRectangle
        function ToastStatus { FirstText '*dismissed with role*' }
        function ShowWith($name) {
            ClickOn (Named $CT::Button $name)
            Start-Sleep -Milliseconds 700
        }

        ShowWith 'Show the bottom toast'
        Shot 'toast-bottom'
        $hide = Named $CT::Button 'Hide toast'
        $hb = if ($hide) { $hide.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        # The bottom quarter, not a fixed gap: in the phone-sized window the message wraps to three lines, and the button sits
        # centred in the taller toast, 57 px above the window's bottom at 1.25.
        Check 'a click on the trigger presents the toast, with its buttons, at the bottom' ($hide -and [bool](Named $CT::Button 'Undo save') -and $hb.Top -gt ($w.Top + 0.75 * $w.Height) -and $hb.Bottom -le $w.Bottom) "window $w, Hide toast $hb"
        Key '{ESC}' 600
        Check 'Escape leaves a toast' ([bool](Named $CT::Button 'Hide toast'))

        ShowWith 'Show a top toast'
        Shot 'toast-top-and-bottom'
        $close = Named $CT::Button 'Close the top toast'
        $cb = if ($close) { $close.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the page under a toast still takes a click: a top toast, its icon-only button named by aria-label' ($close -and ($cb.Y - $w.Y) -le (Px 120)) "window $w, close $cb"
        ClickOn $close
        Check 'the icon-only cancel button dismisses it with the cancel role' ([bool](WaitForText 'TopToast dismissed with role cancel')) (ToastStatus)
        ClickOn (Named $CT::Button 'Hide toast')
        Check 'the bottom toast is still there, and its cancel button dismisses it' ([bool](WaitForText 'BottomToast dismissed with role cancel')) (ToastStatus)

        ShowWith 'Show the bottom toast'
        ClickOn (Named $CT::Button 'Undo save')
        Check 'a button with no role dismisses it with none' ([bool](WaitForText 'BottomToast dismissed with role none')) (ToastStatus)

        ShowWith 'Show a danger toast'
        Shot 'toast-danger'
        ClickOn (Named $CT::Button 'Retry upload')
        Start-Sleep -Milliseconds 500
        Check 'a handler returning false keeps it open' (([bool](FirstText 'Retry upload pressed 1 time*')) -and [bool](Named $CT::Button 'Retry upload')) (FirstText 'Retry upload*')
        ClickOn (Named $CT::Button 'Retry upload')
        Check 'the next press dismisses it with its role' ([bool](WaitForText 'DangerToast dismissed with role retry')) (ToastStatus)

        # A touch swipe up from the middle toast's button, which the wrapper's gesture takes from the button past 10 px.
        ShowWith 'Show a middle toast'
        Shot 'toast-middle'
        $x, $y = Centre (Named $CT::Button 'Middle done')
        TouchDrag $x $y 0 (- (Px 300)) 20 16
        Check 'a swipe up dismisses the middle toast with the gesture role' ([bool](WaitForText 'MiddleToast dismissed with role gesture')) (ToastStatus)

        ClickOn (Named $CT::Button 'Swipeable toast open')
        Start-Sleep -Milliseconds 700
        Shot 'toast-stacked'
        $got = Named $CT::Button 'Got it, thanks'
        Check 'IsOpen presents the stacked toast' ([bool]$got)
        $x, $y = Centre $got
        TouchDrag $x ($y - (Px 30)) 0 (Px 120) 15 16
        Check 'a swipe down dismisses it with the gesture role' ([bool](WaitForText 'SwipeToast dismissed with role gesture')) (ToastStatus)

        ShowWith 'Show a toast for two seconds'
        Check 'a duration dismisses it by itself with the timeout role' ([bool](WaitForText 'TimedToast dismissed with role timeout' 6)) (ToastStatus)
        Away
    }

    # ion-loading (#41): loadings made in code from real clicks, each found by its message, which names it (aria-labelledby), and
    # centred in the window, checked by region; Escape and a click on the backdrop dismissing those with BackdropDismiss, with the
    # backdrop role; with no backdrop, a click on a page button under it reaching the transparent backdrop, not the button; IsOpen;
    # and the page's loading from its trigger, which Escape leaves (BackdropDismiss off) and its two-second duration dismisses with no
    # role. The status line says what each was dismissed with, a different line each time, which each check waits for. Only what's on
    # top is aimed at: the backdrop covers the page while a loading is up, and every click is inside the window.
    Section 'ion-loading' {
        Open 'ion-loading'
        $w = $win.Current.BoundingRectangle
        function LoadStatus { FirstText '*dismissed with role*' }
        function ShowLoading($name) {
            ClickOn (Named $CT::Button $name)
            Start-Sleep -Milliseconds 600
        }
        function Loading($message) {
            $win.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
                (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $message)))
        }
        # The backdrop: the window's top centre, below the title bar and above the loading, which is in the middle.
        function Backdrop { Click ([int]($w.X + $w.Width / 2)) ([int]($w.Y + $w.Height * 0.15)); Start-Sleep -Milliseconds 400 }

        ShowLoading 'Show until a tap outside'
        Shot 'loading-dismissable'
        $l = Loading 'Tap outside to close'
        $lb = if ($l) { $l.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        $cy = $lb.Top + $lb.Height / 2
        Check 'a loading made in code is presented, named by its message, in the middle of the window' ($l -and $cy -gt ($w.Top + 0.3 * $w.Height) -and $cy -lt ($w.Top + 0.7 * $w.Height)) "window $w, loading $lb"
        Key '{ESC}' 600
        Check 'Escape dismisses one with BackdropDismiss, with the backdrop role' ([bool](WaitForText 'Dismissable dismissed with role backdrop')) (LoadStatus)

        ShowLoading 'Show with no spinner'
        Check 'one with no spinner is presented' ([bool](Loading 'Please wait...'))
        Backdrop
        Check 'a click on the backdrop dismisses it with the backdrop role' ([bool](WaitForText 'NoSpinner dismissed with role backdrop')) (LoadStatus)

        # The transparent backdrop still covers the page: a click where a page button is reaches the backdrop, not the button. The
        # button is one above the loading, which covers the buttons beside it in the phone-sized window.
        $under = Named $CT::Button 'Show until a tap outside'
        ShowLoading 'Show with no backdrop'
        Shot 'loading-no-backdrop'
        ClickOn $under
        Check 'with no backdrop, a click on a page button under it dismisses the loading, and the button gets nothing' (([bool](WaitForText 'NoBackdrop dismissed with role backdrop')) -and -not (Loading 'Tap outside to close')) (LoadStatus)

        ShowLoading 'Show in custom colours'
        Shot 'loading-custom'
        Check 'the custom-coloured one is presented' ([bool](Loading 'Custom colours'))
        Backdrop
        Check 'and dismissed by the backdrop' ([bool](WaitForText 'Custom dismissed with role backdrop')) (LoadStatus)

        ClickOn (Named $CT::Button 'Loading IsOpen')
        Start-Sleep -Milliseconds 600
        Shot 'loading-isopen'
        Check 'IsOpen presents the page''s loading' ([bool](Loading 'Opened by IsOpen'))
        Backdrop
        Check 'a click on the backdrop dismisses it, and the page sets IsOpen back' ([bool](WaitForText 'IsOpenLoading dismissed with role backdrop')) (LoadStatus)

        ShowLoading 'Show a loading for two seconds'
        Shot 'loading-timed'
        Key '{ESC}' 300
        Check 'the trigger presents the page''s loading, and Escape leaves it (BackdropDismiss off)' ([bool](Loading 'Loading...')) (LoadStatus)
        Check 'its duration dismisses it by itself with no role' ([bool](WaitForText 'TimedLoading dismissed with role none' 6)) (LoadStatus)
        Away
    }

    # ion-datetime (#46): the page's first datetime, a calendar and a time with value 2023-06-15T13:47:00, so that every date checked
    # here is pinned (the today ring follows the real clock, and no check reads it). A real click on a day confirms at once; the next
    # button scrolls to July; the keyboard moves from the focused day and Enter selects; the time button's popover takes a click on an
    # hour, and Escape closes it; a touch swipe on the calendar moves to the next month. Then the datetime with default buttons: Done
    # with no change confirms its value, and a day then Cancel cancels. The status line says each ionChange and ionCancel. Days are
    # found by their accessible names ("Tuesday, June 20"), the first in the page being the first datetime's; buttons by their
    # distinctive names. Only what's on top is aimed at: the time popover covers part of the calendar, so nothing under it is clicked
    # while it's open. Positions are checked by regions, not fixed gaps, as text may wrap in the phone-sized window.
    Section 'ion-datetime' {
        Open 'ion-datetime'
        $w = $win.Current.BoundingRectangle
        function DtStatus { FirstText '*ionChange*' }
        function Said($text) { [bool](WaitForText $text 3) }
        # The month's name is in the month-year button, whose accessible name is "Show year picker" (as Ionic's aria-label), so a
        # month is seen by its days: the calendar keeps the months either side of the one shown, off to the sides, out of the window.
        function DayShown($name) {
            $d = Named $CT::Button $name
            if (-not $d) { return $false }
            $r = $d.Current.BoundingRectangle
            ($r.Left + $r.Width / 2) -gt $w.Left -and ($r.Left + $r.Width / 2) -lt $w.Right
        }
        # An hour in the time popover's wheel, wholly in the window: those far from the value are scrolled out of the wheel.
        function HourShown($n) {
            All $CT::Button | Where-Object { $_.Current.Name -eq $n -and $_.Current.BoundingRectangle.Top -gt $tb.Top -and
                $_.Current.BoundingRectangle.Bottom -lt $w.Bottom } | Select-Object -First 1
        }

        $day = Named $CT::Button 'Tuesday, June 20'
        Check 'the first calendar shows June 2023, its value''s month' ((DayShown 'Tuesday, June 20') -and -not (DayShown 'Monday, July 3')) "window $w"
        ClickOn $day
        Check 'a click on a day confirms it at once, with the time kept' (Said 'DateTimeGrid ionChange: 2023-06-20T13:47:00') (DtStatus)
        Shot 'datetime-clicked'

        ClickOn (Named $CT::Button 'Next month')
        Start-Sleep -Milliseconds 800
        Check 'the next button scrolls to July' ((DayShown 'Monday, July 3') -and -not (DayShown 'Tuesday, June 20')) "window $w"
        Shot 'datetime-july'

        ClickOn (Named $CT::Button 'Monday, July 3')
        Check 'a day in July' (Said 'DateTimeGrid ionChange: 2023-07-03T13:47:00') (DtStatus)
        Key '{RIGHT}' 400
        Key '{ENTER}' 400
        Check 'Right moves the focus a day, and Enter selects it' (Said 'DateTimeGrid ionChange: 2023-07-04T13:47:00') (DtStatus)

        $time = Named $CT::Button '1:47 PM'
        $tb = if ($time) { $time.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the time button shows the time, at the end of its row' ($time -and $tb.Right -gt ($w.X + $w.Width / 2)) "window $w, time $tb"
        ClickOn $time
        Start-Sleep -Milliseconds 700
        Shot 'datetime-time-popover'
        $hour = HourShown '2'
        Check 'its popover opens under the button, with the hours' ($hour -ne $null) "time $tb"
        if ($hour) { ClickOn $hour }
        Check 'an hour chosen in the popover confirms it' (Said 'DateTimeGrid ionChange: 2023-07-04T14:47:00') (DtStatus)
        Key '{ESC}' 600
        Check 'Escape closes the popover' (-not (HourShown '2'))

        # A swipe left on the calendar's middle row moves to August, 50 ms after the scroll rests. It starts at the row's right end, so
        # that the drag ends inside the window wherever the window is on the screen.
        $mid = Named $CT::Button 'Saturday, July 15'
        if ($mid) {
            $x, $y = Centre $mid
            TouchDrag $x $y (- (Px 250)) 0 15 16
            Start-Sleep -Milliseconds 800
        }
        Shot 'datetime-swiped'
        Check 'a touch swipe left moves the calendar to August' ((DayShown 'Wednesday, August 16') -and -not (DayShown 'Wednesday, July 12')) "window $w"

        # The datetime with the default buttons, below: the page scrolled by a wheel over the status line, which isn't a calendar.
        $status = FirstText '*ionChange*'
        $sx, $sy = Centre (Named $CT::Text $status)
        Guard
        [void][RealInput]::SetCursorPos($sx, $sy); Start-Sleep -Milliseconds 150
        Wheel 4
        $done = Named $CT::Button 'Done date'
        $db = if ($done) { $done.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the default buttons are in view' ($done -and $db.Top -gt $w.Top -and $db.Bottom -lt $w.Bottom) "window $w, done $db"
        Shot 'datetime-buttons'
        ClickOn $done
        Check 'Done with no change confirms the value' (Said 'WithButtons ionChange: 2023-06-15T13:47:00') (DtStatus)
        ClickOn (Named $CT::Button 'Wednesday, June 21')
        ClickOn (Named $CT::Button 'Cancel date')
        Check 'a day then Cancel raises ionCancel' (Said 'WithButtons ionCancel') (FirstText 'WithButtons*')
        Away
    }

    # ion-datetime's single grid (#248, #258), not Ionic's: the first datetime on the page drawn as one grid of 42 days, by the
    # page's toggle at the end, which a TogglePattern flips without scrolling to it. A change of month fades the days (90 ms out, 210
    # ms in), so each check waits 700 ms. The month's name isn't in automation (the month-year button is named "Show year picker"),
    # so a month is seen by its days, as in the section above. Only the first datetime's days are counted: the day buttons between
    # its month-year button and its time button. A grid has only its month's days, where the scrolled calendar has three months'
    # (about 91), so the count also tells the rendering apart.
    Section 'ion-datetime: the single grid' {
        Open 'ion-datetime'
        $toggle = Named $CT::Button 'Single grid calendar*'
        if (-not $toggle) { throw 'The page has no single grid toggle' }
        function SetGrid($on) {
            $pattern = $toggle.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
            if (($pattern.Current.ToggleState -eq 'On') -ne $on) { $pattern.Toggle(); Start-Sleep -Milliseconds 700 }
            # The toggle brings itself into view at the page's end: the page's scroller back to the top, where the first datetime is,
            # through its ScrollPattern, as a wheel in the middle of the page would turn a picker's wheel.
            $el = $toggle
            while ($el -and -not ($el.GetSupportedPatterns() -contains [Windows.Automation.ScrollPattern]::Pattern)) { $el = [Windows.Automation.TreeWalker]::ControlViewWalker.GetParent($el) }
            if (-not $el) { throw 'The toggle is in no scroller' }
            $el.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern).SetScrollPercent(-1, 0); Start-Sleep -Milliseconds 400
        }
        function GridDays {
            $top = (Named $CT::Button 'Show year picker').Current.BoundingRectangle.Bottom
            $bottom = (Named $CT::Button '1:47 PM').Current.BoundingRectangle.Top
            @(All $CT::Button | Where-Object {
                $box = $_.Current.BoundingRectangle
                $_.Current.Name -match '^[A-Z][a-z]+day, [A-Z][a-z]+ \d{1,2}$' -and ($box.Top + $box.Height / 2) -gt $top -and ($box.Top + $box.Height / 2) -lt $bottom
            })
        }
        function GridDay($name) { GridDays | Where-Object { $_.Current.Name -eq $name } | Select-Object -First 1 }
        function Shows($heading, $days, $day) {
            $all = GridDays
            # $heading names the month for the reader; the days are what's checked.
            $all.Count -eq $days -and [bool]($all | Where-Object { $_.Current.Name -eq $day })
        }
        function Seen { $all = GridDays; "$($all.Count) days, from $($all[0].Current.Name)" }

        $scrolledDays = (GridDays).Count
        SetGrid $true
        Check 'the toggle draws June 2023 as one grid of its 30 days' (Shows 'June 2023' 30 'Tuesday, June 20') "$(Seen), $scrolledDays before"
        Shot 'datetime-grid'

        # The buttons: a frame mid-fade for the eye, then July. The pixel counts are a note, as the frame's timing is the OS's.
        $next = Named $CT::Button 'Next month'
        $gx, $gy = Centre (GridDay 'Thursday, June 15')
        $rx = $gx - (Px 150); $ry = $gy - (Px 60)
        $before = Region $rx $ry (Px 300) (Px 120)
        $nx, $ny = Centre $next
        Guard; Within $nx $ny
        [void][RealInput]::SetCursorPos($nx, $ny); Start-Sleep -Milliseconds 120
        Press; Start-Sleep -Milliseconds 50; Release
        Start-Sleep -Milliseconds 60
        $mid = Region $rx $ry (Px 300) (Px 120)
        Shot 'datetime-grid-fading'
        Start-Sleep -Milliseconds 700
        $after = Region $rx $ry (Px 300) (Px 120)
        "  note  about 60 ms into the fade the days differ from June's in $([Pixels]::Differ($before, $mid)) pixels and from July's in $([Pixels]::Differ($after, $mid)) (both above 0: a fade caught)"
        $before.Dispose(); $mid.Dispose(); $after.Dispose()
        Check 'Next fades to July, its 31 days' (Shows 'July 2023' 31 'Saturday, July 1') (Seen)
        ClickOn (Named $CT::Button 'Previous month')
        Start-Sleep -Milliseconds 700
        Check 'Previous fades back to June' (Shows 'June 2023' 30 'Tuesday, June 20') (Seen)
        ClickOn $next
        Start-Sleep -Milliseconds 700

        # The swipe: a touch drag left from the middle row, past 50 px, goes to the next month once it ends; a mouse drag right, back.
        $sx, $sy = Centre (GridDay 'Saturday, July 15')
        TouchDrag $sx $sy (- (Px 200)) 0 15 16
        Start-Sleep -Milliseconds 700
        Shot 'datetime-grid-swiped'
        Check 'a touch swipe left changes to August' (Shows 'August 2023' 31 'Wednesday, August 16') (Seen)
        $sx, $sy = Centre (GridDay 'Tuesday, August 15')
        MouseDrag ($sx - (Px 100)) $sy (Px 200) 0 15 16
        Start-Sleep -Milliseconds 700
        Check 'a mouse drag right changes back to July' (Shows 'July 2023' 31 'Saturday, July 15') (Seen)
        # Short and slow: 30 px over half a second, neither far enough nor a flick.
        $sx, $sy = Centre (GridDay 'Saturday, July 15')
        TouchDrag $sx $sy (- (Px 30)) 0 15 33
        Start-Sleep -Milliseconds 700
        Check 'a short slow drag leaves July' (Shows 'July 2023' 31 'Saturday, July 15') (Seen)
        Check 'a swipe selects no day' (-not (WaitForText 'DateTimeGrid ionChange*' 1)) (FirstText '*ionChange*')

        # The keys: a day clicked, then PageDown to August and Up back to July, each faded, the key's day focused once the days show.
        ClickOn (GridDay 'Monday, July 3')
        Check 'a click on a day of the grid confirms it' ([bool](WaitForText 'DateTimeGrid ionChange: 2023-07-03T13:47:00' 3)) (FirstText '*ionChange*')
        Key '{PGDN}' 700
        Check 'PageDown fades to August' (Shows 'August 2023' 31 'Thursday, August 3') (Seen)
        Check 'with August 3 focused' (IsFocused (GridDay 'Thursday, August 3')) "focused: $($AE::FocusedElement.Current.Name)"
        Key '{UP}' 700
        $day27 = GridDay 'Thursday, July 27'
        Check 'Up from August 3 fades back to July' (Shows 'July 2023' 31 'Thursday, July 27') (Seen)
        Check 'with July 27 focused' (IsFocused $day27) "focused: $($AE::FocusedElement.Current.Name)"
        Shot 'datetime-grid-key'
        # The ring is on July 27 once the days show: Right moves it within the month, at once, and the cell changes.
        $b = $day27.Current.BoundingRectangle
        $ring = Region $b.X $b.Y $b.Width $b.Height
        Key '{RIGHT}' 300
        $moved = Changed $ring (Region $b.X $b.Y $b.Width $b.Height)
        $ring.Dispose()
        Check 'the focused day''s ring shows after the fade, and goes with the focus' ($moved -gt 0) "$moved pixels"
        Check 'Right moves the focus to July 28, with no fade' ((IsFocused (GridDay 'Friday, July 28')) -and (Shows 'July 2023' 31 'Friday, July 28')) "focused: $($AE::FocusedElement.Current.Name)"
        Key '{ENTER}' 400
        Check 'Enter selects July 28' ([bool](WaitForText 'DateTimeGrid ionChange: 2023-07-28T13:47:00' 3)) (FirstText '*ionChange*')

        SetGrid $false
        Check 'the toggle off brings back the scrolled months, at July' ((GridDays).Count -gt 80 -and (GridDay 'Saturday, July 15')) (Seen)
        Away
    }

    # ion-datetime's months either side (#248, spike B): the scrolled calendar makes the days of the months either side of the one
    # shown when they're first needed, or a few frames after it's drawn, where Ionic makes all three at once. Whichever made them, a
    # month scrolled into view has its days. The first datetime's calendar is scrolled by its own ScrollPattern, found from a day of
    # June up to its scroller, with no input: halfway to July, July's first days are in the window (not a month change: the scroll
    # doesn't rest lined up); all the way, it rests on July, which becomes the month shown; then back to June, and on to May by the
    # previous button. Months are seen by their days (the month-year button's name is "Show year picker").
    Section 'ion-datetime: the months either side' {
        Open 'ion-datetime'
        $w = $win.Current.BoundingRectangle
        function DayShown($name) {
            $d = Named $CT::Button $name
            if (-not $d) { return $false }
            $r = $d.Current.BoundingRectangle
            ($r.Left + $r.Width / 2) -gt $w.Left -and ($r.Left + $r.Width / 2) -lt $w.Right
        }
        $june20 = Named $CT::Button 'Tuesday, June 20'
        if (-not $june20) { throw 'The first calendar shows no June 20' }
        $cal = $june20
        # The raw view, and the first scroller that scrolls across: the page's own scroller is the first in the control view.
        function ScrollsAcross($el) { ($el.GetSupportedPatterns() -contains [Windows.Automation.ScrollPattern]::Pattern) -and $el.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern).Current.HorizontallyScrollable }
        while ($cal -and -not (ScrollsAcross $cal)) { $cal = [Windows.Automation.TreeWalker]::RawViewWalker.GetParent($cal) }
        if (-not $cal) { throw 'June 20 is in no scroller' }
        $scroll = $cal.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
        Check 'the calendar scrolls across, a month in view, the middle of three' ($scroll.Current.HorizontallyScrollable -and [math]::Abs($scroll.Current.HorizontalViewSize - 100 / 3) -lt 1 -and [math]::Abs($scroll.Current.HorizontalScrollPercent - 50) -lt 1) "view $($scroll.Current.HorizontalViewSize)%, at $($scroll.Current.HorizontalScrollPercent)%"

        $scroll.SetScrollPercent(75, [Windows.Automation.ScrollPattern]::NoScroll); Start-Sleep -Milliseconds 300
        Shot 'datetime-halfway'
        Check 'halfway to July, its first days are drawn in the window, beside June''s last' ((DayShown 'Monday, July 3') -and (DayShown 'Friday, June 30') -and -not (DayShown 'Tuesday, June 20')) "window $w, at $($scroll.Current.HorizontalScrollPercent)%"
        $scroll.SetScrollPercent(100, [Windows.Automation.ScrollPattern]::NoScroll); Start-Sleep -Milliseconds 500
        Check 'resting on July makes it the month shown, in the middle again' ((DayShown 'Saturday, July 15') -and -not (DayShown 'Thursday, June 15') -and [math]::Abs($scroll.Current.HorizontalScrollPercent - 50) -lt 1) "at $($scroll.Current.HorizontalScrollPercent)%"
        $scroll.SetScrollPercent(0, [Windows.Automation.ScrollPattern]::NoScroll); Start-Sleep -Milliseconds 500
        Check 'and back to June' ((DayShown 'Tuesday, June 20') -and -not (DayShown 'Saturday, July 15')) "at $($scroll.Current.HorizontalScrollPercent)%"
        ClickOn (Named $CT::Button 'Previous month')
        Start-Sleep -Milliseconds 800
        Shot 'datetime-may'
        Check 'the previous button scrolls to May, its days drawn' ((DayShown 'Monday, May 15') -and -not (DayShown 'Tuesday, June 20')) "window $w"
        Away
    }

    # ion-datetime-button (#79): every datetime on the page has its value and its locale (en-US) pinned, and each button's text
    # differs, so each is found by its accessible name, its text: "Jun 15, 2023" and "1:47 PM" for the modal's datetime, "Jul 4, 2023"
    # for the popover's. A click on the date button opens the modal with a calendar only (no time button inside), its days named as
    # the datetime's ("Wednesday, June 21"); a day then "Done picking" closes it and the button's text follows. The time button opens
    # the same modal with the time only. The popover opens under the date button, and a day there is the value at once. The disabled
    # button is disabled to automation, and the slot's and the multiple's texts are the buttons' names. The colour button's
    # datetime is in the page, at the bottom: its date button is expanded only while that datetime is in view. Only what's on top is
    # clicked: the modal and the popover cover the page. Positions are compared with the window's bounds and with each other, not
    # with fixed gaps, as text may wrap in the phone-sized window.
    Section 'ion-datetime-button' {
        Open 'ion-datetime-button'
        $w = $win.Current.BoundingRectangle
        function DbStatus { FirstText '*ionChange*' }
        function Said($text) { [bool](WaitForText $text 3) }
        function InWindow($el) {
            if (-not $el) { return $false }
            $r = $el.Current.BoundingRectangle
            $r.Top -ge $w.Top -and $r.Bottom -le $w.Bottom -and $r.Left -ge $w.Left -and $r.Right -le $w.Right
        }
        function ExpandedOf($el) {
            $el -and $el.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Current.ExpandCollapseState -eq 'Expanded'
        }

        $date = Named $CT::Button 'Jun 15, 2023'
        $time = Named $CT::Button '1:47 PM'
        $dr = if ($date) { $date.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        $tr = if ($time) { $time.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the modal datetime''s date and time are two buttons, the date first' ($date -and $time -and $dr.Right -le $tr.Left -and [math]::Abs($dr.Top - $tr.Top) -le 2) "date $dr, time $tr"
        Check 'collapsed while the modal is closed' ($date -and -not (ExpandedOf $date))
        Shot 'datetime-button-page'

        ClickOn $date
        Start-Sleep -Milliseconds 800
        Shot 'datetime-button-modal-date'
        $day = Named $CT::Button 'Wednesday, June 21'
        Check 'the date button opens the modal with the calendar' (InWindow $day) "window $w"
        Check 'and only the date: no time button in it' (@(All $CT::Button | Where-Object { $_.Current.Name -eq '1:47 PM' }).Count -eq 1)
        Check 'the date button is expanded while it shows' (ExpandedOf (Named $CT::Button 'Jun 15, 2023'))
        ClickOn $day
        ClickOn (Named $CT::Button 'Done picking')
        Start-Sleep -Milliseconds 800
        Check 'a day then Done confirms it' (Said 'ModalDatetime ionChange: 2023-06-21T13:47:00') (DbStatus)
        $date = Named $CT::Button 'Jun 21, 2023'
        Check 'the date button shows the new date, and the modal has closed' ($date -and -not (InWindow (Named $CT::Button 'Done picking'))) (DbStatus)
        Check 'collapsed again' ($date -and -not (ExpandedOf $date))

        ClickOn (Named $CT::Button '1:47 PM')
        Start-Sleep -Milliseconds 800
        Shot 'datetime-button-modal-time'
        Check 'the time button opens the same modal with the time only' ((InWindow (Named $CT::Button 'Done picking')) -and -not (InWindow (Named $CT::Button 'Wednesday, June 21'))) "window $w"
        ClickOn (Named $CT::Button 'Cancel picking')
        Start-Sleep -Milliseconds 800
        Check 'Cancel closes it with the time as it was' ((Named $CT::Button '1:47 PM') -and -not (InWindow (Named $CT::Button 'Cancel picking')))

        $pop = Named $CT::Button 'Jul 4, 2023'
        $pr = if ($pop) { $pop.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        ClickOn $pop
        Start-Sleep -Milliseconds 800
        Shot 'datetime-button-popover'
        $july = Named $CT::Button 'Wednesday, July 12'
        $jr = if ($july) { $july.Current.BoundingRectangle } else { [Windows.Rect]::Empty }
        Check 'the popover opens under its button' ((InWindow $july) -and $jr.Top -gt $pr.Bottom) "button $pr, day $jr"
        ClickOn $july
        Check 'a day there is the value at once' (Said 'PopoverDatetime ionChange: 2023-07-12T09:30:00') (DbStatus)
        Key '{ESC}' 800
        Check 'Escape closes the popover, and the button shows the day' ((Named $CT::Button 'Jul 12, 2023') -and -not (InWindow (Named $CT::Button 'Wednesday, July 12')))

        $disabled = Named $CT::Button 'Sep 1, 2023'
        Check 'the disabled button is disabled' ($disabled -and -not $disabled.Current.IsEnabled)
        Check 'the slot''s content names its button' ([bool](Named $CT::Button 'Pick a day'))
        Check 'several dates are counted' ([bool](Named $CT::Button '3 days'))

        # The colour button's datetime, at the bottom of the page: its date button is expanded while any of it is in view (as
        # Ionic's IntersectionObserver), collapsed otherwise. In the phone-sized window its header already shows at the top of the
        # page, and the page can't scroll it out, so the first check is that the state follows where the datetime is.
        $colour = Named $CT::Button 'Dec 24, 2023'
        # The page's own datetime's: the lowest one with a box, as an overlay's datetime may be in the tree while it's closed.
        $next = All $CT::Button | Where-Object { $_.Current.Name -eq 'Next month' -and -not $_.Current.BoundingRectangle.IsEmpty } |
            Sort-Object { $_.Current.BoundingRectangle.Top } | Select-Object -Last 1
        $shown = $next -and $next.Current.BoundingRectangle.Top -lt $w.Bottom
        Check 'the colour button is expanded exactly while its datetime is in view' ($colour -and ((ExpandedOf $colour) -eq [bool]$shown)) "window $w, next month $(if ($next) { $next.Current.BoundingRectangle })"
        $status = FirstText '*ionChange*'
        $sx, $sy = Centre (Named $CT::Text $status)
        Guard
        [void][RealInput]::SetCursorPos($sx, $sy); Start-Sleep -Milliseconds 150
        Wheel 15
        Shot 'datetime-button-inline'
        Check 'and expanded once it is in view' ((InWindow (Named $CT::Button 'Sunday, December 24')) -and (ExpandedOf (Named $CT::Button 'Dec 24, 2023'))) "window $w"
        Away
    }

    # ion-nav (#130): real clicks on nav links push and pop with md's transition; the status line under the nav says the stack
    # once each transition has ended ("Stack: Inbox > Lunch on Friday (2). Done: ..."), so every step waits for it, and no click
    # lands mid-transition. Each target is on the top page: the pages under it are hidden. Pages are pushed as a Type with a prop
    # (a message), a view model through a data template (settings) and a factory (the draft button under the nav). Alt+Left pops
    # the nav (the extension) before the shell's own back, and leaves the request to the shell at the root. Names are distinctive:
    # the shell's own button is "Back". Checks are by names and regions, not wrapped text.
    Section 'ion-nav' {
        # FindAll tried once more on UIA's E_FAIL (#254, AllRetryingOnce): WaitStack polls from the click on, while a page leaves.
        function All($type) { AllRetryingOnce $type }
        Open 'ion-nav'
        $w = $win.Current.BoundingRectangle
        function NavStatus { FirstText 'Stack:*' }
        # The status line is written when a transition has ended; a page that left may still be settling, so wait a little more.
        function WaitStack($like) { $ok = [bool](WaitForText "Stack: $like*" 5); Start-Sleep -Milliseconds 300; $ok }
        function InWin($el) { $el -and -not $el.Current.BoundingRectangle.IsEmpty -and $w.Contains($el.Current.BoundingRectangle) }

        Check 'the root page loads' (WaitStack 'Inbox (1)') (NavStatus)
        Shot 'nav-root'
        $lunch = Named $CT::Button 'Open message: Lunch*'
        Check 'its message link is in the window' (InWin $lunch) "window $w"
        ClickOn $lunch
        Check 'a click on a message link pushes it with its subject' (WaitStack 'Inbox > Lunch on Friday (2)') (NavStatus)
        Start-Sleep -Milliseconds 200
        Shot 'nav-pushed'
        Check 'the inbox under it is hidden' (-not (InWin (Named $CT::Button 'Open message: Quarterly*')))

        ClickOn (Named $CT::Button 'Write a reply')
        Check 'a link on the pushed page pushes the draft' (WaitStack 'Inbox > Lunch on Friday > Draft (3)') (NavStatus)
        ClickOn (Named $CT::Button 'Discard the draft')
        Check 'a back link pops it' (WaitStack 'Inbox > Lunch on Friday (2)') (NavStatus)
        ClickOn (Named $CT::Button 'Back to inbox')
        Check 'and another pops to the inbox' (WaitStack 'Inbox (1)') (NavStatus)

        ClickOn (Named $CT::Button 'Open settings')
        Check 'a view model is pushed through its data template' (WaitStack 'Inbox > Settings (2)') (NavStatus)
        Check 'and its page shows the bound text' ([bool](Named $CT::Text 'Built from a view model*'))
        ClickOn (Named $CT::Button 'Start over at a new inbox')
        Check 'a root link sets a new root' (WaitStack 'Inbox (1)') (NavStatus)

        ClickOn (Named $CT::Button 'Push a draft')
        Check 'the factory button pushes a draft' (WaitStack 'Inbox > Draft (2)') (NavStatus)
        ClickOn (Named $CT::Button 'Push a draft')
        Check 'and another on top of it' (WaitStack 'Inbox > Draft > Draft (3)') (NavStatus)
        ClickOn (Named $CT::Button 'Pop to root')
        Check 'Pop to root goes back to the inbox' (WaitStack 'Inbox (1)') (NavStatus)

        # Swipe back, off by default: a touch drag from 6 dips in from the window's left edge, ending inside the window.
        ClickOn (Named $CT::Button 'Open message: Lunch*')
        Check 'pushed for the swipe' (WaitStack 'Inbox > Lunch on Friday (2)') (NavStatus)
        $midY = [int]($w.Y + $w.Height / 2)
        TouchDrag ([int]($w.X + 6 * $scale)) $midY (Px 300) 0 15 16
        Start-Sleep -Milliseconds 800
        Check 'a swipe from the left edge does nothing while Swipe back is off' ([bool](FirstText 'Stack: Inbox > Lunch on Friday (2)*')) (NavStatus)
        ClickOn (Named $CT::Button 'Swipe back*')
        Start-Sleep -Milliseconds 300
        TouchDrag ([int]($w.X + 6 * $scale)) $midY (Px 300) 0 15 16
        Check 'with it on, a swipe past half the width goes back' (WaitStack 'Inbox (1)') (NavStatus)

        ClickOn (Named $CT::Button 'Open message: Quarterly*')
        Check 'pushed again' (WaitStack 'Inbox > Quarterly report (2)') (NavStatus)
        Fore
        Key '%{LEFT}' 900
        Check 'Alt+Left (back) pops the nav' (WaitStack 'Inbox (1)') (NavStatus)
        Check 'and the sample page stays' ([bool](Named $CT::Button 'Back'))
        Key '%{LEFT}' 900
        Check 'at the root Alt+Left is left to the shell, which goes back to the index' (-not (Named $CT::Button 'Back'))
        Away
    }

    Section 'ion-back-button' {
        # FindAll tried once more on UIA's E_FAIL (#254, AllRetryingOnce): this section searches right after a nav transition.
        function All($type) { AllRetryingOnce $type }
        Open 'ion-back-button'
        $w = $win.Current.BoundingRectangle
        function NavStatus { FirstText 'Stack:*' }
        function HrefStatus { FirstText '*default href*' }
        function WaitStack($like) { $ok = [bool](WaitForText "Stack: $like*" 5); Start-Sleep -Milliseconds 300; $ok }
        # The back buttons are named 'back' (aria-label's default), lower case; the shell's own is 'Back', which -ceq leaves out. A
        # hidden one (display: none) isn't in the tree at all.
        function Backs { @(All $CT::Button | Where-Object { $_.Current.Name -ceq 'back' }) }
        # The nav is under the two status lines: a back button below them is a nav page's.
        function InNav { $line = (Named $CT::Text 'Stack:*').Current.BoundingRectangle.Bottom; @(Backs | Where-Object { $_.Current.BoundingRectangle.Y -gt $line }) }
        function InWin($el) { $el -and -not $el.Current.BoundingRectangle.IsEmpty -and $w.Contains($el.Current.BoundingRectangle) }

        Check 'the nav loads its root' (WaitStack 'Page 1 (1)') (NavStatus)
        Shot 'back-button'
        Check 'five icon-only back buttons with a default href are shown above the nav' ((Backs).Count -eq 5) "$((Backs).Count)"
        Check "the root page's back button is hidden: nothing under it, no default href" ((InNav).Count -eq 0) "$((InNav).Count)"
        $disabled = Backs | Where-Object { -not $_.Current.IsEnabled }
        Check 'one is disabled' (@($disabled).Count -eq 1)

        ClickOn (Backs)[0]
        Check 'a click with nothing to pop asks the app for its default href' ([bool](WaitForText 'Asked to go back to /home' 3)) (HrefStatus)
        ClickOn (Named $CT::Button 'Inbox')
        Check "the text button is named by its text and asks for its own" ([bool](WaitForText 'Asked to go back to /inbox' 3)) (HrefStatus)
        ClickOn @($disabled)[0]
        Start-Sleep -Milliseconds 300
        Check 'a click on the disabled one asks nothing' ([bool](FirstText 'Asked to go back to /inbox')) (HrefStatus)

        ClickOn (Named $CT::Button 'Push page 2')
        Check 'a push' (WaitStack 'Page 1 > Page 2 (2)') (NavStatus)
        $navBack = (InNav)[0]
        Check "the pushed page's back button is shown, in its header" (InWin $navBack) "window $w"
        Start-Sleep -Milliseconds 200
        Shot 'back-button-pushed'
        ClickOn $navBack
        Check 'a click on it pops the nav' (WaitStack 'Page 1 (1)') (NavStatus)
        Check 'and asks for no default href' ([bool](FirstText 'Asked to go back to /inbox')) (HrefStatus)
        Check "the root's is hidden again" ((InNav).Count -eq 0) "$((InNav).Count)"

        ClickOn (Named $CT::Button 'Push page 2')
        Check 'pushed again' (WaitStack 'Page 1 > Page 2 (2)') (NavStatus)
        ClickOn (Named $CT::Button 'Push page 3')
        Check 'and again' (WaitStack 'Page 1 > Page 2 > Page 3 (3)') (NavStatus)
        Invoke-Element (InNav)[0]
        Check "automation's Invoke pops it as a click does" (WaitStack 'Page 1 > Page 2 (2)') (NavStatus)
        Fore
        (InNav)[0].SetFocus()
        Start-Sleep -Milliseconds 200
        Key '{ENTER}' 900
        Check 'Enter on it pops it' (WaitStack 'Page 1 (1)') (NavStatus)

        ClickOn (Named $CT::Button 'Open page 5 as the root')
        Check 'a deep link: page 5 as the root, nothing under it' (WaitStack 'Page 5 (1)') (NavStatus)
        Check 'its back button shows by its default page' ((InNav).Count -eq 1) "$((InNav).Count)"
        Shot 'back-button-default-page'
        ClickOn (InNav)[0]
        Check 'a click sets page 1 as the root, going back' (WaitStack 'Page 1 (1)') (NavStatus)
        Check 'with no default href asked for' ([bool](FirstText 'Asked to go back to /inbox')) (HrefStatus)
        Away
    }

    Section 'typography' {
        Open 'typography'
        Shot 'typography-top'
        $w = $win.Current.BoundingRectangle
        [void][RealInput]::SetCursorPos(([int]($w.X + $w.Width / 2)), ([int]($w.Y + $w.Height / 2))); Start-Sleep -Milliseconds 150
        Wheel 8
        Shot 'typography-scrolled'
        Away
        'frames only: look at them'
    }

    Section 'ion-app' {
        Open 'ion-app'
        # Alt+Left is Avalonia's back on Windows. The page's handler at 10 takes it over the shell's 0.
        $take = All $CT::Button | Where-Object { $_.Current.Name -like 'Take back*' } | Select-Object -First 1
        if (-not $take) { $take = All $CT::CheckBox | Where-Object { $_.Current.Name -like 'Take back*' } | Select-Object -First 1 }
        $take.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep -Milliseconds 200
        Fore
        Key '%{LEFT}' 400
        Check 'a handler at 10 takes back over the shell' ([bool](FirstText 'Back taken at priority 10 (1)')) (Texts -join ' | ')
        Check 'and the page stays' ([bool](Named $CT::Button 'Back'))
        $take.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep -Milliseconds 200
        Fore
        Key '%{LEFT}' 600
        Check 'without it the shell goes back at 0' (-not (Named $CT::Button 'Back'))
        Open 'ion-app'
        Invoke-Element (Named $CT::Button 'SetFocus on row 1'); Start-Sleep -Milliseconds 300
        Shot 'app-setfocus'
        'frames: app-setfocus should show the ring on row 1, in text of 16'
    }

    # #189: Windows' touch keyboard, through the window's input pane, with the input shims following it. The page's 'Input pane:'
    # line says what Avalonia's pane reports. A touch tap on the last row's field asks Windows for the keyboard, which comes on a
    # touch focus in tablet posture, or with Settings > Time & language > Typing > Touch keyboard set to show it; if it doesn't
    # come, ITipInvocation opens it, as the taskbar's keyboard button does. A keyboard beside the window has to pad nothing; then the
    # window is moved over the keyboard and the keyboard opened again, and the field has to end above it. Skipped, not failed, where
    # no keyboard comes or it won't cover the window. The keyboard is closed again, and the window put back, at the end.
    Section 'ion-app: the touch keyboard' {
        Open 'ion-app'
        function Probe { FirstText 'Input pane:*' }
        # The page's line, read: Avalonia's rect is in the window's client DIPs (the line gives it on the screen too, through the
        # client's origin), so what it covers of the window is the overlap in both directions, as KeyboardAssist takes it.
        function KeyboardNow {
            $line = Probe
            if ($line -notmatch 'at (-?[\d.]+),(-?[\d.]+) ([\d.]+)x([\d.]+), screen (-?\d+),(-?\d+) (-?\d+)x(-?\d+); client on screen (-?\d+),(-?\d+); scale ([\d.]+); padding ([\d.]+);.*window ([\d.]+)x([\d.]+)') { return $null }
            $m = $Matches
            $x = [double]$m[1]; $y = [double]$m[2]; $wd = [double]$m[3]; $ht = [double]$m[4]; $cw = [double]$m[13]; $ch = [double]$m[14]
            $across = [math]::Max(0, [math]::Min($x + $wd, $cw) - [math]::Max($x, 0))
            $down = [math]::Max(0, [math]::Min($y + $ht, $ch) - [math]::Max($y, 0))
            [pscustomobject]@{
                Line = $line; Open = ($line -like 'Input pane: Open*'); Covered = $(if ($across -gt 0) { $down } else { 0 })
                ScreenX = [int]$m[5]; ScreenY = [int]$m[6]; ScreenW = [int]$m[7]; ScreenH = [int]$m[8]
                ClientX = [int]$m[9]; ClientY = [int]$m[10]; Scale = [double]$m[11]; Padding = [double]$m[12]; WindowW = $cw; WindowH = $ch
            }
        }
        # A frame of the window and the keyboard together, to see where each was.
        function Around($k, $name) {
            $w = $win.Current.BoundingRectangle
            $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
            $l = [math]::Max($screen.Left, [math]::Min($w.Left, $k.ScreenX)); $t = [math]::Max($screen.Top, [math]::Min($w.Top, $k.ScreenY))
            $r = [math]::Min($screen.Right, [math]::Max($w.Right, $k.ScreenX + $k.ScreenW)); $b = [math]::Min($screen.Bottom, [math]::Max($w.Bottom, $k.ScreenY + $k.ScreenH))
            if ($r -le $l -or $b -le $t) { return }
            $bmp = Region $l $t ($r - $l) ($b - $t)
            try { $bmp.Save((Join-Path $Out "$name.png")) } finally { $bmp.Dispose() }
        }
        # Moves the window so that its client's bottom is 300 below the keyboard's top, and its left 20 inside the keyboard's.
        function MoveOver($k) {
            $outer = $win.Current.BoundingRectangle
            $dx = $k.ClientX - $outer.X; $dy = $k.ClientY - $outer.Y
            $clientW = [int]($k.WindowW * $k.Scale); $clientH = [int]($k.WindowH * $k.Scale)
            $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
            $left = [math]::Min($k.ScreenX + (Px 20), $k.ScreenX + $k.ScreenW - $clientW)
            $bottom = $k.ScreenY + [math]::Min((Px 300), $k.ScreenH)
            $x = [int]($left - $dx); $y = [int]($bottom - $clientH - $dy)
            if ($x -lt $screen.Left) { $x = $screen.Left }
            if ($x + $outer.Width -gt $screen.Right) { $x = [int]($screen.Right - $outer.Width) }
            if ($y -lt $screen.Top) { $y = $screen.Top }
            if ($y + $outer.Height -gt $screen.Bottom) { return $false }
            $ok = [RealInput]::MoveTo($p.MainWindowHandle, $x, $y)
            Start-Sleep -Milliseconds 500
            $ok
        }
        $movedFrom = $null
        $loaded = WaitForText 'Input pane:*'
        "  at load: $loaded"
        if (-not $loaded -or $loaded -like 'Input pane: none*') { "  skip  the window has no input pane"; return }
        Check 'the window has an input pane, closed, and the shims are on by default' (($loaded -like 'Input pane: Closed*') -and ($loaded -like '*shims on*')) $loaded

        $w = $win.Current.BoundingRectangle
        [void][RealInput]::SetCursorPos(([int]($w.X + $w.Width / 2)), ([int]($w.Y + $w.Height / 2))); Start-Sleep -Milliseconds 150
        Wheel 25
        Away
        $field = @(All $CT::Edit | Where-Object { $_.Current.Name -like 'The last row*' })[-1]
        $before = $field.Current.BoundingRectangle
        # Whether this called ITipInvocation, and whether the pane said the keyboard was open: an open one is closed again at the end.
        $toggled = $false
        $shown = $false
        try {
            if ($touch) {
                $fx, $fy = Centre $field
                Tap $fx $fy
                $until = (Get-Date).AddSeconds(3)
                while ((Probe) -notlike 'Input pane: Open*' -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
                "  after a touch tap: $(Probe)"
            }
            if ((Probe) -notlike 'Input pane: Open*') {
                ClickOn $field
                if (-not (Get-Process -Name TabTip -ErrorAction SilentlyContinue)) {
                    $tabTip = Join-Path $env:CommonProgramFiles 'microsoft shared\ink\TabTip.exe'
                    if (Test-Path $tabTip) { Start-Process $tabTip; Start-Sleep -Milliseconds 800 }
                }
                Fore
                # Starting TabTip can show the keyboard by itself, and a toggle would then close it.
                if ((Probe) -notlike 'Input pane: Open*') {
                    try { [TouchKeyboard]::Toggle(); $toggled = $true } catch { "  ITipInvocation failed: $($_.Exception.Message)" }
                }
                $until = (Get-Date).AddSeconds(3)
                while ((Probe) -notlike 'Input pane: Open*' -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
                "  after ITipInvocation: $(Probe)"
            }
            if ((Probe) -notlike 'Input pane: Open*') { "  skip  no touch keyboard came, or the pane didn't report it (a floating keyboard?): $(Probe)"; return }
            $shown = $true

            # The shims run once the pane has opened, and scroll for at most 400 ms.
            Start-Sleep -Milliseconds 1200
            $k = KeyboardNow
            Shot 'app-touch-keyboard'
            if (-not $k) { Check 'the probe line reads' $false (Probe); return }
            "  the keyboard is at screen $($k.ScreenX),$($k.ScreenY) $($k.ScreenW)x$($k.ScreenH); the window's client at $($k.ClientX),$($k.ClientY); it covers $($k.Covered) of the window"
            Around $k 'app-touch-keyboard-around'
            if ($k.Covered -le 0) {
                # Measured on Windows 11 at 125% (#189): the keyboard ITipInvocation opens floats just under the caret, beside a narrow
                # window, so it covers none of it, and the shims rightly leave it alone. Then the window goes over the keyboard and the
                # keyboard opens again, as Avalonia doesn't report it again when the window moves.
                Check 'a keyboard over none of the window pads nothing' ($k.Padding -eq 0) $k.Line
                $origin = $win.Current.BoundingRectangle
                $movedFrom = $origin
                if (-not (MoveOver $k)) { "  skip  the window can't be put over the keyboard on this screen"; return }
                Fore
                try { [TouchKeyboard]::Toggle() } catch { }
                $until = (Get-Date).AddSeconds(3)
                while ((Probe) -like 'Input pane: Open*' -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
                $before = (@(All $CT::Edit | Where-Object { $_.Current.Name -like 'The last row*' })[-1]).Current.BoundingRectangle
                Fore
                try { [TouchKeyboard]::Toggle(); $toggled = $true } catch { "  ITipInvocation failed: $($_.Exception.Message)" }
                $until = (Get-Date).AddSeconds(3)
                while ((Probe) -notlike 'Input pane: Open*' -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
                Start-Sleep -Milliseconds 1200
                $k = KeyboardNow
                Shot 'app-touch-keyboard-moved'
                if (-not $k -or -not $k.Open) { "  skip  the keyboard didn't open again after the window moved: $(Probe)"; return }
                "  moved: the keyboard is at screen $($k.ScreenX),$($k.ScreenY) $($k.ScreenW)x$($k.ScreenH); the window's client at $($k.ClientX),$($k.ClientY); it covers $($k.Covered) of the window"
                Around $k 'app-touch-keyboard-moved-around'
                if ($k.Covered -le 0) { "  skip  the keyboard went beside the window again; the frames show where"; return }
            }
            $screenTop = $k.ScreenY
            "  the field was at $($before.Top) to $($before.Bottom)"
            $after = (@(All $CT::Edit | Where-Object { $_.Current.Name -like 'The last row*' })[-1]).Current.BoundingRectangle
            Check 'the focused field ends above the touch keyboard' ($after.Bottom -le $screenTop) "field bottom $($after.Bottom), keyboard top $screenTop"
            if ($before.Bottom -gt $screenTop - (Px 50)) {
                # Ionic's place: the item's bottom 50 above the keyboard, so the field's is at least that.
                Check 'and 50 above it, as the item is in Ionic' ($after.Bottom -le $screenTop - (Px 48)) "field bottom $($after.Bottom), keyboard top $screenTop"
                Check 'with the content padded by what the keyboard covers' ([math]::Abs($k.Padding - $k.Covered) -le 1) "padding $($k.Padding), covered $($k.Covered)"
            } else {
                "  the field was already 50 above the keyboard, so only 'above' is checked"
            }
        }
        finally {
            # A toggle closes a keyboard that's open and opens one that isn't, and only the pane says which: one it never reported
            # (a floating keyboard) is left, with a note, rather than risk opening one.
            if ((Probe) -like 'Input pane: Open*') {
                Fore
                try { [TouchKeyboard]::Toggle() } catch { }
                Start-Sleep -Milliseconds 800
            } elseif ($toggled -and -not $shown) {
                "  note  ITipInvocation was called and the pane never said Open: if a touch keyboard is on the screen, close it"
            }
            if ($movedFrom) { [void][RealInput]::MoveTo($p.MainWindowHandle, [int]$movedFrom.X, [int]$movedFrom.Y); Start-Sleep -Milliseconds 300 }
        }
        # A deviation on Windows: the padding goes with the keyboard, though the field keeps focus.
        $closed = Probe
        Check 'closing the keyboard takes the padding away' (($closed -like 'Input pane: Closed*') -and ($closed -like '*padding 0;*')) $closed
        Invoke-Element (Named $CT::Button 'SetFocus on row 1'); Start-Sleep -Milliseconds 300
    }

    # A mistyped -Only would otherwise pass with nothing run.
    Check 'a section ran' ($script:sections -gt 0) "none is like '$Only'"
    Check 'the app is still running' (-not $p.HasExited)
}
finally {
    LetGo
    [void][RealInput]::SetCursorPos($cursor.X, $cursor.Y)
    if (-not $p.HasExited) { [void]$p.CloseMainWindow(); Start-Sleep -Milliseconds 500 }
    if (-not $p.HasExited) { $p.Kill() }
}

"$($script:checks - $script:failures) of $($script:checks) checks passed"
if ($script:failures -gt 0) { exit 1 }

using System.Runtime.InteropServices;

namespace Telha.Games;

/// Frame times of any process, from the events Windows emits on every Present (ETW, the way PresentMon does it).
/// Nothing is injected into the game. Needs the "Performance Log Users" group or an elevated process.
sealed class FrameMeter
{
    const string Session = "Telha-Frames";
    static readonly Guid Dxgi = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    static readonly Guid D3D9 = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    static readonly Guid Kernel = new("802EC45A-1E99-4B83-9920-87C98277BA9D");   // DxgKrnl: covers Vulkan and OpenGL

    delegate void RecordProc(nint record);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out long handle, string name, nint properties);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(long handle, string name, nint properties, int code);
    [DllImport("advapi32.dll")] static extern int EnableTraceEx2(long handle, in Guid provider, int code, byte level, ulong any, ulong all, int timeout, nint p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern long OpenTraceW(nint logfile);
    [DllImport("advapi32.dll")] static extern int ProcessTrace(long[] handles, int count, nint start, nint end);
    [DllImport("advapi32.dll")] static extern int CloseTrace(long handle);

    readonly RecordProc _proc;   // keeps the delegate alive
    readonly Lock _lock = new();
    readonly Queue<double> _frames = [];
    volatile uint _pid;
    long _lastRuntime, _lastKernel;

    public FrameMeter() => _proc = OnRecord;

    /// Windows error of the last Start; 5 = no permission.
    public int Error { get; private set; }

    public void Start()
    {
        Stop();   // a session outlives its process, so a crash may have left one behind
        nint p = Properties();
        Error = StartTraceW(out long session, Session, p);
        Marshal.FreeHGlobal(p);
        if (Error != 0) return;
        EnableTraceEx2(session, Dxgi, 1, 5, 0, 0, 0, 0);
        EnableTraceEx2(session, D3D9, 1, 5, 0, 0, 0, 0);
        EnableTraceEx2(session, Kernel, 1, 5, 0x8000000, 0, 0, 0);   // only the Present keyword
        new Thread(Consume) { IsBackground = true }.Start();
    }

    public void Stop()
    {
        nint p = Properties();
        ControlTraceW(0, Session, p, 1);
        Marshal.FreeHGlobal(p);
    }

    /// EVENT_TRACE_PROPERTIES (x64) followed by room for the session name.
    static nint Properties()
    {
        const int size = 120, total = size + 256;
        nint p = Marshal.AllocHGlobal(total);
        for (int i = 0; i < total; i += 4) Marshal.WriteInt32(p, i, 0);
        Marshal.WriteInt32(p, 0, total);
        Marshal.WriteInt32(p, 40, 1);            // clock: QueryPerformanceCounter
        Marshal.WriteInt32(p, 44, 0x20000);      // WNODE_FLAG_TRACED_GUID
        Marshal.WriteInt32(p, 48, 64);           // buffer, KB
        Marshal.WriteInt32(p, 64, 0x100 | 0x10); // real time, flush timer in milliseconds
        Marshal.WriteInt32(p, 68, 200);
        Marshal.WriteInt32(p, 116, size);        // LoggerNameOffset
        return p;
    }

    void Consume()
    {
        const int size = 448;   // EVENT_TRACE_LOGFILEW (x64)
        nint log = Marshal.AllocHGlobal(size), name = Marshal.StringToHGlobalUni(Session);
        for (int i = 0; i < size; i += 4) Marshal.WriteInt32(log, i, 0);
        Marshal.WriteIntPtr(log, 8, name);
        Marshal.WriteInt32(log, 28, 0x100 | 0x10000000);   // real time, EVENT_RECORD callback; times come in 100 ns units
        Marshal.WriteIntPtr(log, 424, Marshal.GetFunctionPointerForDelegate(_proc));
        long trace = OpenTraceW(log);
        if (trace != -1)
        {
            ProcessTrace([trace], 1, 0, 0);   // blocks until the session stops
            CloseTrace(trace);
        }
        Marshal.FreeHGlobal(name);
        Marshal.FreeHGlobal(log);
    }

    // EVENT_HEADER: ProcessId at 12, TimeStamp at 16, ProviderId at 24, event Id at 40.
    void OnRecord(nint r)
    {
        if ((uint)Marshal.ReadInt32(r, 12) != _pid) return;
        int id = Marshal.ReadInt16(r, 40);
        if (id is not (1 or 42 or 55 or 184)) return;
        var provider = Marshal.PtrToStructure<Guid>(r + 24);
        long time = Marshal.ReadInt64(r, 16);
        lock (_lock)
        {
            if ((provider == Dxgi && id is 42 or 55) || (provider == D3D9 && id == 1)) Add(time, ref _lastRuntime);
            // A DirectX frame also shows up in the kernel; count it there only for games that skip the runtime.
            else if (provider == Kernel && id == 184 && time - _lastRuntime > 10_000_000) Add(time, ref _lastKernel);
        }
    }

    void Add(long time, ref long last)
    {
        double ms = (time - last) / 10_000.0;
        last = time;
        if (ms is <= 0 or > 1000) return;   // first frame, loading screen or pause
        _frames.Enqueue(ms);
        while (_frames.Count > 2000) _frames.Dequeue();
    }

    public void Watch(uint pid)
    {
        if (pid == _pid) return;
        lock (_lock) { _pid = pid; _frames.Clear(); _lastRuntime = _lastKernel = 0; }
    }

    /// In milliseconds, newest last. Empty when nothing was presented in the last 2 seconds.
    public double[] Frames()
    {
        lock (_lock)
            return DateTime.UtcNow.ToFileTimeUtc() - Math.Max(_lastRuntime, _lastKernel) > 20_000_000 ? [] : [.. _frames];
    }

    /// Average over the last second, and the average of the slowest 1% of all frames kept.
    public static (double Fps, double Low, double Ms) Summary(double[] frames)
    {
        double sum = 0;
        int n = 0;
        for (int i = frames.Length - 1; i >= 0 && sum < 1000; i--, n++) sum += frames[i];
        if (n == 0) return default;
        return (n * 1000 / sum, 1000 / frames.OrderDescending().Take(Math.Max(1, frames.Length / 100)).Average(), sum / n);
    }

    public static void SelfTest()
    {
        var (fps, low, ms) = Summary([.. Enumerable.Repeat(10.0, 198), 50, 50]);
        if (Math.Abs(low - 20) > .01 || fps is < 90 or > 100 || ms is < 10 or > 11 || Summary([]) != default) throw new Exception("selftest: frame summary");
    }
}

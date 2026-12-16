using System.Runtime.InteropServices;

namespace Telha.Games;

/// GPU sensors from nvml.dll, which comes with the NVIDIA driver.
// ponytail: NVIDIA only, first GPU; AMD and Intel show no GPU lines. Add ADLX or the "GPU Engine" counters when someone can test them.
static class Gpu
{
    [StructLayout(LayoutKind.Sequential)] struct Usage { public uint Gpu, Memory; }
    [StructLayout(LayoutKind.Sequential)] struct Memory { public ulong Total, Free, Used; }

    [DllImport("nvml.dll")] static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out nint device);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(nint d, out Usage u);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(nint d, int sensor, out uint celsius);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetMemoryInfo(nint d, out Memory m);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetPowerUsage(nint d, out uint milliwatts);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetClockInfo(nint d, int type, out uint mhz);

    static readonly nint Device = Find();

    static nint Find()
    {
        try { return nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out nint d) == 0 ? d : 0; }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { return 0; }
    }

    public sealed record Reading(uint Usage, uint Celsius, uint Mhz, double Watts, double UsedGb, double TotalGb);

    public static Reading? Read()
    {
        if (Device == 0 || nvmlDeviceGetUtilizationRates(Device, out var u) != 0) return null;
        nvmlDeviceGetTemperature(Device, 0, out uint celsius);
        nvmlDeviceGetClockInfo(Device, 0, out uint mhz);
        nvmlDeviceGetPowerUsage(Device, out uint mw);
        nvmlDeviceGetMemoryInfo(Device, out var m);
        return new(u.Gpu, celsius, mhz, mw / 1000.0, m.Used / 1073741824.0, m.Total / 1073741824.0);
    }
}

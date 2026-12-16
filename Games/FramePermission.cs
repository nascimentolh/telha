using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace Telha.Games;

/// Puts the person in "Performance Log Users", so Telha can read frame events without running as administrator.
static class FramePermission
{
    static readonly SecurityIdentifier Group = new("S-1-5-32-559");

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    static extern int NetLocalGroupAddMembers(string? server, string group, int level, in nint sid, int count);

    public static bool Granted
    {
        get
        {
            using var me = WindowsIdentity.GetCurrent();
            var p = new WindowsPrincipal(me);
            return p.IsInRole(Group) || p.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    /// Asks Windows for elevation, once. False if the person said no or it failed.
    public static async Task<bool> Ask()
    {
        using var me = WindowsIdentity.GetCurrent();
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, $"--allow-fps {me.User}") { UseShellExecute = true, Verb = "runas" })!;
            await p.WaitForExitAsync();
            return p.ExitCode == 0;
        }
        catch (Win32Exception) { return false; }
    }

    /// Runs in the elevated copy. The account comes as an argument because elevation may use another one.
    public static int Grant(string user)
    {
        var sid = new SecurityIdentifier(user);   // throws on anything that is not a SID
        var name = Group.Translate(typeof(NTAccount)).Value.Split('\\')[^1];   // localized by Windows
        var bytes = new byte[sid.BinaryLength];
        sid.GetBinaryForm(bytes, 0);
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        nint address = pin.AddrOfPinnedObject();
        int error = NetLocalGroupAddMembers(null, name, 0, in address, 1);
        pin.Free();
        return error == 1378 ? 0 : error;   // already a member
    }
}

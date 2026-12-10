namespace Chiimiko.Thunderbolt.UI;

internal static class Program
{
    [DllImport("kernel32.dll", SetLastError = true)]
#pragma warning disable SYSLIB1054
    private static extern bool AttachConsole(int dwProcessId);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();
#pragma warning restore SYSLIB1054

    private const int ATTACH_PARENT_PROCESS = -1;

    [STAThread]
    private static void Main(string[] args)
    {
        if (OperatingSystem.IsWindows())
            AttachConsole(ATTACH_PARENT_PROCESS);
#if DEBUG
        AllocConsole();
#endif
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(args));
    }
}
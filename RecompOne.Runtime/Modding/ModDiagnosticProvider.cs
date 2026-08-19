using System.Reflection;

namespace RecompOne.Runtime.Modding;

internal sealed class ModDiagnosticProvider
{
    const string CaptureMethod = "CaptureAutomationDiagnostics";
    const string ResetMethod = "TryResetAutomationDiagnostics";

    readonly Func<long, string> _capture;
    readonly Func<string, int, bool> _reset;

    ModDiagnosticProvider(Func<long, string> capture, Func<string, int, bool> reset)
    {
        _capture = capture;
        _reset = reset;
    }

    public string Capture(long automationFrame) => _capture(automationFrame);

    public bool TryReset(string sessionId, int expectedGeneration) => _reset(sessionId, expectedGeneration);

    public static ModDiagnosticProvider? Discover(IEnumerable<IMod> instances)
    {
        ModDiagnosticProvider? provider = null;
        foreach (IMod instance in instances)
        {
            Type type = instance.GetType();
            MethodInfo? capture = type.GetMethod(CaptureMethod, BindingFlags.Instance | BindingFlags.Public,
                binder: null, types: [typeof(long)], modifiers: null);
            MethodInfo? reset = type.GetMethod(ResetMethod, BindingFlags.Instance | BindingFlags.Public,
                binder: null, types: [typeof(string), typeof(int)], modifiers: null);
            if (capture?.ReturnType != typeof(string) || reset?.ReturnType != typeof(bool)) continue;
            if (capture.IsGenericMethod || reset.IsGenericMethod) continue;
            if (provider != null)
                throw new InvalidOperationException("A mod may expose only one automation diagnostics provider.");

            provider = new ModDiagnosticProvider(
                capture.CreateDelegate<Func<long, string>>(instance),
                reset.CreateDelegate<Func<string, int, bool>>(instance));
        }
        return provider;
    }
}

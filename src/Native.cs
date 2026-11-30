namespace SudoCode;
// Native function implementations for SudoCode

internal static class NativeFunctions {
    public static void Register(SudoEnvironment env) {
    }

    // Idempotent: silently skip if already defined (allows REPL re-entry)
    private static void Define(SudoEnvironment env, string name, ICallable fn) {
        env.TryDefine(name, fn);
    }
}
namespace SudoCode;

// Native function implementations for SudoCode

internal class TypeOf : ICallable {
    public int Arity => 1;

    public object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken) {
        return arguments[0] switch {
            null => "NIL",
            bool => "BOOLEAN",
            double => "NUMBER",
            string => "STRING",
            ICallable => "SUBROUTINE",
            _ => "UNKNOWN"
        };
    }

    public override string ToString() => "<native typeof>";
}

internal class ConvertString : ICallable {
    public int Arity => 1;

    public object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken) {
        return Utils.StringMe(arguments[0]);		
    }

    public override string ToString() => "<native tostring>";
}

internal class Substring : ICallable {
	public int Arity => 3;
	
	public object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken) {
		if (arguments[0] is not string source) {
			evaluator.RaiseRuntimeError("SUBSTRING expects string for SOURCE", callToken);
			return null;
		}

		if (arguments[1] is not double dStart || dStart % 1 != 0) {
			evaluator.RaiseRuntimeError("SUBSTRING expects a whole number for START.", callToken);
			return null;
		}
		
		if (arguments[2] is not double dLen || dLen % 1 != 0) {
			evaluator.RaiseRuntimeError("SUBSTRING expects a whole number for LENGTH.", callToken);
			return null;
		}

		if (dStart < 1){
			evaluator.RaiseRuntimeError("SUBSTRING is 1-indexed.", callToken);
			return null;
		}
		if (dLen < 0){
			evaluator.RaiseRuntimeError("SUBSTRING expects non-negative LENGTH", callToken);
			return null;
		}

		if (dStart - 1 > source.Length ||
			dLen > source.Length - (dStart - 1)){
			evaluator.RaiseRuntimeError("SUBSTRING range exceeds SOURCE.", callToken);
			return null;
		}

		int start = (int)(dStart - 1);
		int len = (int)dLen;

		return source.Substring(start, len);
    }

    public override string ToString() => "<native substring>";
}

internal static class NativeFunctions {
    public static void Register(SudoEnvironment env) {
        Define(env, "TYPEOF", new TypeOf());
		Define(env, "TOSTRING", new ConvertString());
		Define(env, "SUBSTRING", new Substring());
    }

    // Idempotent: silently skip if already defined (allows REPL re-entry)
    private static void Define(SudoEnvironment env, string name, ICallable fn) {
        env.TryDefine(name, fn);
    }
}
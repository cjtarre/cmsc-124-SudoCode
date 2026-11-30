using System.Globalization;

public static class Utils{
	// Convert a runtime value into its printable representation.
    public static string StringMe(object? value) => value switch {
        null => "nil",
        bool b => b.ToString().ToLower(),
        double d => d.ToString("G", CultureInfo.InvariantCulture),
        _ => value.ToString()!
    };
}
using System;

namespace LeanEnum;

internal static class TypeNameExtensions
{
    /// <summary>
    /// Gets the type name without its namespace and declaring type, for exception messages.
    /// </summary>
    // Type.Name is a member of System.Reflection.MemberInfo, which BannedSymbols.txt does not allow.
    public static string GetShortName(this Type type)
    {
        var name = type.ToString();
        var typeArguments = name.IndexOf('[');
        if (typeArguments >= 0)
            name = name.Substring(0, typeArguments);

        return name.Substring(name.LastIndexOfAny(new[] { '.', '+' }) + 1);
    }
}

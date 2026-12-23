using global::MessagePack;
using global::MessagePack.Formatters;

namespace LeanEnum.MessagePack;

/// <summary>
/// 
/// </summary>
public class SmartFlagEnumNameResolver : IFormatterResolver
{
    /// <summary>
    /// 
    /// </summary>
    public static readonly SmartFlagEnumNameResolver Instance = new SmartFlagEnumNameResolver();

    private SmartFlagEnumNameResolver()
    {
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public IMessagePackFormatter<T> GetFormatter<T>() =>
        FormatterCache<T>.Formatter;

    private static class FormatterCache<T>
    {
        public static readonly IMessagePackFormatter<T> Formatter;

#pragma warning disable S3963 // "static" fields should be initialized inline
        static FormatterCache()
        {
            if (typeof(T).IsSmartFlagEnum() && SmartEnumType.TryGet(typeof(T), out var type))
            {
                Formatter = (IMessagePackFormatter<T>)type.Accept(NameFormatters.Instance);
            }
        }
#pragma warning restore S3963 // "static" fields should be initialized inline
    }
}

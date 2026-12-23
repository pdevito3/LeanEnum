namespace LeanEnum.MessagePack
{
    using global::MessagePack;
    using global::MessagePack.Formatters;

    /// <summary>
    /// 
    /// </summary>
    public class SmartEnumNameResolver : IFormatterResolver
    {
        /// <summary>
        /// 
        /// </summary>
        public static readonly SmartEnumNameResolver Instance = new SmartEnumNameResolver();

        private SmartEnumNameResolver()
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
                if (typeof(T).IsSmartEnum() && SmartEnumType.TryGet(typeof(T), out var type))
                {
                    Formatter = (IMessagePackFormatter<T>)type.Accept(NameFormatters.Instance);
                }
            }
#pragma warning restore S3963 // "static" fields should be initialized inline
        }    
    }
}
namespace LeanEnum.Dapper
{
    using global::Dapper;
    using System;
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// A static class responsible for ensuring that the SmartEnum type handler specified by
    /// <typeparamref name="TSmartEnumTypeHandler"/> has been added to <see cref="SqlMapper"/>
    /// for the SmartEnum type specified by <typeparamref name="TEnum"/>, which has a backing data
    /// type of <see cref="int"/>.
    /// </summary>
    /// <typeparam name="TEnum">The type of the <c>SmartEnum</c>.</typeparam>
    /// <typeparam name="TSmartEnumTypeHandler">
    /// The type of <see cref="SmartEnumTypeHandler{TEnum, TValue}"/> to register for a given
    /// <c>SmartEnum</c> type.
    /// </typeparam>
    public static class DapperRegistration<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TSmartEnumTypeHandler>
        where TEnum : SmartEnum<TEnum, int>
        where TSmartEnumTypeHandler : SmartEnumTypeHandler<TEnum, int>, new()
    {
        /// <summary>
        /// Ensures that the SmartEnum type handler specified by
        /// <typeparamref name="TSmartEnumTypeHandler"/> has been added to <see cref="SqlMapper"/>
        /// for the SmartEnum type specified by <typeparamref name="TEnum"/>.
        /// <para>Note: Calling this method more than once with a given set of generic arguments
        /// has no effect.</para>
        /// </summary>
        public static void EnsureTypeHandlerAdded()
        {
            DapperRegistration<TEnum, int, TSmartEnumTypeHandler>.EnsureTypeHandlerAdded();
        }
    }

    /// <summary>
    /// A static class responsible for ensuring that the SmartEnum type handler specified by
    /// <typeparamref name="TSmartEnumTypeHandler"/> has been added to <see cref="SqlMapper"/>
    /// for the SmartEnum type specified by <typeparamref name="TEnum"/>.
    /// </summary>
    /// <typeparam name="TEnum">The type of the <c>SmartEnum</c>.</typeparam>
    /// <typeparam name="TValue">The backing data type of the <c>SmartEnum</c>.</typeparam>
    /// <typeparam name="TSmartEnumTypeHandler">
    /// The type of <see cref="SmartEnumTypeHandler{TEnum, TValue}"/> to register for a given
    /// <c>SmartEnum</c> type.
    /// </typeparam>
    public static class DapperRegistration<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue, TSmartEnumTypeHandler>
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue>
        where TSmartEnumTypeHandler : SmartEnumTypeHandler<TEnum, TValue>, new()
    {
        static DapperRegistration()
        {
            SqlMapper.AddTypeHandler(typeof(TEnum), new TSmartEnumTypeHandler());
        }

        /// <summary>
        /// Ensures that the SmartEnum type handler specified by
        /// <typeparamref name="TSmartEnumTypeHandler"/> has been added to <see cref="SqlMapper"/>
        /// for the SmartEnum type specified by <typeparamref name="TEnum"/>.
        /// <para>Note: Calling this method more than once with a given set of generic arguments
        /// has no effect.</para>
        /// </summary>
        public static void EnsureTypeHandlerAdded()
        {
            // Do nothing. Calling this method ensures that the static constructor (which *does* do
            // something) is called.
        }
    }
}

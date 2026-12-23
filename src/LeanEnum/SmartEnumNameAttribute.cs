using System;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LeanEnum
{
    /// <summary>
    /// A <see cref="ValidationAttribute"/> that ensures the provided value matches the
    /// <see cref="SmartEnum{TEnum}"/>.Name of a <see cref="SmartEnum{TEnum}"/>/<see cref="SmartEnum{TEnum,TValue}"/>.
    /// Nulls and non-<see cref="string"/> values are considered valid
    /// (add <see cref="RequiredAttribute"/> if you want the field to be required).
    /// </summary>
    public class SmartEnumNameAttribute : ValidationAttribute
    {
        private readonly bool _allowCaseInsensitiveMatch;
        private readonly SmartEnumType _smartEnumType;

        /// <param name="smartEnumType">The expected SmartEnum type.</param>
        /// <param name="propertyName">The name of the property that the attribute is being used on.</param>
        /// <param name="allowCaseInsensitiveMatch">
        ///     Unless this is true, only exact case matching the
        ///     <see cref="SmartEnum{TEnum}" /> Name will validate.
        /// </param>
        /// <param name="errorMessage">
        ///     Message template to show when validation fails. {0} is <paramref name="propertyName" /> and
        ///     {1} is the comma-separated list of SmartEnum names.
        /// </param>
        /// <exception cref="ArgumentNullException">When any of the constructor parameters are null.</exception>
        /// <exception cref="InvalidOperationException">
        ///     When <paramref name="smartEnumType" /> is not a
        ///     <see cref="SmartEnum{TEnum}" /> or <see cref="SmartEnum{TEnum,TValue}" />
        /// </exception>
        [SuppressMessage("Major Bug", "S3343:Caller information parameters should come at the end of the parameter list", Justification = "<Pending>")]
        public SmartEnumNameAttribute(
            [DynamicallyAccessedMembers(SmartEnumType.StaticConstructors)] Type smartEnumType,
            [CallerMemberName] string propertyName = null,
            bool allowCaseInsensitiveMatch = false,
            string errorMessage = "{0} must be one of: {1}"
        )
        {
            if (smartEnumType is null) throw new ArgumentNullException(nameof(smartEnumType));
            if (propertyName is null) throw new ArgumentNullException(nameof(propertyName));
            if (errorMessage is null) throw new ArgumentNullException(nameof(errorMessage));
            if (!SmartEnumType.TryGet(smartEnumType, out _smartEnumType) || _smartEnumType.IsFlag)
                throw new InvalidOperationException($"{nameof(smartEnumType)} must be a SmartEnum.");
            _allowCaseInsensitiveMatch = allowCaseInsensitiveMatch;
            ErrorMessage = string.Format(errorMessage, propertyName, string.Join(", ", _smartEnumType.Names));
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool IsValid(object value)
        {
            if (value is not string name) return true;

            return _allowCaseInsensitiveMatch
                ? _smartEnumType.Names.Contains(name, StringComparer.InvariantCultureIgnoreCase)
                : _smartEnumType.Names.Contains(name);
        }
    }
}

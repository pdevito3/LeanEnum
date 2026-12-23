using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace LeanEnum.ModelBinding
{
    public class SmartEnumModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            if (bindingContext == null)
                throw new ArgumentNullException(nameof(bindingContext));

            Type modelType = bindingContext.ModelMetadata.ModelType;

            if (!SmartEnumType.TryGet(modelType, out var smartEnumType) || smartEnumType.IsFlag)
                throw new ArgumentException($"{modelType} is not a SmartEnum");

            string propertyName = bindingContext.ModelName;
            ValueProviderResult valueProviderResult = bindingContext.ValueProvider.GetValue(propertyName);
            if (valueProviderResult == ValueProviderResult.None)
                return Task.CompletedTask;

            bindingContext.ModelState.SetModelValue(propertyName, valueProviderResult);

            string enumKeyName = valueProviderResult.FirstValue;

            if (string.IsNullOrEmpty(enumKeyName))
                return Task.CompletedTask;

            bindingContext.Result = ModelBindingResult.Success(smartEnumType.Accept(new FindByName(enumKeyName)));
            return Task.CompletedTask;
        }

        private sealed class FindByName : ISmartEnumVisitor<object>
        {
            private readonly string _name;

            public FindByName(string name) => _name = name;

            public object Visit<
                [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
                where TEnum : SmartEnum<TEnum, TValue>
                where TValue : IEquatable<TValue>, IComparable<TValue> =>
                SmartEnum<TEnum, TValue>.FromName(_name, ignoreCase: true);

            public object VisitFlag<
                [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
                where TEnum : SmartFlagEnum<TEnum, TValue>
                where TValue : IEquatable<TValue>, IComparable<TValue> =>
                throw new NotSupportedException();
        }
    }
}

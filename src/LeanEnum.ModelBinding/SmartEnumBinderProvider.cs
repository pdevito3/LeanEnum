using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using System;

namespace LeanEnum.ModelBinding
{
    public class SmartEnumBinderProvider : IModelBinderProvider
    {
        public IModelBinder GetBinder(ModelBinderProviderContext context)
        {
            if (context is null)
                throw new ArgumentNullException(nameof(context));

            if (SmartEnumType.TryGet(context.Metadata.ModelType, out var type) && !type.IsFlag)
                return new BinderTypeModelBinder(typeof(SmartEnumModelBinder));

            return null;
        }
    }
}

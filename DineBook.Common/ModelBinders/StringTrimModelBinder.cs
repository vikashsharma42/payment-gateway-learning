using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Threading.Tasks;
using System;

namespace DineBook.Common.ModelBinders
{
    public class StringTrimModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            ArgumentNullException.ThrowIfNull(bindingContext);

            var modelName = bindingContext.ModelName;
            if (string.IsNullOrWhiteSpace(modelName))
            {
                return Task.CompletedTask;
            }

            var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);
            if (valueProviderResult == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            var trimmedValue = valueProviderResult.FirstValue?.Trim();

            // check if the trimmed value is null or empty, and if so assign null instead of an empty string
            bindingContext.Result = ModelBindingResult.Success(string.IsNullOrEmpty(trimmedValue) ? null : trimmedValue);
            return Task.CompletedTask;
        }
    }
}
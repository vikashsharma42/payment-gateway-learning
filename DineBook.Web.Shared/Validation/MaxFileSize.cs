using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using DineBook.Common.Extensions;
using System;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Shared.Validation
{
    public sealed class MaxFileSizeAttribute : ValidationAttribute, IClientModelValidator
    {
        public long MaxFileSize { get; }

        public MaxFileSizeAttribute(long maxFileSize)
        {
            MaxFileSize = maxFileSize;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value is IFormFile file)
            {
                if (file.Length > MaxFileSize)
                {
                    return new ValidationResult(GetErrorMessage());
                }
            }

            return ValidationResult.Success;
        }

        private string GetErrorMessage()
        {
            return $"Please select a file less than {MaxFileSize.ToDisplayFileSize()}";
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // Check if the "data-val" attribute exists before adding it
            if (!context.Attributes.ContainsKey("data-val"))
            {
                context.Attributes.Add("data-val", "true");
            }

            context.Attributes.Add("data-val-maxfilesize", GetErrorMessage());
            context.Attributes.Add("data-val-maxfilesize-size", $"{MaxFileSize}");
        }
    }
}
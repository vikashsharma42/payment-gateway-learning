using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace DineBook.Web.Admin.Validation;
{
    public sealed class AllowedFileExtensionsAttribute : ValidationAttribute, IClientModelValidator
    {
        public string[] AllowedExtensions { get; }

        public AllowedFileExtensionsAttribute(params string[] allowedExtensions)
        {
            AllowedExtensions = allowedExtensions;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value is IFormFile file)
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(extension))
                {
                    return new ValidationResult(GetErrorMessage());
                }
            }

            return ValidationResult.Success;
        }

        private string GetErrorMessage()
        {
            return $"Only the following file extensions are allowed: {string.Join(", ", AllowedExtensions)}";
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // Check if the "data-val" attribute exists before adding it
            if (!context.Attributes.ContainsKey("data-val"))
            {
                context.Attributes.Add("data-val", "true");
            }

            context.Attributes.Add("data-val-fileextensions", GetErrorMessage());
            context.Attributes.Add("data-val-fileextensions-filetypes", string.Join(",", AllowedExtensions));

            // Add the accept attribute to the input element
            context.Attributes.Add("accept", string.Join(",", AllowedExtensions));
        }
    }
}
using System;

namespace DineBook.Common.Filters
{
    // Marks a page handler that AJAX validation must not answer (for example a remote name check that posts one field).
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SkipValidationAttribute : Attribute
    {
    }
}

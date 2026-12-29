using System;

namespace DineBook.Common.Filters
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class AllowHtmlAttribute : Attribute
    {
    }
}
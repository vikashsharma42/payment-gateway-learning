using PhoneNumbers;
using System;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Admin.Validation
{
    // Same rule as the reference project: the value is parsed with libphonenumber and must be a valid number.
    // The value is stored as the browser posts it (the full number with its + and dial code).
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class PhoneNumberAttribute : ValidationAttribute
    {
        public PhoneNumberAttribute() : base("Invalid phone number") { }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrEmpty(value.ToString()))
                return true;

            var phoneNumberUtil = PhoneNumberUtil.GetInstance();
            try
            {
                var number = phoneNumberUtil.Parse(value.ToString(), "IN");
                return phoneNumberUtil.IsValidNumber(number);
            }
            catch (NumberParseException)
            {
                return false;
            }
        }
    }
}

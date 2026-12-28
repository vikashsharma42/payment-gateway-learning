using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DineBook.Common.DataTables.Implementation
{
    public class JsonStringEnumDisplayConverter : JsonConverterFactory
    {
        private readonly JsonNamingPolicy _namingPolicy;
        private readonly bool _allowIntegerValues;
        private readonly JsonStringEnumConverter _baseConverter;

        public JsonStringEnumDisplayConverter() : this(null, true) { }

        public JsonStringEnumDisplayConverter(JsonNamingPolicy namingPolicy = null, bool allowIntegerValues = true)
        {
            _namingPolicy = namingPolicy;
            _allowIntegerValues = allowIntegerValues;
            _baseConverter = new JsonStringEnumConverter(namingPolicy, allowIntegerValues);
        }

        public override bool CanConvert(Type typeToConvert)
        {
            return _baseConverter.CanConvert(typeToConvert);
        }

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            var dictionary = typeToConvert.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => new { field.Name, DisplayName = field.GetCustomAttribute<DisplayAttribute>()?.Name })
                .Where(x => x.DisplayName != null)
                .ToDictionary(x => x.Name, x => x.DisplayName);

            return dictionary.Count > 0
                ? new JsonStringEnumConverter(new DictionaryLookupNamingPolicy(dictionary, _namingPolicy), _allowIntegerValues).CreateConverter(typeToConvert, options)
                : _baseConverter.CreateConverter(typeToConvert, options);
        }
    }

    public class JsonNamingPolicyDecorator : JsonNamingPolicy
    {
        private readonly JsonNamingPolicy _underlyingNamingPolicy;

        public JsonNamingPolicyDecorator(JsonNamingPolicy underlyingNamingPolicy)
        {
            _underlyingNamingPolicy = underlyingNamingPolicy;
        }

        public override string ConvertName(string name)
        {
            return _underlyingNamingPolicy?.ConvertName(name) ?? name;
        }
    }

    internal sealed class DictionaryLookupNamingPolicy : JsonNamingPolicyDecorator
    {
        private readonly Dictionary<string, string> _dictionary;

        public DictionaryLookupNamingPolicy(Dictionary<string, string> dictionary, JsonNamingPolicy underlyingNamingPolicy) : base(underlyingNamingPolicy)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
        }

        public override string ConvertName(string name)
        {
            return _dictionary.TryGetValue(name, out var value) ? value : base.ConvertName(name);
        }
    }
}
#nullable enable
namespace Izayoi.Izsd.Serialization
{
    using System;
    using System.Text.Json;

    public sealed class IzsdDeserializerOptions
    {
        private int _maxDepth;

        public bool PropertyNameCaseInsensitive { get; set; } = true;

        public JsonNamingPolicy? PropertyNamingPolicy { get; set; }

        public int MaxDepth
        {
            get => _maxDepth;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Maximum depth cannot be negative.");
                }

                _maxDepth = value;
            }
        }

        internal JsonSerializerOptions ToJsonSerializerOptions()
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = PropertyNameCaseInsensitive,
                PropertyNamingPolicy = PropertyNamingPolicy,
                MaxDepth = MaxDepth
            };

#if NET6_0 && !NET7_0_OR_GREATER
            options.Converters.Add(new DateOnlyJsonConverter());
            options.Converters.Add(new TimeOnlyJsonConverter());
#endif

            return options;
        }

        internal JsonDocumentOptions ToJsonDocumentOptions() => new JsonDocumentOptions
        {
            MaxDepth = MaxDepth
        };
    }
}

#nullable enable
namespace Izayoi.Izsd.Serialization
{
    using Izayoi.Izsd;
    using Izayoi.Izsd.Internal;
    using Izayoi.Izsd.Internal.Serialization;
    using Izayoi.Izsd.Serialization.Attributes;
    using Izayoi.Izsd.Validation;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>Serializes CLR models into IZSD documents.</summary>
    /// <remarks>Each root model type must declare an <see cref="IzsdSchemaAttribute"/>. Public properties are written in declaration order.</remarks>
    public static class IzsdSerializer
    {
        /// <summary>Serializes one record or a collection of root records to an IZSD document.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        /// <exception cref="IzsdFormatException">The value cannot be serialized as an IZSD document.</exception>
        public static string Serialize<T>(T value, IzsdSerializerOptions? options = null)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(value), value);

            try
            {
                Type targetType = typeof(T);

                Type? elementType = IzsdSerializationContext.GetCollectionElementType(targetType);

                object?[] records = elementType is null
                    ? new object?[] { value }
                    : ((IEnumerable)value!).Cast<object?>().ToArray();

                Type recordType = elementType ?? targetType;

                if (records.Any(record => record is null))
                {
                    throw new IzsdFormatException("Root records cannot be null.");
                }

                IzsdSerializerOptions serializerOptions = options ?? new IzsdSerializerOptions();

                IzsdSerializationContext context = new IzsdSerializationContext(serializerOptions);

                JsonArray document = context.BuildDocument(records, recordType, isCollection: elementType is not null);

                string json = JsonSerializer.Serialize(document, serializerOptions.ToJsonSerializerOptions());

                IReadOnlyList<IzsdValidationIssue> issues = IzsdDocumentValidator.Validate(json);

                ThrowHelper.ThrowExceptionIfHasValidationErrors(issues);

                return json;
            }
            catch (Exception exception) when (exception is not IzsdFormatException)
            {
                throw new IzsdFormatException($"Failed to serialize the IZSD document: {exception.Message}", exception);
            }
        }

        /// <summary>Serializes one record or a collection of root records to UTF-8 bytes.</summary>
        public static byte[] SerializeToUtf8Bytes<T>(T value, IzsdSerializerOptions? options = null)
            => Encoding.UTF8.GetBytes(Serialize(value, options));

        /// <summary>Asynchronously writes one record or a collection of root records to a writable stream.</summary>
        public static async Task SerializeAsync<T>(
            Stream destination,
            T value,
            IzsdSerializerOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ThrowHelper.ThrowExceptionIfArgumentIsNull(nameof(destination), destination);

            if (!destination.CanWrite)
            {
                throw new ArgumentException("The stream must be writable.", nameof(destination));
            }

            byte[] bytes = SerializeToUtf8Bytes(value, options);

            await destination.WriteAsync(bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
        }
    }
}

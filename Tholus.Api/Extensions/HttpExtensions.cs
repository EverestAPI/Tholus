namespace Tholus.Api.Extensions;

public static class HttpExtensions
{
    extension(HttpResponseMessage response)
    {
        /// <summary>
        ///   Throws an exception if the HTTP response's MIME type does not match the expected MIME type.
        /// </summary>
        /// <exception cref="InvalidDataException">
        ///   The HTTP response's MIME type does not match the expected MIME type.
        /// </exception>
        public void EnsureMimeType(string expectedMimeType)
        {
            string? mimeType = response.Content.Headers.ContentType?.MediaType;
            if (!mimeType?.Equals(expectedMimeType, StringComparison.OrdinalIgnoreCase) ?? true)
                throw new InvalidDataException($"Expected MIME type to be {expectedMimeType} but got {mimeType ?? "null"}.");
        }
    }
}

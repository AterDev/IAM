using Microsoft.OpenApi;

namespace ApiService.OpenApi;

// Microsoft.OpenApi 3.x models Const as string; write the validated numeric JSON literal.
internal sealed class NumericConstExtension(string value) : IOpenApiExtension
{
    public void Write(IOpenApiWriter writer, OpenApiSpecVersion version) => writer.WriteRaw(value);
}

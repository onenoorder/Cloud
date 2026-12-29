using EpicCloud.Api.Errors;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Api.Mapping;

public sealed class IdParser
{
    public Guid Parse(string value, string fieldName) =>
        Guid.TryParse(value, out Guid id) ? id : throw new ValidationException($"Invalid {fieldName}.");

}

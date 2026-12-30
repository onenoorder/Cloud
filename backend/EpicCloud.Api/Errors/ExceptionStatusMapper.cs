using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;

namespace EpicCloud.Api.Errors;

/// <summary>Strategy table: exception type to gRPC status code. Unlisted exceptions become Internal.</summary>
public sealed class ExceptionStatusMapper : IExceptionStatusMapper
{
    public const string ErrorCodeTrailer = "error-code";

    private const string InternalMessage = "An internal error occurred.";

    private static readonly (Type ExceptionType, StatusCode Code)[] Table =
    [
        (typeof(NotFoundException), StatusCode.NotFound),
        (typeof(ValidationException), StatusCode.InvalidArgument),
        (typeof(UnauthenticatedException), StatusCode.Unauthenticated),
        (typeof(PermissionDeniedException), StatusCode.PermissionDenied),
        (typeof(ConflictException), StatusCode.AlreadyExists),
        (typeof(QuotaExceededException), StatusCode.ResourceExhausted),
    ];

    public StatusCode MapStatusCode(Exception exception) =>
        Table.Where(entry => entry.ExceptionType.IsInstanceOfType(exception))
            .Select(entry => (StatusCode?)entry.Code)
            .FirstOrDefault() ?? StatusCode.Internal;

    public bool IsInternal(Exception exception) => MapStatusCode(exception) == StatusCode.Internal;

    public RpcException ToRpcException(Exception exception) =>
        new(new Status(MapStatusCode(exception), IsInternal(exception) ? InternalMessage : exception.Message), TrailersOf(exception));

    /// <summary>Clients tell apart PermissionDenied reasons (e.g. STORAGE_NOT_APPROVED) by the error-code trailer.</summary>
    private Metadata TrailersOf(Exception exception) =>
        exception is EpicCloudException known && !IsInternal(exception) ? new Metadata { { ErrorCodeTrailer, known.ErrorCode } } : [];
}

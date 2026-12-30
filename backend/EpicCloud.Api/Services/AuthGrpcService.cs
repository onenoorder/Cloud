using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Services;
using Grpc.Core;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Api.Services;

public sealed class AuthGrpcService(
    IAuthService auth,
    AuthMapper mapper,
    ICallerContextAccessor callers,
    IClientAddressResolver addresses) : AuthService.AuthServiceBase
{
    public override async Task<AuthResponse> Register(RegisterRequest request, ServerCallContext context) =>
        mapper.ToMessage(await auth.RegisterAsync(mapper.ToDto(request), context.CancellationToken));

    public override async Task<AuthResponse> Login(LoginRequest request, ServerCallContext context)
    {
        LoginDto dto = mapper.ToDto(request, addresses.Resolve(context));
        return mapper.ToMessage(await auth.LoginAsync(callers.Get(context), dto, context.CancellationToken));
    }

    public override async Task<AuthResponse> RefreshToken(RefreshTokenRequest request, ServerCallContext context) =>
        mapper.ToMessage(await auth.RefreshTokenAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken));

    public override async Task<CurrentUser> GetCurrentUser(Empty request, ServerCallContext context) =>
        mapper.ToMessage(await auth.GetCurrentUserAsync(callers.Get(context), context.CancellationToken));

    public override async Task<Empty> Logout(LogoutRequest request, ServerCallContext context)
    {
        await auth.LogoutAsync(mapper.ToDto(request), context.CancellationToken);
        return new Empty();
    }

    public override async Task<Empty> ChangePassword(ChangePasswordRequest request, ServerCallContext context)
    {
        await auth.ChangePasswordAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return new Empty();
    }
}

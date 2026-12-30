using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

public interface ILoginAuthenticator
{
    /// <summary>Returns the authenticated user or throws a generic UnauthenticatedException.</summary>
    /// <remarks>A remote admin login is rejected before any password check and does not count as a failed attempt.</remarks>
    Task<User> AuthenticateAsync(LoginDto request, bool isLocalRequest, CancellationToken cancellationToken);
}

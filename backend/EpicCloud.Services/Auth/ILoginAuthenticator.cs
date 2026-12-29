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
    Task<User> AuthenticateAsync(LoginDto request, CancellationToken cancellationToken);
}

using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

public interface IAuthTokenIssuer
{
    Task<AuthResultDto> IssueAsync(User user, CancellationToken cancellationToken);
}

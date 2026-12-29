using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Repositories;

public interface IPasswordPolicy
{
    /// <summary>Throws ValidationException when shorter than 12 characters or on the common-password list.</summary>
    void EnsureAcceptable(string password);
}

using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using Google.Protobuf.WellKnownTypes;

namespace EpicCloud.Api.Mapping;

public sealed class AdminMapper(IdParser ids)
{
    public UserSummary ToMessage(UserSummaryDto dto) => new()
    {
        Id = dto.Id.ToString(),
        UserName = dto.UserName,
        StorageApproved = dto.StorageApproved,
        UsedBytes = dto.UsedBytes,
        QuotaBytes = dto.QuotaBytes,
        CreatedAt = Timestamp.FromDateTimeOffset(dto.CreatedAt),
    };

    public UserList ToMessage(IReadOnlyList<UserSummaryDto> dtos)
    {
        UserList list = new();
        list.Users.AddRange(dtos.Select(ToMessage));
        return list;
    }

    public SetStorageAccessDto ToDto(SetStorageAccessRequest request) =>
        new(ids.Parse(request.UserId, "user_id"), request.Approved);

    public SetQuotaDto ToDto(SetQuotaRequest request) =>
        new(ids.Parse(request.UserId, "user_id"), request.QuotaBytes);

    public Guid ToUserId(DeleteUserRequest request) => ids.Parse(request.UserId, "user_id");
}

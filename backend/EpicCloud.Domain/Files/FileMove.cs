using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

internal sealed record FileMove(FileItem File, StorageLocation Source, StorageLocation Target);

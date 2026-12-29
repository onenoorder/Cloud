using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Services;

/// <summary>Streams a download as chunks; the first message carries the file metadata. Disposes the content stream.</summary>
public sealed class FileChunkStreamer(FileMapper mapper, IOptions<ApiOptions> options)
{
    public async Task StreamAsync(FileDownloadDto download, IServerStreamWriter<FileChunk> writer, CancellationToken cancellationToken)
    {
        await using Stream content = download.Content;
        await writer.WriteAsync(mapper.ToHeaderChunk(download), cancellationToken);
        await PumpAsync(content, writer, cancellationToken);
    }

    private async Task PumpAsync(Stream content, IServerStreamWriter<FileChunk> writer, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[options.Value.DownloadChunkSize];
        int read = await content.ReadAsync(buffer, cancellationToken);
        while (read > 0) read = await WriteAndReadNextAsync(content, buffer, read, writer, cancellationToken);
    }

    private async Task<int> WriteAndReadNextAsync(
        Stream content, byte[] buffer, int read, IServerStreamWriter<FileChunk> writer, CancellationToken cancellationToken)
    {
        await writer.WriteAsync(mapper.ToDataChunk(buffer, read), cancellationToken);
        return await content.ReadAsync(buffer, cancellationToken);
    }
}

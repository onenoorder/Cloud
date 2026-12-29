using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Tests;

public sealed class FileChunkStreamerTests
{
    private static readonly FileMapper Mapper = new(new IdParser());

    private static FileChunkStreamer StreamerWithChunk(int size) =>
        new(Mapper, Options.Create(new ApiOptions { DownloadChunkSize = size }));

    [Fact]
    public async Task StreamAsync_ContentLargerThanChunk_WritesHeaderThenDataChunks()
    {
        // Arrange
        TrackingStream content = new TrackingStream([1, 2, 3, 4, 5]);
        FakeStreamWriter<FileChunk> writer = new FakeStreamWriter<FileChunk>();

        // Act
        await StreamerWithChunk(2).StreamAsync(new FileDownloadDto("f", 5, "t", content), writer, CancellationToken.None);

        // Assert
        writer.Messages.Should().HaveCount(4);
        writer.Messages[0].File.Name.Should().Be("f");
        writer.Messages.Skip(1).SelectMany(m => m.Data.ToByteArray()).Should().Equal(1, 2, 3, 4, 5);
    }

    [Fact]
    public async Task StreamAsync_EmptyContent_WritesOnlyHeader()
    {
        // Arrange
        FakeStreamWriter<FileChunk> writer = new FakeStreamWriter<FileChunk>();

        // Act
        await StreamerWithChunk(4).StreamAsync(new FileDownloadDto("f", 0, "t", new TrackingStream([])), writer, CancellationToken.None);

        // Assert
        writer.Messages.Should().ContainSingle().Which.File.Name.Should().Be("f");
    }

    [Fact]
    public async Task StreamAsync_Completed_DisposesStream()
    {
        // Arrange
        TrackingStream content = new TrackingStream([1]);

        // Act
        await StreamerWithChunk(4).StreamAsync(new FileDownloadDto("f", 1, "t", content), new FakeStreamWriter<FileChunk>(), CancellationToken.None);

        // Assert
        content.IsDisposed.Should().BeTrue();
    }

    private sealed class TrackingStream(byte[] data) : MemoryStream(data)
    {
        public bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}

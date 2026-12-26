using System.Security.Claims;
using Dloizides.Content.Upload.AspNetCore.Http;
using Microsoft.AspNetCore.Http;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

public sealed class OriginalMembersTests
{
  private static readonly ContentUploadResponse Stored = new("c-9", "https://cdn.example/c-9.png");

  [Theory]
  [InlineData(null)]
  [InlineData("Web")]
  public async Task UploadWithOutcomeAsync_WhenOnlyUploadAsyncIsImplemented_ReturnsItsResponse(string? imageProfile)
  {
    var client = new OriginalClient(Stored);
    var upload = Upload(imageProfile);

    var outcome = await ((IContentUploadClient)client).UploadWithOutcomeAsync(upload, default);

    Assert.True(outcome.IsSuccess);
    Assert.Same(Stored, outcome.Value);
    Assert.Same(upload, client.Received);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("Web")]
  public async Task UploadWithOutcomeAsync_WhenOriginalUploadAsyncReturnsNull_ReturnsUpstreamFailed(string? imageProfile)
  {
    IContentUploadClient client = new OriginalClient(null);

    var outcome = await client.UploadWithOutcomeAsync(Upload(imageProfile), default);

    Assert.Equal(UploadFailure.UpstreamFailed, outcome.Failure);
    Assert.Null(outcome.Value);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("Web")]
  public async Task ProcessAsync_WhenOnlyTheOriginalOverloadIsImplemented_CallsItWithTheSameArguments(string? imageProfile)
  {
    var processor = new OriginalProcessor(UploadOutcome.Success(Stored));
    var user = new ClaimsPrincipal();
    var file = new FormFile(Stream.Null, 0, 0, "File", "photo.png");
    using var source = new CancellationTokenSource();

    var outcome = await ((IContentUploadProcessor)processor)
      .ProcessAsync(user, file, "Bearer test-token", imageProfile, source.Token);

    Assert.Same(Stored, outcome.Value);
    Assert.Equal(new ProcessCall(user, file, "Bearer test-token", source.Token), processor.Received);
  }

  private static ImageUpload Upload(string? imageProfile) =>
    new(Stream.Null, "photo.png", "image/png", "Bearer test-token") { ImageProfile = imageProfile };

  private sealed record ProcessCall(ClaimsPrincipal User, IFormFile? File, string? Authorization, CancellationToken Ct);

  private sealed class OriginalClient(ContentUploadResponse? stored) : IContentUploadClient
  {
    public ImageUpload? Received { get; private set; }

    public Task<ContentUploadResponse?> UploadAsync(ImageUpload upload, CancellationToken ct)
    {
      Received = upload;
      return Task.FromResult(stored);
    }
  }

  private sealed class OriginalProcessor(UploadOutcome outcome) : IContentUploadProcessor
  {
    public ProcessCall? Received { get; private set; }

    public Task<UploadOutcome> ProcessAsync(
        ClaimsPrincipal user, IFormFile? file, string? authorization, CancellationToken ct)
    {
      Received = new ProcessCall(user, file, authorization, ct);
      return Task.FromResult(outcome);
    }
  }
}

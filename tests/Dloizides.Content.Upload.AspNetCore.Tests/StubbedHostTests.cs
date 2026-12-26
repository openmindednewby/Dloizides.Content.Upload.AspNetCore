using System.Net;
using System.Security.Claims;
using Dloizides.Content.Upload.AspNetCore.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

public sealed class StubbedHostTests
{
  [Theory]
  [InlineData(null)]
  [InlineData("%20")]
  public async Task Post_WhenOnlyUploadAsyncIsStubbed_Returns201(string? blankProfile)
  {
    var stub = new StubbedClient(new ContentUploadResponse("c-9", "https://cdn.example/c-9.png"));

    var status = await PostAsync(s => s.AddSingleton<IContentUploadClient>(stub), blankProfile);

    Assert.Equal(HttpStatusCode.Created, status);
  }

  [Fact]
  public async Task Post_WhenStubbedUploadAsyncReturnsNull_Returns502()
  {
    var stub = new StubbedClient(null);

    var status = await PostAsync(s => s.AddSingleton<IContentUploadClient>(stub), null);

    Assert.Equal(HttpStatusCode.BadGateway, status);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("%20")]
  public async Task Post_WhenOnlyTheOriginalProcessAsyncIsStubbed_Returns201(string? blankProfile)
  {
    var stub = new StubbedProcessor(new ContentUploadResponse("c-9", "https://cdn.example/c-9.png"));

    var status = await PostAsync(s => s.AddSingleton<IContentUploadProcessor>(stub), blankProfile);

    Assert.Equal(HttpStatusCode.Created, status);
  }

  private static async Task<HttpStatusCode> PostAsync(Action<IServiceCollection> replaceServices, string? inQuery)
  {
    await using var host = new UploadTestHost(new FakeContentServiceHandler(), replaceServices);
    await host.StartAsync();
    using var response = await host.PostAsync(inQuery, null);
    return response.StatusCode;
  }

  private sealed class StubbedClient(ContentUploadResponse? stored) : IContentUploadClient
  {
    public Task<ContentUploadResponse?> UploadAsync(ImageUpload upload, CancellationToken ct) => Task.FromResult(stored);

    public Task<UploadOutcome> UploadWithOutcomeAsync(ImageUpload upload, CancellationToken ct) =>
      Task.FromResult<UploadOutcome>(null!);
  }

  private sealed class StubbedProcessor(ContentUploadResponse stored) : IContentUploadProcessor
  {
    public Task<UploadOutcome> ProcessAsync(
        ClaimsPrincipal user, IFormFile? file, string? authorization, CancellationToken ct) =>
      Task.FromResult(UploadOutcome.Success(stored));

    public Task<UploadOutcome> ProcessAsync(
        ClaimsPrincipal user, IFormFile? file, string? authorization, string? imageProfile, CancellationToken ct) =>
      Task.FromResult<UploadOutcome>(null!);
  }
}

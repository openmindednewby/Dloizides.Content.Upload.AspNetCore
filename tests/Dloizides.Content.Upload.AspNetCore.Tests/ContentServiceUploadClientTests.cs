using System.Net;
using System.Text.RegularExpressions;
using Dloizides.Content.Upload.AspNetCore.Extensions;
using Dloizides.Content.Upload.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

public sealed class ContentServiceUploadClientTests : IDisposable
{
  private readonly FakeContentServiceHandler _handler = new();
  private readonly ServiceProvider _provider;
  private readonly IContentUploadClient _client;

  public ContentServiceUploadClientTests()
  {
    var services = new ServiceCollection().AddLogging();
    services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => _handler));
    services.AddContentUpload(o =>
    {
      o.Route = "/uploads/image";
      o.AllowedRoles = ["Uploader"];
      o.ContentServiceBaseUrl = new Uri("http://content-api:8080");
      o.PublicBaseUrl = new Uri("https://content-api.example.com");
    });
    _provider = services.BuildServiceProvider();
    _client = _provider.GetRequiredService<IContentUploadClient>();
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData(" ")]
  public async Task UploadWithOutcomeAsync_WithoutImageProfile_SendsOnlyTheOriginalFields(string? imageProfile)
  {
    var outcome = await _client.UploadWithOutcomeAsync(Upload(imageProfile), default);

    Assert.True(outcome.IsSuccess);
    Assert.Equal(["File", "Category", "IsPublic"], SentFieldNames());
  }

  [Fact]
  public async Task UploadWithOutcomeAsync_WithImageProfile_SendsItUpstream()
  {
    var outcome = await _client.UploadWithOutcomeAsync(Upload("Web"), default);

    Assert.True(outcome.IsSuccess);
    Assert.Equal(["File", "Category", "IsPublic", "imageProfile"], SentFieldNames());
    Assert.Contains("name=imageProfile\r\n\r\nWeb\r\n", _handler.LastBody);
  }

  [Theory]
  [InlineData("Web", HttpStatusCode.BadRequest, UploadFailure.NotAnImage)]
  [InlineData(null, HttpStatusCode.BadRequest, UploadFailure.UpstreamFailed)]
  [InlineData("Web", HttpStatusCode.Unauthorized, UploadFailure.UpstreamFailed)]
  [InlineData("Web", HttpStatusCode.ServiceUnavailable, UploadFailure.UpstreamFailed)]
  [InlineData("Web", HttpStatusCode.TooManyRequests, UploadFailure.TooManyUploads)]
  [InlineData(null, HttpStatusCode.TooManyRequests, UploadFailure.TooManyUploads)]
  public async Task UploadWithOutcomeAsync_WhenContentServiceRefuses_ReturnsTheMatchingFailure(
      string? imageProfile, HttpStatusCode upstream, UploadFailure expected)
  {
    _handler.Status = upstream;

    var outcome = await _client.UploadWithOutcomeAsync(Upload(imageProfile), default);

    Assert.Equal(expected, outcome.Failure);
  }

  [Fact]
  public async Task UploadAsync_WhenCalledDirectlyByTheHost_ReturnsAddressBuiltFromPublicBaseUrl()
  {
    var response = await _client.UploadAsync(Upload("Web"), default);

    Assert.Equal(new ContentUploadResponse("c-1", "https://content-api.example.com/api/v1/content/c-1/public-download"), response);
  }

  [Fact]
  public async Task UploadAsync_WhenContentServiceReturns400_ReturnsNull()
  {
    _handler.Status = HttpStatusCode.BadRequest;

    var response = await _client.UploadAsync(Upload("Web"), default);

    Assert.Null(response);
  }

  public void Dispose() => _provider.Dispose();

  private static ImageUpload Upload(string? imageProfile) =>
    new(new MemoryStream([0x89, 0x50, 0x4E, 0x47]), "photo.png", "image/png", "Bearer test-token")
    {
      ImageProfile = imageProfile,
    };

  private string[] SentFieldNames() =>
    Regex.Matches(_handler.LastBody, @"form-data; name=(\w+)").Select(m => m.Groups[1].Value).ToArray();
}

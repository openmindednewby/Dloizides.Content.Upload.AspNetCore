using System.Net;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

public sealed class ContentUploadEndpointTests : IAsyncLifetime
{
  private readonly FakeContentServiceHandler _handler = new();
  private readonly UploadTestHost _host;

  public ContentUploadEndpointTests() => _host = new UploadTestHost(_handler);

  public Task InitializeAsync() => _host.StartAsync();

  public async Task DisposeAsync() => await _host.DisposeAsync();

  [Theory]
  [InlineData("Web", null)]
  [InlineData(null, "Web")]
  public async Task Post_WithImageProfileInQueryOrForm_SendsItUpstream(string? inQuery, string? inForm)
  {
    using var response = await _host.PostAsync(inQuery, inForm);

    Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    Assert.Contains("name=imageProfile\r\n\r\nWeb\r\n", _handler.LastBody);
  }

  [Fact]
  public async Task Post_WithoutImageProfile_SendsNoProfileUpstream()
  {
    using var response = await _host.PostAsync(null, null);

    Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    Assert.Contains("name=IsPublic", _handler.LastBody);
    Assert.DoesNotContain("imageProfile", _handler.LastBody);
  }

  [Fact]
  public async Task Post_WhenContentServiceRefusesTheProfiledImage_Returns415WithClearMessage()
  {
    _handler.Status = HttpStatusCode.BadRequest;

    using var response = await _host.PostAsync("Web", null);

    Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    Assert.Contains("not a picture we can read", await response.Content.ReadAsStringAsync());
  }

  [Theory]
  [InlineData(null, HttpStatusCode.BadRequest)]
  [InlineData("Web", HttpStatusCode.InternalServerError)]
  public async Task Post_WhenContentServiceFailsOtherwise_Returns502(string? inQuery, HttpStatusCode upstream)
  {
    _handler.Status = upstream;

    using var response = await _host.PostAsync(inQuery, null);

    Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
  }
}

using System.Net;
using System.Net.Http.Headers;
using Dloizides.Content.Upload.AspNetCore.Extensions;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

internal sealed class UploadTestHost : IAsyncDisposable
{
  private const string Route = "/uploads/image";

  private static readonly byte[] PngBytes =
    [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52];

  private readonly HttpClient _http = new();
  private readonly WebApplication _app;

  public UploadTestHost(HttpMessageHandler contentService, Action<IServiceCollection>? replaceServices = null)
  {
    var builder = WebApplication.CreateSlimBuilder();
    builder.Logging.ClearProviders();
    builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
    builder.Services.AddAuthentication(TestAuthHandler.SchemeName)
      .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
    builder.Services.AddAuthorization();
    builder.Services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => contentService));
    builder.Services.AddContentUpload(o =>
    {
      o.Route = Route;
      o.AllowedRoles = [TestAuthHandler.UploaderRole];
      o.ContentServiceBaseUrl = new Uri("http://content-api:8080");
    });
    builder.Services.AddFastEndpoints(o =>
    {
      o.DisableAutoDiscovery = true;
      o.Assemblies = [typeof(ContentUploadEndpoint).Assembly];
    });
    replaceServices?.Invoke(builder.Services);
    _app = builder.Build();
    _app.UseAuthentication();
    _app.UseAuthorization();
    _app.UseFastEndpoints();
  }

  public async Task StartAsync()
  {
    await _app.StartAsync();
    _http.BaseAddress = new Uri(_app.Urls.Single());
  }

  public async Task<HttpResponseMessage> PostAsync(string? inQuery, string? inForm)
  {
    using var form = new MultipartFormDataContent();
    var file = new ByteArrayContent(PngBytes);
    file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    form.Add(file, "File", "photo.png");
    if (inForm is not null)
      form.Add(new StringContent(inForm), "imageProfile");
    var address = inQuery is null ? Route : $"{Route}?imageProfile={inQuery}";
    return await _http.PostAsync(address, form);
  }

  public async ValueTask DisposeAsync()
  {
    _http.Dispose();
    await _app.DisposeAsync();
  }
}

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dloizides.Content.Upload.AspNetCore.Tests;

internal sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
  public const string SchemeName = "Test";
  public const string UploaderRole = "Uploader";

  protected override Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    Claim[] claims = [new(ClaimTypes.Role, UploaderRole), new(ContentUploadOptions.DefaultTenantClaimType, "t-1")];
    var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
    return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
  }
}

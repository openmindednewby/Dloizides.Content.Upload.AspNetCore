using Microsoft.AspNetCore.Http;

namespace Dloizides.Content.Upload.AspNetCore;

/// <summary>Multipart request: one file part named <c>File</c>, plus an optional <c>imageProfile</c>.</summary>
public sealed class ContentUploadRequest
{
  /// <summary>The uploaded image.</summary>
  public IFormFile? File { get; set; }

  /// <summary>Optional image profile, from the query string or the form, passed to ContentService unchanged.</summary>
  public string? ImageProfile { get; set; }
}

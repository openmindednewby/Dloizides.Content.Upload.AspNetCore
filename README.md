# Dloizides.Content.Upload.AspNetCore

A FastEndpoints image-upload endpoint that stores the file in ContentService and returns its
public URL. The host decides the route and which roles may upload, so a product can narrow
uploads to, say, organizers, which ContentService's shared `admin`/`user` roles cannot express.

## What it enforces

| Check | Result |
|---|---|
| Caller has none of `AllowedRoles`, or no tenant claim | 403 |
| No `File` part, or an empty file | 400 |
| File larger than `MaxBytes` (default 10 MB) | 413 |
| Magic bytes are not PNG, JPEG, GIF or WebP, or the declared type is not `image/*` | 415 |
| An `imageProfile` was sent and ContentService answers 400 (1.2.0) | 415 |
| An `imageProfile` was sent and ContentService answers 429, too many uploads (1.3.0) | 429 |
| ContentService refuses for any other reason, or returns no URL | 502 |
| Success | 201 `{ "contentId": "...", "url": "https://..." }` |

SVG is rejected on purpose (it can carry script). The file is sent upstream with the media type
the bytes prove and a matching extension, never the client's claim.

The caller's `Authorization` header is forwarded unchanged. ContentService takes the tenant from
that token and prefixes the blob path with it, so one tenant cannot write into another's folder.

## Use

```csharp
using Dloizides.Content.Upload.AspNetCore.Extensions;

builder.Services.AddContentUpload(o =>
{
    o.Route = "/admin/uploads/image";
    o.AllowedRoles = ["Organizer", "TenantOwner"];
    o.ContentServiceBaseUrl = new Uri(builder.Configuration["Services:ContentApi"]!);
    // optional: o.MaxBytes, o.TenantClaimType ("tenantId"), o.UploadPath ("api/v1/content/upload")
    // optional (1.1.0): o.PublicBaseUrl = new Uri("https://content-api.dloizides.com");
});
```

ContentService's own `url` can be a cluster-internal storage address (e.g.
`http://seaweedfs-s3:8333/...`) that a browser cannot load. Set `PublicBaseUrl` (https only) and the
endpoint returns `{PublicBaseUrl}/{PublicDownloadPath}` instead, where `PublicDownloadPath`
defaults to `api/v1/content/{contentId}/public-download`. Unset, the upstream `url` is returned as-is.

`AddContentUpload` validates the options at startup and throws `InvalidOperationException` when
`Route`, `AllowedRoles` or `ContentServiceBaseUrl` is missing.

FastEndpoints finds `ContentUploadEndpoint` by assembly scan. A host that sets
`o.Assemblies` explicitly must include `typeof(ContentUploadEndpoint).Assembly`.

## Image profile (1.2.0)

Send an optional `imageProfile`, in the query string or as a form field, to ask ContentService to
process the image before storing it: `POST {Route}?imageProfile=Web`. The value is passed on
unchanged; ContentService decides which profiles exist. Without it, requests and answers are the
same as in 1.1.0.

## Upload from host code

`AddContentUpload` also registers `IContentUploadClient`, so a host can store an image without
going through the endpoint. The returned URL is built from `PublicBaseUrl` in the same way.

```csharp
var upload = new ImageUpload(stream, "photo.png", "image/png", authorizationHeader) { ImageProfile = "Web" };
var outcome = await client.UploadWithOutcomeAsync(upload, ct);
```

`UploadWithOutcomeAsync` (1.2.0) says why an upload failed; `UploadAsync` returns `null` instead.
`UploadFailure.TooManyUploads` (1.3.0) means ContentService's upload limit is reached: wait and send it again.
Both throw when ContentService cannot be reached or the call times out, as in 1.1.0.
The client does not check roles, size or magic bytes: the host does that before calling it.

## Publish

First release: `NuGetPackages/publish-first.ps1 -Package Dloizides.Content.Upload.AspNetCore`.
Later releases: set the new version in `Directory.Build.props`, commit, then run
`./publish.ps1 -NoBump`, which publishes exactly that version. `-Bump` would raise it once more.

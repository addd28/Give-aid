using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;

[ApiController, AllowAnonymous, Route("api/site-document")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PublicDocumentsController(PublicDocumentService documents) : ControllerBase
{
    [HttpGet]
    public Task<PublicDocument> Get([FromQuery] string path, CancellationToken ct)
    {
        Response.Headers["X-Robots-Tag"] = "noindex";
        return documents.Build(path, ct);
    }
}

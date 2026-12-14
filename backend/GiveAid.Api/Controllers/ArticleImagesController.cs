using System.Security.Claims;
using GiveAid.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Controllers;
[ApiController,Route("api/admin/article-images"),Authorize(Roles="Admin")]
public sealed class ArticleImagesController(GalleryService gallery) : ControllerBase
{
    [HttpPost,Consumes("multipart/form-data"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<IActionResult> Upload(IFormFile file,CancellationToken ct)
    {
        var url = await gallery.UploadArticle(file,int.Parse(User.FindFirstValue("sub")!),ct);
        Response.Headers.CacheControl="no-store";
        return Created(url,new { ImageUrl=url });
    }
}

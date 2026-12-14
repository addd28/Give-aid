using System.Data;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class ProgrammeCoverService(GiveAidDbContext db, ProgrammeService programmes, GalleryService gallery)
{
    public async Task<ProgrammeResponse> Save(int? id, ProgrammeWithCoverRequest input, CancellationToken ct, int? authorId = null)
    {
        string? newImageUrl = null;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var saved = await programmes.Save(id, input, ct, authorId);
            if (input.CoverFile is {} file)
            {
                var image = await gallery.Upload(new GalleryUploadRequest { ProgrammeId = saved.Id, File = file }, ct,
                    imageUrl => newImageUrl = imageUrl);
                var programme = db.Programmes.Local.Single(x => x.Id == saved.Id);
                programme.CoverImageUrl = image.ImageUrl;
                await db.SaveChangesAsync(ct);
                saved = await programmes.AdminDetail(saved.Id, ct);
            }
            await transaction.CommitAsync(ct);
            return saved;
        }
        catch
        {
            // The file system does not participate in the SQL transaction.
            // Remember the file as soon as it exists, including failures while writing it.
            // A failed commit can leave its outcome unknown. Only remove the file
            // after a confirmed rollback, so a committed cover never loses its bytes.
            await transaction.RollbackAsync(CancellationToken.None);
            if (newImageUrl is not null) gallery.DeleteStoredImage(newImageUrl);
            throw;
        }
    }
}

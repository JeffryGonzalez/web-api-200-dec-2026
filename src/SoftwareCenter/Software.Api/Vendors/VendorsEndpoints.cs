using Marten;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Software.Api.Vendors;

public static class VendorEndpoints
{
    public static IEndpointRouteBuilder MapVendorEndpoints(this IEndpointRouteBuilder app)
    {
        var vendors = app.MapGroup("/vendors");

        vendors.MapPost("", AddVendorAsync).RequireAuthorization("SoftwareCenterManager");

        vendors.MapGet("/{id:guid}", GetByIdAsync);

        vendors.MapGet("", GetVendorsAsync);
        vendors.MapDelete("/{id:guid}", DeleteAsync);
        vendors.MapPut("/{id:guid}/point-of-contact", ReplacePointOfContactAsync);

        return app;
    }

    private static async Task<Created<VendorDetailsModel>> AddVendorAsync(
        VendorCreateModel request,
        ILogger<VendorEntity> logger, // A static class can't be a type argument, so not ILogger<VendorEndpoints>
        IDocumentSession session,
        ILookupRequestingUsers userLookup,
        TimeProvider clock)
    {
        var entity = new VendorEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Url = request.Url,
            PointOfContact = request.PointOfContact,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = userLookup.GetRequestingUserId()
        };

        logger.LogInformation("Just added a new vendor {vendor}", entity.Name);
        session.Store(entity);
        await session.SaveChangesAsync();
        var response = new VendorDetailsModel
        {
            Id = entity.Id,
            Name = entity.Name,
            PointOfContact = entity.PointOfContact,
            Url = entity.Url,
        };
        return TypedResults.Created($"/vendors/{entity.Id}", response);
    }

    private static async Task<Results<Ok<VendorDetailsModel>, NotFound>> GetByIdAsync(
        Guid id,
        IDocumentSession session)
    {
        var saved = await session.Query<VendorEntity>()
            .Where(v => v.Id == id)
            .Select(v => new VendorDetailsModel
            {
                Name = v.Name,
                PointOfContact = v.PointOfContact,
                Url = v.Url,
                Id = v.Id
            })
            .SingleOrDefaultAsync();

        return saved switch
        {
            null => TypedResults.NotFound(), // 404
            _ => TypedResults.Ok(saved) // 200 - with the data.
        };
    }

    private static async Task<Ok<VendorSummary>> GetVendorsAsync(
        IDocumentSession session,
        CancellationToken token,
        int page = 1,
        int pageSize = 10)
    {
        var results = await session.Query<VendorEntity>()
            .OrderBy(v => v.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VendorSummaryModel
            {
                Id = v.Id,
                Name = v.Name,
                Url = v.Url
            })
            .ToListAsync(token);

        var response = new VendorSummary
        {
            Vendors = results,
            Page = page,
            PageSize = pageSize
        };
        return TypedResults.Ok(response);
    }

    private static async Task<NoContent> DeleteAsync(Guid id, IDocumentSession session)
    {
        // only the person that created it can delete it - otherwise 403
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> ReplacePointOfContactAsync(
        Guid id,
        IDocumentSession session,
        VendorPointOfContact request)
    {
        // if the vendor does not exist, return 404
        //
        return TypedResults.NoContent();
    }
}

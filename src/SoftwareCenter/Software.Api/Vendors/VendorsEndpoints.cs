using JasperFx;
using Marten;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Data;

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
        IDocumentSession session,
        HttpResponse response)
    {
        var saved = await session.Query<VendorEntity>()
            .Where(v => v.Id == id)
           
            .SingleOrDefaultAsync();

        if(saved is null)
        {
            return TypedResults.NotFound();
        }
        response.Headers.ETag = ETagFor(saved);

        return TypedResults.Ok(new VendorDetailsModel
        {
            Id = saved.Id,
            Name = saved.Name,
            PointOfContact = saved.PointOfContact,
            Url = saved.Url
        });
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

    // DELETE /vendors/{guid} -> "Fine"
    // GET /vendors/{guid} -> 404
    private static async Task<NoContent> DeleteAsync(Guid id, IDocumentSession session)
    {
        // go find the vendor with that id.
        // soft delete - don't always 
        // PERIODT.

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound<string>, StatusCodeHttpResult>> ReplacePointOfContactAsync(
        Guid id,
        IDocumentSession session,
        [FromHeader(Name ="If-Match")] string? ifMatch,
        VendorPointOfContact request,
        HttpResponse response
        )
    {

        if(ifMatch is null)
        {
            return TypedResults.StatusCode(StatusCodes.Status428PreconditionRequired);
        }
        // if the vendor does not exist, return 404
        //

        if(!Guid.TryParse(ifMatch.Trim('"'), out var version))
        {
            return TypedResults.StatusCode(StatusCodes.Status428PreconditionRequired);
        }


        var vendor = await session.Query<VendorEntity>()
            .Where(v => v.Id == id)


            .SingleOrDefaultAsync();


        if (vendor is null)
        {
            return TypedResults.NotFound("No Vendor with That Id");
        }
        vendor.Version = version;
        vendor.PointOfContact = request;
        session.Store(vendor);
        try
        {
            await session.SaveChangesAsync();
        }
        catch (ConcurrencyException)
        {

            return TypedResults.StatusCode(StatusCodes.Status412PreconditionFailed);
        }

        response.Headers.ETag = ETagFor(vendor);

        return TypedResults.NoContent();
    }

    private static string ETagFor(VendorEntity vendor) => $"\"{vendor.Version}\"";
}

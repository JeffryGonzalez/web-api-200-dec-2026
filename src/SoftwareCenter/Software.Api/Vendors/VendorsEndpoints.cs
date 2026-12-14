using Marten;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Software.Api.Vendors;

public static class VendorsEndpoints
{
    public static IEndpointRouteBuilder MapVendorEndpoints(this IEndpointRouteBuilder builder)
    {

        var group = builder.MapGroup("vendors");

        group.MapPost("", AddVendorAsync)
            .RequireAuthorization("SoftwareCenterManager")
            .WithDescription("Use this to add an vendor - if you are a manager");
        // magic happens here
        return builder;
    }

    //extension(IEndpointRouteBuilder builder)
    //{
    //    public static IEndpointRouteBuilder MapVendorEndpoints()
    //    {
    //        return builder;
    //    }
    //}



private static async Task<Created<VendorDetailsModel>> AddVendorAsync(
    VendorCreateModel request,
    IDocumentSession session,
    ILookupRequestingUsers userLookup,
    TimeProvider clock
    )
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

        //logger.LogInformation("Just added a new vendor {vendor}", entity.Name);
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
}
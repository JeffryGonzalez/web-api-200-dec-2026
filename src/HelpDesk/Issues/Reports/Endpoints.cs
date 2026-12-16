using Microsoft.AspNetCore.Http.HttpResults;
using Polecat;
using Polecat.Linq;
using Wolverine;

namespace Issues.Reports;

public record ReportCreateRequest(string Description);
public record ReportEntity
{
    public Guid Id { get; set; }
    public Guid TitleId { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
    public string ReportedBy { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsVip { get; set; } = false; 
}

public record ReportResponseModel(Guid Id, Guid TitleId, DateTimeOffset ReportedAt, string ReportedBy, string Description);

public record CheckVipStatusFor(Guid Id);

public static class Endpoints
{
    extension(IEndpointRouteBuilder routes)
    {
        public IEndpointRouteBuilder MapReportEndpoints()
        {

            routes.MapPost("/catalog/{titleId:guid}/reports", AddReportAsync);
            routes.MapGet("/reports", async (IDocumentSession session) =>
            {
                var response = await session.Query<ReportEntity>().ToListAsync();
                return response;
            });

            return routes;
        }

        public static async Task<Results<Ok<ReportResponseModel>, NotFound>>  AddReportAsync(ReportCreateRequest request, Guid titleId, IDocumentSession session, IMessageBus bus)
        {
            var catalogItemExists = await session.Query<Title>().AnyAsync(t => t.Id == titleId);
            if (catalogItemExists == false)
            {
                return TypedResults.NotFound();
            }
           
            var entity = new ReportEntity
            {
                Id = Guid.NewGuid(),
                TitleId = titleId,
                ReportedAt = DateTimeOffset.UtcNow,
                Description = request.Description,
                ReportedBy = "Jimbo",
                IsVip = false
            };

            session.Store(entity);
            await bus.PublishAsync(new CheckVipStatusFor(entity.Id));

            await session.SaveChangesAsync();

            var response = new ReportResponseModel(entity.Id, entity.TitleId, entity.ReportedAt, entity.ReportedBy, entity.Description);
            return TypedResults.Ok(response);
        }
    }
}

/*
 * 
 * 
POST https://localhost:7253/catalog/{titleId}/reports
Content-Type: application/json 
Authorization: bearer 923892839283 (this is the who part)

{
  "description": "{big old description here}"
}


{ "id": "0193a1c4-…", "titleId": "0193a1b2-…", "reportedBy": "mary", "reportedAt": "2026-12-05T10:30:00Z",
  "description": "It crashes when I save", "vip": true }
*/
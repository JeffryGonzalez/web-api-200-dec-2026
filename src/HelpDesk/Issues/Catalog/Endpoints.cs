using JasperFx.Events.Documents;
using Polecat;

namespace Issues.Catalog;

public static class Endpoints
{

    // GET /catalog

    extension(IEndpointRouteBuilder routes)
    {
        public IEndpointRouteBuilder MapCatalogEndpoints() {

            routes.MapGet("/catalog", async (IDocumentSession session) =>            
            await session.Query<Title>()
            .Where(t => t.Supported == true)
            .ToListAsync()
            
            );
            return routes;
        
        }
    }
}

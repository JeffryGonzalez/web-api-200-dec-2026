using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Software.Api.OpenApi;

public class AuthorizeOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        // if the endpoint being transformed here requires authorization.
        var requiresLogin = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any();

        if(requiresLogin)
        {
            operation.Security = [
                new OpenApiSecurityRequirement { [ new OpenApiSecuritySchemeReference("oauth2", context.Document)] = []}
                ];
            operation.Responses ??= new OpenApiResponses();
            operation.Responses["401"] = new OpenApiResponse { Description = "You must log in!" };
            operation.Responses["403"] = new OpenApiResponse { Description = "You - personally - are not allowed to do this" };
        }
        return Task.CompletedTask;
    }
}

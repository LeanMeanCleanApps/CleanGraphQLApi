namespace CleanGraphQLApi.Presentation.Authentication;

using HotChocolate.AspNetCore;
using HotChocolate.Execution;
using Microsoft.AspNetCore.Http;

/// <summary>
/// With authentication on, introspection is off for everyone and switched back on for each request that carries a valid
/// token, so the schema is only handed to callers who could use it. Nitro still works: add the token in its headers.
/// </summary>
public sealed class IntrospectionRequestInterceptor : DefaultHttpRequestInterceptor
{
    public override ValueTask OnCreateAsync(
        HttpContext context,
        IRequestExecutor requestExecutor,
        OperationRequestBuilder requestBuilder,
        CancellationToken cancellationToken)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            _ = requestBuilder.AllowIntrospection();
        }

        return base.OnCreateAsync(context, requestExecutor, requestBuilder, cancellationToken);
    }
}

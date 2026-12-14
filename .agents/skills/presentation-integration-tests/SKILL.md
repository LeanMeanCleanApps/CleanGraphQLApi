---
name: presentation-integration-tests
description: How this GraphQL API is tested end to end with WebApplicationFactory - the GraphQLApplication host, one app and database per test class, sending queries and mutations over HTTP, reading data and errors with typed test models, the schema snapshot, and testing with authentication on. Use when writing or fixing a test in tests/Presentation.Tests.Integration.
metadata:
  scope: presentation
---

# Presentation integration tests (GraphQL)

## The rule

The GraphQL layer is tested through HTTP in `tests/Presentation.Tests.Integration`. `ApplicationErrorFilter`, `PageExtensions` and, with authentication, `AuthenticationSettings` are also tested on their own in `tests/Presentation.Tests.Unit` (`unit-tests`). `GraphQLApplication` (a `WebApplicationFactory<Program>`) starts the app with the `Development` environment, its own shared-cache in-memory SQLite database and the sample data on. Each test class creates one in a field, implements `IDisposable` and disposes it, so no class shares data with another.

| Piece | Where | Use it to |
| --- | --- | --- |
| `GraphQLApplication(environment, settings, configureServices)` | `GraphQLApplication.cs` | Start the app, with other settings or services when needed |
| `Deserialize<T>()`, `ToStringContent()` | `Serializer.cs` | Read a response into a test model, and send a query with variables as JSON |
| `GraphData`, `Data`, `Error`, `Connection<T>` | `GraphQL/Common/` | The shape of a GraphQL response: `data` and `errors` |
| Per-feature models | `GraphQL/<Feature>/` | The fields a test asks for |

## Steps

1. Put the test in `GraphQL/<Feature>/<Feature>Tests.cs` with `private readonly GraphQLApplication application = new();` and the `Dispose` pattern from the other classes.
2. Queries can go in the URL (`/graphql?query={...}`). Mutations and anything with variables are POSTed as `{ query, variables }` with `ToStringContent()`.
3. A GraphQL response is `200 OK` even when it has errors. Assert the status, then `errors` or `data`.
4. For failures, assert `errors[0].extensions.code` (`VALIDATION`, `NOT_FOUND`) and the messages (`api-conventions`).
5. Find rows through the API (list, then pick one), not by hard-coded ids.
6. A schema change also updates the snapshot (`schema-snapshot`).
7. In a solution with authentication, its tests pass `Authentication:*` settings and a test signing key. See `Authentication/AuthenticationTests.cs`.

## Example

Pattern first: each test creates a client from the shared application, sends a real GraphQL request, reads the body into the typed `GraphData` shape and checks the status code and the data or errors.

The paths below are in the sample movies, authors and reviews. Once you've replaced those with your own, copy the nearest file of yours that does the same job.

| What | Where |
| --- | --- |
| A query that returns a page | `Movies_ShouldReturn_MoviesList` in `tests/Presentation.Tests.Integration/GraphQL/Movies/MovieTests.cs` |
| Mutations, with their validation and not found errors | `tests/Presentation.Tests.Integration/GraphQL/Reviews` |
| The response shapes the tests read | `tests/Presentation.Tests.Integration/GraphQL/Common` |

## Don't

- Share an application across tests with a `static` field or a class fixture.
- Assert only the status code. It's 200 for errors too.
- Edit appsettings files for a test. Pass `settings`.
- Depend on order the query doesn't promise.

## Check

``` bash
dotnet test tests/Presentation.Tests.Integration
```

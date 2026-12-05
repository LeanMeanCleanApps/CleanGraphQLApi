![Clean GraphQL API](https://raw.githubusercontent.com/LeanMeanCleanApps/brand/main/assets/banners/png/graphql.png)

A `dotnet new` template for a GraphQL API using [Hot Chocolate](https://chillicream.com/docs/hotchocolate) in .NET 10, built with a streamlined Clean Architecture. All the layers you need, none of the ceremony you don't.

It's one of five [Lean Mean Clean Apps](https://leanmeanclean.dev/) templates, for Minimal APIs, Model Context Protocol, GraphQL, Web API controllers and AWS Lambda. They share the same Application and Infrastructure layers and differ only in how they face the world. The full docs live at [leanmeanclean.dev/graphql](https://leanmeanclean.dev/graphql/).

| Template | Presentation | Package | Docs |
| --- | --- | --- | --- |
| Clean Minimal API | ASP.NET Core Minimal APIs | [CleanMinimalApi.Template](https://www.nuget.org/packages/CleanMinimalApi.Template) | [Docs](https://leanmeanclean.dev/minimalapi/) |
| Clean Model Context Protocol | Model Context Protocol server | [CleanModelContextProtocol.Template](https://www.nuget.org/packages/CleanModelContextProtocol.Template) | [Docs](https://leanmeanclean.dev/mcp/) |
| **Clean GraphQL API** | GraphQL with Hot Chocolate, you are here | [CleanGraphQLApi.Template](https://www.nuget.org/packages/CleanGraphQLApi.Template) | [Docs](https://leanmeanclean.dev/graphql/) |
| Clean Web API | ASP.NET Core controllers | [CleanWebApi.Template](https://www.nuget.org/packages/CleanWebApi.Template) | [Docs](https://leanmeanclean.dev/webapi/) |
| Clean Lambda Function | AWS Lambda | [CleanLambdaFunction.Template](https://www.nuget.org/packages/CleanLambdaFunction.Template) | [Docs](https://leanmeanclean.dev/lambda/) |

## Get started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). [Docker](https://www.docker.com/products/docker-desktop) is optional, but it's the quickest way to see it running.

```bash
# Install the template
dotnet new install CleanGraphQLApi.Template

# Create a solution
dotnet new cleangraphqlapi --name WorksOnMyMachine.Movies --authorName "Your Name"
cd WorksOnMyMachine.Movies
```

`cleangraphql` and `cleanhotchocolate` work too, for anyone who'd rather not type `cleangraphqlapi` every time, and so do `lmca-graphql` and `leanmeancleanapps-graphql`. `dotnet new search leanmeanclean` lists the whole family.

| Option | Short | Default | What it does |
| --- | --- | --- | --- |
| `--name` | `-n` | The folder's name | Names the solution and its root namespace |
| `--authorName` | `-an` | `Stephen Walsh` | Puts your name on the assembly instead of ours |
| `--include-auth` | | Off | Adds JWT bearer token authentication. Leave it out and the API has no auth code at all |
| `--include-rate-limiting` | | Off | Adds the built-in rate limiter, a fixed window per client IP address, switched on by `RateLimiting:PermitLimit` |
| `--authority` | `-iss` | Empty | Your OAuth authorization server. Required with `--include-auth` |
| `--audience` | `-aud` | Empty | The audience tokens must be issued for, usually the API's own URL. Only used with `--include-auth` |
| `--no-restore` | | Off | Skips the package restore that normally runs once the solution is created |

Rather click than type? Visual Studio and Rider show the same options in their new project dialogs. They always show the authority and audience fields, but only use them when **Include authentication** is ticked. In the terminal, `dotnet new cleangraphqlapi --help` lists them all.

## Run it

```bash
# Build the image and start it with sample data, plus a collector and the Aspire dashboard
docker compose up -d --build

# Run the tests while you're here
dotnet test
```

Then open [Nitro](https://chillicream.com/docs/nitro), the GraphQL IDE, at <http://localhost:7330/graphql> and ask it for some movies.

On your machine the API is open unless you create it with `--include-auth --authority` (and usually `--audience`), and then the queries and mutations ask for a JWT bearer token. Leave `--include-auth` out and there's no auth code at all, and a deployed copy refuses to start until you set `Authentication:AllowAnonymous`.

## What's inside

- **Presentation**: the GraphQL schema, built by [Hot Chocolate](https://chillicream.com/docs/hotchocolate) with cursor paging, DataLoaders and the Nitro IDE
- **Application**: commands and queries through [Mediator](https://github.com/martinothamar/Mediator), validated by [FluentValidation](https://github.com/FluentValidation/FluentValidation) and mapped by [Mapperly](https://mapperly.riok.app)
- **Infrastructure**: [Entity Framework Core](https://learn.microsoft.com/ef/core) on SQLite, with optional sample data
- **Tests**: [xUnit](https://xunit.net), [Shouldly](https://github.com/shouldly/shouldly) and [NSubstitute](https://github.com/nsubstitute/NSubstitute), each on its own throwaway database
- **Extras**: [OpenTelemetry](https://opentelemetry.io) traces, metrics and [Serilog](https://github.com/serilog/serilog) logs over OTLP, health checks, a Dockerfile that runs as a non-root user, Docker Compose, and a GitHub Actions pipeline that won't let your coverage slip

## Releases

A new version lands on the 1st of each month, as long as something changed. No changes, no release. We're not here to pad the download stats.

```bash
dotnet new update
```

## More help

- [Docs](https://leanmeanclean.dev/graphql/) for guides, a reference and why it's built this way
- [GitHub](https://github.com/LeanMeanCleanApps/CleanGraphQLApi) for the code, [issues](https://github.com/LeanMeanCleanApps/CleanGraphQLApi/issues) and [release notes](https://github.com/LeanMeanCleanApps/CleanGraphQLApi/releases)
- [Security policy](https://github.com/LeanMeanCleanApps/CleanGraphQLApi/security/policy) to report a vulnerability privately

## Who built this

Built by [Stephen Walsh](https://github.com/stphnwlsh) in spare time, with strong coffee and a healthy disregard for pomp and ceremony. If this template saves you some time, [sponsoring the work](https://github.com/sponsors/stphnwlsh) keeps all five templates current and the coffee flowing.

---
name: nitro
description: How to try the GraphQL API by hand in Nitro, the GraphQL IDE served embedded at /graphql - where it runs, sending a token when authentication is on, and what to check before calling a schema change done. Use when you want to explore the schema, run a query by hand, or see the descriptions clients see.
metadata:
  scope: presentation
---

# Nitro

## The rule

`MapGraphQL()` serves Nitro, Hot Chocolate's GraphQL IDE, at <http://localhost:7330/graphql> when a browser asks for it. It's served embedded (`ServeMode.Embedded`) so it works offline and never loads from a CDN. The schema and Nitro stay open when authentication is on; every field, `version` included, asks for a token.

Nitro comes in with `HotChocolate.AspNetCore` as the package `ChilliCream.Nitro.App`. Its ChilliCream License 1.0 is free to use but isn't an open source licence, so a pipeline that checks licences has to allow that one package by name.
<!--#if (false) -->
In the template repository the Dependency Review step in `build-pipeline.yml` does that with `allow-dependencies-licenses`. The maintainer accepted it, and the allow list is unchanged for every other package.
<!--#endif -->

| What | Address |
| --- | --- |
| Nitro | <http://localhost:7330/graphql> |
| Schema as SDL | <http://localhost:7330/graphql?sdl> |
| Aspire dashboard (logs, traces and metrics, in Docker) | <http://localhost:7332> |

## Steps

1. Run the app (`dotnet run --project ./src/Presentation`) or the compose file, and open Nitro.
2. Check the new field's description, arguments and nullability in the schema reference. They come from XML comments (`xml-docs-and-openapi`).
3. Run the happy path and the failure paths, and check the `extensions.code` of each error.
4. With authentication on, add an `Authorization: Bearer <token>` header in Nitro's connection settings. For a local token, run `dotnet user-jwts create --project src/Presentation`, with `--scope reviews.write` to run the mutations (`optional-token-auth`). Introspection needs the token too, so the schema explorer stays empty until it's set, and `/graphql?sdl` is off (`security-defaults`).
5. Write the integration test as well (`presentation-integration-tests`).

## Don't

- Switch Nitro back to CDN mode. It fails offline and in locked-down networks.
- Treat a manual check as a test.

## Check

``` bash
dotnet test tests/Presentation.Tests.Integration --filter "FullyQualifiedName~Nitro_ShouldBe_Served"
```

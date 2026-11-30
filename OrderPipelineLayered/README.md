# OrderPipelineLayered

Companion sample for **ArchUnitNET: Architecture Tests for .NET Azure Functions** (Testing .NET on Azure: Beyond Unit Tests, Part 3).

The order pipeline from [OrderPipelineDemo](../OrderPipelineDemo), split into layers, with ArchUnitNET rules that fail the build when a Function skips the application layer.

```text
OrderPipelineLayered/
├── OrderPipeline.Domain/              # Order, OrderStatus, Invoice (no package references)
├── OrderPipeline.Application/         # IssueInvoice use case, IInvoiceStore port
├── OrderPipeline.Infrastructure/      # BlobInvoiceStore, AddInfrastructure
├── OrderPipeline.Functions/           # OrderProcessor (queue trigger), Program.cs
└── OrderPipeline.ArchitectureTests/   # ArchUnitNET + xUnit v3
```

## The rules

`LayerRulesTests` loads the four assemblies once and checks:

- Domain does not depend on any `Azure.*` or `Microsoft.Azure.*` type.
- Application does not depend on Infrastructure.
- Classes with `[Function]` methods do not depend on Infrastructure or on Blob Storage client types.
- Nothing depends on a Function class except code the Worker SDK generates (`[GeneratedCode]`, e.g. `DirectFunctionExecutor`).
- None of the forbidden sets is empty (an empty set inside `NotDependOnAny` passes silently).

The Functions project references Infrastructure so `Program.cs` can register `BlobInvoiceStore`. The compiler can't stop a Function class from using that reference; the third rule does.

`FirstAttemptTests` runs against OrderPipelineDemo, whose `OrderProcessor` still writes invoices through a `BlobContainerClient`. It shows that a forbidden set built with `Types()` is empty (the Azure SDK assemblies aren't loaded) and the rule passes, while `Types(true)` includes referenced types and catches the client.

## Run

```bash
dotnet test --project OrderPipelineLayered/OrderPipeline.ArchitectureTests
```

No containers, no Core Tools. Run it in Debug (the default): ArchUnitNET reads compiled IL, and Release builds can drop dependencies.

CI: [`.github/workflows/orderpipeline-architecture.yml`](../.github/workflows/orderpipeline-architecture.yml) runs the same command in its own job.

## Versions

.NET 10, xUnit v3 4.0.3, TngTech.ArchUnitNET.xUnitV3 0.13.5 (pulls in TngTech.ArchUnitNET 0.13.5).

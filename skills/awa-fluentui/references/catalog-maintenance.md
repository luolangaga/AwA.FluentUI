# Maintain the API catalog

The generator scans the exported types of a real `AwA.FluentUI` build. It reflects only metadata and does not instantiate controls or start a window. The static catalog can be used without .NET, the full repository, or Windows. Its scope is the original assembly; a small, separately labeled appendix covers the pinned upstream window and host APIs. Unrelated upstream APIs, demo-local types and private members are not duplicated in the index.

Use a .NET 10 SDK from the repository root:

```powershell
dotnet run --project skills/awa-fluentui/scripts/ApiCatalog -c Release -- --write skills/awa-fluentui/references/api-catalog.md
dotnet run --project skills/awa-fluentui/scripts/ApiCatalog -c Release -- --check skills/awa-fluentui/references/api-catalog.md
dotnet run --project skills/awa-fluentui/scripts/ApiCatalog -c Release -- --type FluentWindowShell
dotnet run --project skills/awa-fluentui/scripts/ApiCatalog -c Release -- --type AwA.FluentUI.ComboBox --inherited
python skills/awa-fluentui/scripts/check-examples.py
```

An ambiguous short name is rejected; use a fully qualified name without the generic arity suffix when a match is unique. `--check` exits nonzero when the snapshot differs; regenerate and inspect the textual diff as part of changing an API or version. The checked-in catalog lists declared public members; `--inherited` also walks non-framework base types to show inherited declarations. Constructors are not inherited. CLR signatures are a navigation aid: nullable-reference annotations, generic constraints, and default-value expressions can require source inspection.

The examples check compiles every documented C# example from the reference task pages plus both the C# and `.awaui` variants of the Quick Start component through temporary `net10.0` projects that restore the pinned `Luolan.AwA.FluentUI`, AwAUI host, and `AwAUI.Markup` packages from NuGet.org. It also checks that the Skill homepage, Gallery Quick Start, docs getting-started page, and embedded sample sources stay aligned. It does not start a desktop app or claim browser/WASM, DWM, or Snap verification.

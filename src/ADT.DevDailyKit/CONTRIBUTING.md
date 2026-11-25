# Contributing to ADT.DevDailyKit

Thank you for your interest in **ADT.DevDailyKit** (`DDKit`). Contributions, bug reports, and feature suggestions are welcome.

## Architecture Overview

- **`ADT.DevDailyKit`** (`net8.0`+): Runtime library providing `IDDKit`, configuration persistence, and helper services (`dataTable`, `mapper`, `sessionCookie`, `html`, `enums`, `paging`, `json`).
- **`ADT.DevDailyKit.Generator`** (`netstandard2.0`): Self-contained Roslyn incremental source generator with zero external JSON dependencies.
- **MSBuild `.targets`**: Automatic discovery of `appsettings.json` and `.env` as `AdditionalFiles` across `build` and `buildTransitive`.

## Local Setup & Verification

1. Install the [.NET SDK](https://dotnet.microsoft.com/) (**.NET 8+**).
2. Clone the repository and restore dependencies:
   ```bash
   dotnet restore
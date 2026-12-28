## Language Context

# C# Language Prompt Snippet

## Key Concepts

- **LINQ Queries**: Language-integrated queries using method syntax (`.Where().Select()`) or query syntax
- **Async/Await with Task**: Asynchronous programming model returning `Task<T>` for non-blocking I/O
- **Generics and Constraints**: Type parameters with `where T : class, IDisposable` constraint clauses
- **Properties (get/set)**: First-class property syntax with backing fields, auto-properties, and init-only
- **Delegates and Events**: Type-safe function pointers; events provide publisher-subscriber pattern
- **Attributes**: Metadata annotations (`[HttpGet]`, `[Authorize]`) for declarative configuration
- **Nullable Reference Types**: Compiler-enforced null safety with `?` annotations (C# 8+)
- **Pattern Matching**: `is`, `switch` expressions with type, property, and relational patterns
- **Records and Init-Only Setters**: Immutable reference types with value equality semantics (C# 9+)
- **Dependency Injection (Built-in)**: First-class DI container in ASP.NET Core (`IServiceCollection`)

## Import Patterns

- `using System.Collections.Generic` — import a namespace for unqualified type access
- `using static System.Math` — import static members for direct method access
- `global using` — file-scoped usings applied to the entire project (C# 10)
- `using Alias = Namespace.Type` — type alias for disambiguation

## File Patterns

- `*.csproj` — MSBuild project file defining targets, packages, and build properties
- `*.sln` — Visual Studio solution file grouping multiple projects
- `Program.cs` — application entry point (top-level statements in .NET 6+)
- `Startup.cs` — service and middleware configuration (older ASP.NET Core pattern)
- `appsettings.json` — hierarchical application configuration

## Common Frameworks

- **ASP.NET Core** — Cross-platform web framework for APIs, MVC, and Razor Pages
- **Entity Framework** — ORM with LINQ-to-SQL, migrations, and change tracking
- **Blazor** — Component-based UI framework using C# instead of JavaScript
- **MAUI** — Cross-platform native UI for mobile and desktop applications
- **xUnit** — Modern testing framework with theories, facts, and dependency injection

## Example Language Notes

> Uses LINQ method syntax `.Where().Select()` to compose a query pipeline over the
> collection. LINQ operations are lazily evaluated — the query only executes when
> results are enumerated, allowing efficient composition without intermediate allocations.
>
> The built-in DI container in ASP.NET Core registers services in `Program.cs` and
> resolves them via constructor injection, following the composition root pattern.

# Markdown Language Prompt Snippet

## Key Concepts

- **Heading Hierarchy**: `#` through `######` for document structure, with h1 as the title
- **Front Matter**: YAML metadata between `---` delimiters at the top of the file
- **Fenced Code Blocks**: Triple backticks with optional language identifier for syntax highlighting
- **Reference-Style Links**: `[text][ref]` with `[ref]: url` definitions, useful for repeated URLs
- **Tables**: Pipe-delimited columns with alignment markers (`:---`, `:---:`, `---:`)
- **Admonitions**: Blockquote-based callouts (`> **Note:**`, `> **Warning:**`) for emphasis
- **Task Lists**: `- [ ]` and `- [x]` for checklists in issue trackers and READMEs
- **HTML Embedding**: Raw HTML allowed inline for features Markdown does not support natively

## Notable File Patterns

- `README.md` — Project overview and entry point for new contributors (high-value)
- `CONTRIBUTING.md` — Contribution guidelines, code style, PR process
- `CHANGELOG.md` — Version history following Keep a Changelog or similar format
- `docs/**/*.md` — Documentation directory with guides, API references, tutorials
- `*.md` in source directories — Co-located documentation for modules or packages
- `ADR-*.md` or `adr/*.md` — Architecture Decision Records

## Edge Patterns

- Markdown files `documents` the code components they describe or reference
- Links to other `.md` files create `related` edges between documentation nodes
- Code block references mentioning file paths may imply `documents` edges to those files
- README files in subdirectories typically `documents` the module at that path

## Summary Style

> "Project overview documentation with N sections covering installation, usage, and API reference."
> "Architecture Decision Record documenting the choice of [technology] for [purpose]."
> "Contributing guide with code style rules, testing requirements, and pull request process."

# YAML Language Prompt Snippet

## Key Concepts

- **Indentation-Based Nesting**: Whitespace-sensitive structure (spaces only, no tabs) defining hierarchy
- **Anchors and Aliases**: `&anchor` defines a reusable block, `*anchor` references it to avoid duplication
- **Merge Keys**: `<<: *anchor` merges anchor contents into the current mapping
- **Multi-Line Strings**: Literal block (`|`) preserves newlines, folded block (`>`) joins lines
- **Document Separators**: `---` starts a new document, `...` ends one (multi-document streams)
- **Tags and Types**: `!!str`, `!!int`, `!!bool` for explicit typing; custom tags for application-specific types
- **Flow Style**: Inline JSON-like syntax `{key: value}` and `[item1, item2]` for compact notation
- **Environment Variable Substitution**: `${VAR}` patterns used in docker-compose and CI configs

## Notable File Patterns

- `docker-compose.yml` / `docker-compose.yaml` — Multi-container Docker application definition
- `.github/workflows/*.yml` — GitHub Actions CI/CD workflow definitions
- `.gitlab-ci.yml` — GitLab CI/CD pipeline configuration
- `kubernetes/*.yaml` / `k8s/*.yaml` — Kubernetes resource manifests
- `*.config.yaml` — Application configuration files
- `mkdocs.yml` — MkDocs documentation site configuration
- `serverless.yml` — Serverless Framework configuration

## Edge Patterns

- YAML config files `configures` the code modules they control (e.g., database settings affect data layer)
- CI/CD YAML files `triggers` build and deployment pipelines
- docker-compose YAML `deploys` services and `depends_on` Dockerfiles
- Kubernetes YAML `deploys` and `provisions` application services

## Summary Style

> "Docker Compose configuration defining N services with networking, volumes, and health checks."
> "GitHub Actions workflow running tests on push and deploying to production on merge to main."
> "Kubernetes deployment manifest with N replicas, resource limits, and liveness probes."

# Shell Language Prompt Snippet

## Key Concepts

- **Shebang Line**: `#!/bin/bash` or `#!/usr/bin/env bash` specifying the interpreter
- **Variables**: `VAR=value` assignment, `$VAR` or `${VAR}` expansion, no spaces around `=`
- **Functions**: `function name()` or `name()` for reusable command groups
- **Conditionals**: `if [[ condition ]]; then ... fi` with `[[ ]]` for extended tests
- **Loops**: `for item in list`, `while condition`, `until condition` iteration patterns
- **Pipes and Redirection**: `|` for chaining commands, `>` / `>>` / `2>&1` for output redirection
- **Exit Codes**: `$?` captures last command status; `set -e` exits on any failure
- **Strict Mode**: `set -euo pipefail` for robust error handling (exit on error, undefined vars, pipe failures)
- **Command Substitution**: `$(command)` captures command output as a string
- **Here Documents**: `<<EOF ... EOF` for multi-line string input to commands

## Notable File Patterns

- `*.sh` / `*.bash` — Shell script files
- `scripts/*.sh` — Project automation scripts (build, deploy, setup)
- `entrypoint.sh` — Docker container entry point script
- `install.sh` / `setup.sh` — Environment setup scripts
- `.bashrc` / `.bash_profile` / `.zshrc` — Shell configuration files

## Edge Patterns

- Shell scripts `triggers` other scripts or build processes they invoke
- Entry point scripts `deploys` the application they start
- Setup scripts `configures` the development environment
- Build scripts `depends_on` the source files they compile or package

## Summary Style

> "Build automation script compiling TypeScript, running tests, and packaging the release artifact."
> "Docker entry point script handling signal forwarding and graceful shutdown."
> "Environment setup script installing dependencies and configuring development tools."

# Contributing to ACR Soft-Delete

Thank you for your interest in contributing! This document provides guidelines
for contributing to this project.

## Getting Started

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/my-feature`)
3. Make your changes
4. Run tests (`dotnet test`)
5. Commit with conventional commits (`feat:`, `fix:`, `docs:`, `test:`)
6. Push and open a Pull Request

## Development Setup

```bash
# Install .NET 10.0 SDK
# Install Azure Functions Core Tools v4
# Clone and build
dotnet restore
dotnet build
dotnet test
```

## Code Standards

- Follow [.NET coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Enable nullable reference types
- XML doc comments on all public APIs
- Use dependency injection
- Use `ILogger<T>` for structured logging

## Commit Messages

Follow [Conventional Commits](https://www.conventionalcommits.org/):

- `feat:` — New feature
- `fix:` — Bug fix
- `docs:` — Documentation only
- `test:` — Adding or updating tests
- `refactor:` — Code change that neither fixes a bug nor adds a feature
- `ci:` — CI/CD changes
- `chore:` — Other changes

## Pull Request Process

1. Update documentation if your change affects public APIs or behavior
2. Add or update tests for your changes
3. Ensure all tests pass
4. Update the CHANGELOG.md if applicable
5. Request a review from a maintainer

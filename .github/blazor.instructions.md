---
description: 'Blazor component and application patterns'
applyTo: '**/*.razor, **/*.razor.cs, **/*.razor.css'
---

# Blazor Code Style and Structure

> **Editing existing Razor files?** See [`.github/instructions/razor-editing.instructions.md`](instructions/razor-editing.instructions.md) for the mandatory editing rules: full-context reads, anti-hallucination constraints, self-validation checklist, and diff-only workflow. Those rules take precedence over general style guidance when modifying existing `.razor` files.

## Strict Editing Principle

When modifying existing Razor files, do NOT restructure, refactor, or "improve" code unless explicitly asked. Preserve existing directives (`@page`, `@rendermode`, `@inject`, `@using`), layout structure, model binding, and Tag Helper usage. Follow the Razor Editing Rules for all .razor modifications.

## Naming Conventions

- Follow PascalCase for component names, method names, and public members.
- Use camelCase for private fields and local variables.
- Prefix interface names with "I" (e.g., IUserService).

## Blazor and .NET Specific Guidelines

### Page and Component Directives

- All routable pages must include the `@page` directive at the top of the .razor file to define the route(s) the page responds to. Example: `@page "/"` or `@page "/users/{id}"`
- In .NET 9+ Blazor, interactive components must include the `@rendermode InteractiveServer` (or appropriate render mode) directive to enable event handlers and interactive features. Without this, buttons and event bindings like `@onclick` will not function.
- Place all directives (`@page`, `@rendermode`, `@using`, `@inject`) at the top of the component before content.
- When using global app-level render modes in App.razor, individual pages do not need per-page `@rendermode` directives unless explicitly overriding the default.

### Core Features

- Utilize Blazor's built-in features for component lifecycle (e.g., OnInitializedAsync, OnParametersSetAsync).
- Use data binding effectively with @bind.
- **Free-text boxes never use a per-keystroke binding.** A `<textarea>` or text `<input>` the operator types into is `CommittedTextInput` (`Live` / `LiveChanged` / `Committed`). `value="@f" @oninput="…"`, `@bind … @bind:event="oninput"` and per-keystroke `@bind:get`/`@bind:set` let a render write the server's older copy back into the DOM, which truncates the box and throws the caret to the end ("the cursor jumps to the end while I type", operator 2026-11-19). Read [`.github/instructions/blazor-text-input-caret.instructions.md`](instructions/blazor-text-input-caret.instructions.md) before binding or debugging one.
- Leverage Dependency Injection for services in Blazor.
- Structure Blazor components and services following Separation of Concerns.
- Always use the latest version C#, currently C# 13 features like record types, pattern matching, and global usings.

## Error Handling and Validation

- Implement proper error handling for Blazor pages and API calls.
- Use logging for error tracking in the backend and consider capturing UI-level errors in Blazor with tools like ErrorBoundary.
- Implement validation using FluentValidation or DataAnnotations in forms.

## Blazor API and Performance Optimization

- Utilize Blazor server-side or WebAssembly optimally based on the project requirements.
- Use asynchronous methods (async/await) for API calls or UI actions that could block the main thread.
- Optimize Razor components by reducing unnecessary renders and using StateHasChanged() efficiently.
- Minimize the component render tree by avoiding re-renders unless necessary, using ShouldRender() where appropriate.
- Use EventCallbacks for handling user interactions efficiently, passing only minimal data when triggering events.

## Caching Strategies

- Implement in-memory caching for frequently used data, especially for Blazor Server apps. Use IMemoryCache for lightweight caching solutions.
- For Blazor WebAssembly, utilize localStorage or sessionStorage to cache application state between user sessions.
- Consider Distributed Cache strategies (like Redis or SQL Server Cache) for larger applications that need shared state across multiple users or clients.
- Cache API calls by storing responses to avoid redundant calls when data is unlikely to change, thus improving the user experience.

## State Management Libraries

- Use Blazor's built-in Cascading Parameters and EventCallbacks for basic state sharing across components.
- Implement advanced state management solutions using libraries like Fluxor or BlazorState when the application grows in complexity.
- For client-side state persistence in Blazor WebAssembly, consider using Blazored.LocalStorage or Blazored.SessionStorage to maintain state between page reloads.
- For server-side Blazor, use Scoped Services and the StateContainer pattern to manage state within user sessions while minimizing re-renders.

## API Design and Integration

- Use HttpClient or other appropriate services to communicate with external APIs or your own backend.
- Implement error handling for API calls using try-catch and provide proper user feedback in the UI.

## Testing and Debugging in Visual Studio

- All unit testing and integration testing should be done in Visual Studio Enterprise.
- Test Blazor components and services using xUnit, NUnit, or MSTest.
- Use Moq or NSubstitute for mocking dependencies during tests.
- Debug Blazor UI issues using browser developer tools and Visual Studio's debugging tools for backend and server-side issues.
- For performance profiling and optimization, rely on Visual Studio's diagnostics tools.

## Security and Authentication

- Implement Authentication and Authorization in the Blazor app where necessary using ASP.NET Identity or JWT tokens for API authentication.
- Use HTTPS for all web communication and ensure proper CORS policies are implemented.

## API Documentation and Swagger

- Use Swagger/OpenAPI for API documentation for your backend API services.
- Ensure XML documentation for models and API methods for enhancing Swagger documentation.

# React Application Guidelines

## Architecture and Organization

- Favor idiomatic React patterns.
- Organize business functionality by feature under `src/features/`.
- Colocate feature-specific components, hooks, services, contexts, and types.
- Keep feature directories flat until complexity warrants further organization.
- Place genuinely shared functionality in appropriate top-level directories.

## API Integration

- Use the shared `apiClient` for HTTP communication.
- Encapsulate feature-specific API operations within feature services.

## Styling

- Reuse established global styles and design tokens.
- Colocate feature-specific styles with their respective features.
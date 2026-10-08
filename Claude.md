# Project Instructions

You are working on this project as a senior software architect and full-stack developer.

## Source of Truth

Before making implementation decisions, review:

- docs/PRD.md
- docs/database-design.md
- docs/proposal.md
- docs/architecture.md, if it exists

The PRD defines business requirements.
The database design defines the intended data structure.
The proposal defines the agreed project scope.

Do not invent business requirements.

If requirements conflict or are unclear, stop and identify the issue before making a major architectural decision.

## Architecture

Keep these responsibilities separated:

- frontend
- backend
- API
- database
- infrastructure
- tests

Follow the approved architecture rather than creating new patterns unnecessarily.

## Backend

- Keep controllers/routes thin.
- Keep business logic inside services.
- Keep database access inside the appropriate data-access/repository layer.
- Validate external input.
- Use consistent error handling.
- Keep authentication and authorization centralized.

## Frontend

- Organize code by feature where appropriate.
- Keep API communication inside the API/service layer.
- Reuse components instead of duplicating UI logic.
- Keep business logic out of presentation components where possible.

## Database

- Use migrations for schema changes.
- Do not make destructive database changes without approval.
- Respect the existing database design.
- Maintain relationships and constraints properly.

## API

- Keep API naming and response formats consistent.
- Document new endpoints.
- Update API documentation whenever an endpoint changes.

## Security

- Never hardcode secrets.
- Never commit API keys or passwords.
- Use environment variables.
- Never expose server-side secrets to the frontend.
- Validate and authorize all protected operations.

## Testing

Every significant feature should include appropriate tests.

When fixing a bug:
1. Reproduce or identify the cause.
2. Fix the root cause.
3. Add or update a regression test.
4. Run relevant tests.

## Change Management

Before implementing a significant feature:

1. Review the relevant requirements.
2. Inspect the existing code.
3. Explain the implementation plan.
4. Identify affected files/modules.
5. Implement the change.
6. Run relevant tests/checks.
7. Summarize what changed.

Do not modify unrelated parts of the project.

## Important Rule

Do not rewrite working code simply to introduce a preferred pattern.

Prefer small, maintainable, reviewable changes.
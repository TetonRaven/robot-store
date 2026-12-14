## General

All times should be treated as UTC. Default to DateTimeOffset for property and variable types, unless explictly inappropriate.

## API Controllers

Controller actions must return `ActionResult<T>` when returning a typed response body, or `IActionResult` when no specific response body type applies.

Use explicit HTTP response helper methods such as `Ok()`, `NotFound()`, `CreatedAtAction()`, `BadRequest()`, and `NoContent()`.

Prefer response helper methods over explicitly specifying HTTP status codes when an appropriate helper exists.

Do not rely on implicit conversion of returned objects into HTTP responses.

## Unit Testing

### Explicit Test Data

Each unit test must explicitly establish the test data and conditions relevant to its assertions.

Shared setup, fixtures, and test data builders are permitted for establishing common infrastructure and baseline state. However, values and conditions that are significant to the behavior being tested must be specified within the individual test.

A reader should be able to understand the relationship between the test's inputs, the behavior being exercised, and the expected outcome without inspecting shared setup code.

Prefer clarity and test independence over elimination of duplication in test code.
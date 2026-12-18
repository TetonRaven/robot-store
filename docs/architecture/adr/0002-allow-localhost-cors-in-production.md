# ADR: Allow Localhost CORS Origins in Production

## Status

Accepted

## Context

Developers may need to run the web application locally against the Production API to diagnose issues that cannot be reproduced in lower environments.

Temporarily modifying the Production CORS policy would require elevated infrastructure permissions or administrative intervention and could cause application restarts during incident response.

## Decision

Permit explicitly enumerated localhost origins in the Production API's CORS policy.

This decision assumes bearer token authentication, independent API authorization, and no credentialed CORS. Developers must operate within their assigned Production API permissions.

These authentication and authorization controls are pending implementation.

## Consequences

- Enables Production troubleshooting without granting developers infrastructure administration privileges.
- Avoids configuration changes and application restarts during incident response.
- Increases the browser-origin attack surface, since localhost does not uniquely identify a trusted application.
- May require justification or formal risk acceptance during security audits.

Revisit this decision when authentication is implemented or if network topology, data sensitivity, or security requirements change.
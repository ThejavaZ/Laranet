# Architecture Decision Records

This directory contains the Architecture Decision Records (ADRs) for Laranet.

ADRs document significant architectural decisions, including their context, considered alternatives, rationale, and consequences.

Their purpose is to preserve architectural knowledge and provide transparency into why Laranet is designed the way it is.

## Decision Records

| ADR                                    | Decision                                | Status   |
| -------------------------------------- | --------------------------------------- | -------- |
| [0001](0001-independent-core.md)       | Keep the Core Independent               | Accepted |
| [0002](0002-optional-integrations.md)  | Use Optional Framework Integrations     | Accepted |
| [0003](0003-independent-versioning.md) | Maintain Independent Project Versioning | Accepted |
| [0004](0004-editable-generated-code.md) | Generate Ordinary, Editable C#         | Accepted |
| [0005](0005-intentionally-empty-core.md) | Keep the Core Package Intentionally Empty | Accepted |
| [0006](0006-toolkit-with-framework-tooling.md) | Position Laranet as a Modular Toolkit with Framework-like Tooling | Accepted |
| [0007](0007-simple-generation-profile.md) | Default to the Simplest Generation Profile | Accepted |
| [0008](0008-runtime-and-tooling-versioning.md) | Keep Runtime and Tooling Packages on One Version Train by Default | Accepted |
| [0009](0009-optional-ef-core-conventions.md) | Keep EF Core Conventions Optional and Close to the Framework | Accepted |
| [0010](0010-optional-http-convenience-layer.md) | Add an Optional HTTP Convenience Layer | Accepted |
| [0011](0011-optional-fluentvalidation-integration.md) | Add an Optional FluentValidation Integration | Accepted |
| [0012](0012-admin-boundary-and-prototype.md) | Keep the Admin Core Provider-Neutral | Accepted for prototype |
| [0013](0013-admin-architecture-and-security.md) | Define the Admin Architecture and Security Boundary | Accepted for implementation |
| [0014](0014-reduce-registration-ceremony.md) | Reduce Registration Ceremony with Declarative Options | Accepted |
| [0015](0015-field-inference-from-model-metadata.md) | Infer Admin Fields from Model Metadata | Accepted |
| [0016](0016-synthesized-operation-policies.md) | Synthesize Per-Operation Policies On Demand | Accepted |
| [0017](0017-optional-standalone-admin-authentication.md) | Allow an Optional Standalone Admin Authentication Flow | Accepted |
| [0018](0018-generate-architecture-as-default-template.md) | Generate the Application Architecture as the Default Project Template | Accepted |
| [0019](0019-laravel-style-route-facade.md) | Add a Laravel-style Route Facade in Laranet.Web | Accepted |
| [0020](0020-opt-in-convention-based-service-registration.md) | Add Opt-in Convention-Based Service Registration | Accepted |
| [0021](0021-optional-http-response-envelope.md) | Offer an Optional Standardized HTTP Response Envelope | Accepted |
| [0022](0022-identity-based-permission-model.md) | Provide an Identity-Based Permission Model | Accepted |
| [0023](0023-idempotent-cli-install-commands.md) | Idempotent CLI `install:*` Commands | Accepted |
| [0024](0024-optional-mail-integration.md) | Provide an Optional Mail Integration and `make:mail` / `install:mail` | Accepted |
| [0025](0025-optional-multitenancy-integration.md) | Optional Multi-Tenancy Integration | Accepted |

## ADR Status

The following statuses are used:

- **Proposed:** The decision is under consideration.
- **Accepted:** The decision has been approved.
- **Rejected:** The proposed decision was not adopted.
- **Deprecated:** The decision is no longer recommended.
- **Superseded:** A newer ADR replaces the decision.

## Guidelines

- Create an ADR for decisions that significantly affect architecture, dependencies, public APIs, or project direction.
- Use sequential four-digit numbering.
- Keep each ADR focused on a single decision.
- Document the context and alternatives considered.
- Include both positive and negative consequences.
- Keep accepted ADRs as historical records.

Accepted ADRs should not be silently rewritten when architectural decisions change.

If a decision needs to change, create a new ADR referencing the previous one and mark the previous record as superseded.

## Format

Laranet uses a lightweight Markdown-based ADR format inspired by [MADR (Markdown Architectural Decision Records)](https://adr.github.io/madr/).

## Scope

ADRs document architectural decisions, not implementation details or general usage instructions.

For broader architectural information, see the [Architecture Overview](../overview.md).

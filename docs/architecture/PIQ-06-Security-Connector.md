# PIQ-06 · Security Connector Framework

*Architecture Markdown derived from `docs/overview/PIQ 06 Connector Specifications.docx` §3.0–§3.11*  
*Delivered by `WAVE-1.1` · Work Items `WI-0003` (Default Security Provider) and `WI-0004` (JWT & capability authorization)*

---

## 1. Purpose & Scope

PIQ treats security as a **first-class connector**: every human user, AI agent, background service,
external connector and API consumer passes through one provider-agnostic gateway before any business
function executes. This document records the delivered design; the authoritative requirements remain
PIQ 06 §3.0–§3.11.

```
PIQ 06 §3.1              PIQ 06 §3.2 / §3.4              PIQ 06 §3.3                    PIQ 06 §3.9
Application Token   →    Authentication (user/agent)  →   Capability authorization   →   Audit
Validation (gateway)     via pluggable provider            via one policy per claim       event record
```

**Non-negotiable invariants**

1. No caller reaches authentication before the platform credential is validated.
2. Authorization is decided by capability, never by role name alone.
3. Exactly one active security provider per deployment; the Default Security Provider is active when no
   external provider is configured (PIQ 06 §3.11).
4. Agents are security principals with least-privilege capabilities and are always denied administrative
   capabilities.
5. Application code depends only on the abstractions, never on a provider implementation.

---

## 2. Layering

| Layer | Location | Responsibility |
| :--- | :--- | :--- |
| Contract vocabulary | `src/PIQ.Domain/Security` | Capability names, principal model, agent roles, claims, results, audit event types |
| Abstractions | `src/PIQ.Domain/Interfaces` | `ISecurityProvider`, `IAuthenticationProvider`, `IAuthorizationProvider`, `IAgentSecurityProvider`, `IDevelopmentTokenIssuer` |
| Implementation | `src/PIQ.Infrastructure/Security` | `DefaultSecurityProvider`, options, DI composition root |
| Pipeline integration | `src/PIQ.WebAPI/Security` | Application token middleware, JWT bearer schemes, capability policy handler, development token issuer |

The dependency direction is inward only: `WebAPI → Infrastructure → Domain`. No domain or application
type references an ASP.NET Core or provider-specific security type.

---

## 3. Contracts

| Interface | Responsibility | Key members |
| :--- | :--- | :--- |
| `ISecurityProvider` | Gateway identity of the active provider: platform credential validation, principal resolution, audit sink, capability profile | `ValidateApplicationTokenAsync`, `FindPrincipalAsync`, `RecordAuditEventAsync`, `GetAuditEventsAsync`, `CapabilityProfile` |
| `IAuthenticationProvider` | Pluggable authentication (local credentials, API key, agent credential, JWT handled by middleware) | `AuthenticateAsync(AuthenticationRequest)` |
| `IAuthorizationProvider` | Single decision point for capability grants | `AuthorizeAsync`, `GetGrantedCapabilitiesAsync` |
| `IAgentSecurityProvider` | Agent identity management (PIQ 06 §3.4) | `GetAgentProfiles`, `FindAgentProfile`, `GetAgentPrincipalAsync`, `AuthenticateAgentAsync` |
| `IDevelopmentTokenIssuer` | Development-only bearer token issuance (PIQ 06 §3.11) | `IsEnabled`, `TokenLifetime`, `IssueToken` |

`SecurityPrincipal` is the canonical identity projection. It carries `PrincipalId`, `Name`,
`PrincipalType` (User / Agent / Service / Connector / System), `TenantId`, `Subscription`,
`Capabilities`, `DeniedCapabilities`, `AgentRole` and `DelegatedFrom`. **Denial always wins**:
`HasCapability` returns `false` when a capability appears in both sets.

Provider-neutral claim mapping (`ClaimsPrincipalExtensions.ToSecurityPrincipal`) accepts capabilities from
`piq_capability`, Microsoft Entra application roles (`roles`, `ClaimTypes.Role`) and OAuth scopes
(`scp`, `scope`), so Entra ID and the Default Security Provider produce the same principal shape.

---

## 4. Capability Vocabulary

| Capability | Meaning | Notes |
| :--- | :--- | :--- |
| `Opportunity.Read` | Read opportunity profile and history | Granted to every agent |
| `Opportunity.Update` | Create/update opportunity records | Opportunity and Event analysts |
| `Thesis.Read` | Read thesis, assumptions, health | Analysts, Thesis Guardian, Historian |
| `Thesis.Modify` | Create, adjust, retire theses | Thesis Guardian only among agents |
| `Analytics.Execute` | Run scoring and expectation computation | Every agent |
| `Risk.Execute` | Risk-domain analysis | Risk Analyst only among agents |
| `Provider.Publish` | Publish normalized connector data | Connector/API-key identities |
| `Agent.Execute` | Invoke an agent | Human roles only in Phase 1 |
| `Administration.Manage` | Administer platform configuration | Never granted to agents |
| `User.Create` | Create users/principals | Never granted to agents |
| `License.Modify` | Change licensing/entitlements | Never granted to agents |

One authorization policy exists per capability, named exactly as the capability string. Endpoints declare
`RequireAuthorization(PiqCapabilities.X)`; no endpoint encodes rules of its own.

---

## 5. Default Agent Identities

The Default Security Provider provisions eight agent principals with deterministic identifiers
(`DeterministicGuid.Create("PIQ.Agent.{AgentName}")`), so identities survive restarts, environments and
database rebuilds.

| Agent | Granted capabilities |
| :--- | :--- |
| `OpportunityAnalystAgent` | `Opportunity.Read`, `Opportunity.Update`, `Analytics.Execute` |
| `ThesisGuardianAgent` | `Opportunity.Read`, `Thesis.Read`, `Thesis.Modify`, `Analytics.Execute` |
| `RiskAnalystAgent` | `Opportunity.Read`, `Risk.Execute`, `Analytics.Execute` |
| `NewsAnalystAgent` | `Opportunity.Read`, `Analytics.Execute` |
| `IndustryAnalystAgent` | `Opportunity.Read`, `Analytics.Execute` |
| `EventAnalystAgent` | `Opportunity.Read`, `Opportunity.Update`, `Analytics.Execute` |
| `PerformanceAnalystAgent` | `Opportunity.Read`, `Analytics.Execute` |
| `HistorianAgent` | `Opportunity.Read`, `Thesis.Read`, `Analytics.Execute` |

All eight are denied `Administration.Manage`, `User.Create` and `License.Modify` (`PiqCapabilities.AgentDenied`).

---

## 6. Web API Pipeline

```
Request
  │
  ├─ UseRouting                       (endpoint metadata resolved)
  ├─ ApplicationTokenValidationMiddleware   ← PIQ 06 §3.1; 401 on invalid/absent credential
  │     · skipped only for endpoints marked AllowAnonymous (/health)
  ├─ UseAuthentication                ← policy scheme selects Entra ID or local development handler by token issuer
  ├─ UseAuthorization                 ← capability policy → CapabilityAuthorizationHandler → IAuthorizationProvider
  └─ Endpoint (business function)
```

| Scheme | Purpose |
| :--- | :--- |
| `PIQ` (policy scheme) | Default authenticate/challenge scheme; forwards by token issuer |
| `PIQ.EntraId` | Microsoft Entra ID bearer validation (authority metadata, audience, lifetime) |
| `PIQ.LocalDevelopment` | Default Security Provider development tokens (HMAC-SHA256, configured issuer/audience) |

JWT validation parameters are built from **bound options at resolution time**, not read eagerly from the
configuration object during service registration, so environment variables, test overrides and future
secret stores all participate in the final decision.

### Secured endpoints (WAVE-1.1 scaffold)

| Endpoint | Capability | Behaviour |
| :--- | :--- | :--- |
| `GET /health` | anonymous | Liveness probe; the only endpoint exempt from the gateway |
| `GET /api/security/me` | authenticated | Returns principal, tenant, subscription, capabilities |
| `POST /api/security/development-token` | application token only | Issues a development bearer token for a local user or agent role; 404 when disabled |
| `GET /api/opportunities` | `Opportunity.Read` | 200 with an empty canonical collection (repository lands in WAVE-1.3) |
| `GET /api/thesis/{id}` | `Thesis.Read` | 404 — no thesis recorded (engine lands in WAVE-1.3) |
| `POST /api/thesis` | `Thesis.Modify` | 501 after authorization (engine lands in WAVE-1.3) |
| `POST /api/agents/execute` | `Agent.Execute` | 501 after authorization (engine lands in WAVE-1.5) |

The 501 responses are deliberate: they prove authorization succeeded while the dependent capability is
still unimplemented, and they avoid returning fabricated investment data.

---

## 7. Configuration Reference

| Key | Purpose | Safe default |
| :--- | :--- | :--- |
| `PIQ:Security:RequireApplicationToken` | Enforce the platform credential gateway | `true` |
| `PIQ:Security:Default:ApplicationToken` | Built-in application token | empty (must be configured) |
| `PIQ:Security:Default:TenantId` | Tenant assigned to local principals | `piq-local` |
| `PIQ:Security:Default:Subscription` | Subscription tier of local principals | `Developer` |
| `PIQ:Security:Default:DevelopmentMode` | Enables local/agent credentials and convenience features | `false` in `appsettings.json`; `true` in `appsettings.Development.json` |
| `PIQ:Security:Default:AgentTokenPrefix` | Prefix for agent platform credentials | `piq-agent-token` |
| `PIQ:Security:Default:EnforceTenantBinding` | Deny principals from other tenants | `false` |
| `Authentication:EntraId:Enabled/Authority/Audience` | Entra ID bearer validation | disabled |
| `Authentication:LocalDevelopment:Enabled/Issuer/Audience/SigningKey` | Development bearer tokens | disabled; enabled only in `appsettings.Development.json` |

Local credentials (`analyst`, `pm`, `admin`) are development conveniences and are refused whenever
`DevelopmentMode` is `false`.

---

## 8. Architectural Decisions

| ID | Decision | Rationale |
| :--- | :--- | :--- |
| `DEC-001` | Security **abstractions** live in `PIQ.Domain/Interfaces`, while `WI-0003` wording placed "security interfaces in `PIQ.Infrastructure.Security`" | Keeps the dependency rule (`WebAPI → Infrastructure → Domain`) and matches `project-specifications.md` §3.1, where provider abstractions belong to `PIQ.Domain/Interfaces`. Only implementations live in Infrastructure. Reported, not silently resolved. |
| `DEC-002` | One policy scheme forwarding to two JWT bearers instead of a single multi-issuer handler | Entra ID metadata validation and HMAC development tokens need different validation parameters; issuer-based forwarding keeps both configurations honest and testable. |
| `DEC-003` | Configuration is consumed through bound options at resolution time | A registration-time read misses configuration sources added later by the host (proved by a failing integration test that now passes). |
| `DEC-004` | Development token issuance is gated by `Authentication:LocalDevelopment`, disabled by default in `appsettings.json` | Prevents shipping a token-minting endpoint to production; keeps local development friction low. |
| `DEC-005` | Agent "scope restrictions" (PIQ 06 §3.4) expressed as capability allow/deny plus tenant binding | Avoids inventing a resource-scope schema before the opportunity repository exists; fine-grained ACLs tracked as `WI-0043`. |

---

## 9. Deferred & Open

| Item | Reason | Tracked as |
| :--- | :--- | :--- |
| `ILicenseProvider`, `IAuditProvider`, durable Security Event Repository | Durable audit storage depends on the persistence layer | `WI-0041` |
| Connector and service managed identities | Arrives with connectors and Hangfire | `WI-0042` |
| Resource-scope ACLs | Requires opportunity/portfolio identities | `WI-0043` |
| Entra ID tenant onboarding (real authority/audience, app roles) | Requires tenant provisioning and client app registration; development and testing run against a mocked issuer (`DEC-017`) | Deferred; not scheduled |
| MFA, session management, group integration, federation, delegation workflows | Provider-profile capabilities not needed for local Phase 1 | Evaluate with Entra ID onboarding |

---

## 10. Traceability

```
PIQ 06 §3.0–§3.11 (Knowledge Workspace)
  └── EPIC-101 · FEAT-1012 · WAVE-1.1
       ├── WI-0003  ISecurityProvider / DefaultSecurityProvider  → src/PIQ.Domain/Interfaces, src/PIQ.Infrastructure/Security
       ├── WI-0004  Entra ID + JWT + capability policies          → src/PIQ.WebAPI/Security, src/PIQ.WebAPI/Program.cs
       └── Validation                                              → tests/PIQ.UnitTests/Security, tests/PIQ.IntegrationTests/Security
```

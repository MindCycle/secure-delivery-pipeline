# Secure delivery pipeline

[![CI](https://github.com/MindCycle/secure-delivery-pipeline/actions/workflows/ci.yml/badge.svg)](https://github.com/MindCycle/secure-delivery-pipeline/actions/workflows/ci.yml)
[![CodeQL](https://github.com/MindCycle/secure-delivery-pipeline/actions/workflows/codeql.yml/badge.svg)](https://github.com/MindCycle/secure-delivery-pipeline/actions/workflows/codeql.yml)

A fast, secure CI/CD pipeline for a .NET 10 web API, built from **reusable GitHub Actions workflows** that other repositories can call. It's free to run: public repositories get GitHub Actions minutes, CodeQL and the container registry at no cost, and nothing here needs a cloud account.

## Why

Most pipelines start fast and insecure, or secure and slow. This one shows both at once: every pull request is built, tested, scanned for secrets, vulnerable packages and code issues, packaged as a container and scanned again, and a release produces a signed image with provenance. Checks run in parallel and reuse caches so they stay quick.

## What runs

```mermaid
flowchart LR
    PR[Pull request / push] --> B[Build and test<br/>locked restore, warnings as errors]
    PR --> S[Security scan]
    PR --> Q[CodeQL<br/>C# + workflows]
    S --> S1[gitleaks<br/>secrets in history]
    S --> S2[NuGet<br/>vulnerable packages]
    S --> S3[Grype<br/>source scan]
    B --> C[Container<br/>build, smoke test]
    C --> C1[SBOM<br/>SPDX]
    C --> C2[Grype<br/>image scan]
    T[Tag v*.*.*] --> R[Release<br/>push to GHCR]
    R --> R1[Cosign keyless signature]
    R --> R2[Build provenance attestation]
```

| Control | How |
|---|---|
| Repeatable builds | NuGet lock files, `--locked-mode` restore, pinned SDK in `global.json` |
| Fail fast | Security runs in parallel with the build; the image is only built after tests pass; newer pushes cancel older runs |
| Speed | NuGet packages cached by lock-file hash; Docker layers cached in GitHub's cache; restore is its own Docker layer |
| Code quality | `TreatWarningsAsErrors`, .NET analyzers at `latest-recommended`, code style enforced in the build |
| Secrets | gitleaks over the full git history; no secrets stored in the repo; signing uses OIDC, not keys |
| Dependencies | NuGet audit fails the restore on known vulnerabilities; `dotnet list package --vulnerable` includes transitive packages; Dependabot updates actions, packages and the base image weekly |
| Code scanning | CodeQL `security-extended` for C# and for the workflows themselves; Grype findings uploaded to the Security tab |
| Container | Chiseled Ubuntu runtime: no shell, no package manager, non-root user; smoke-tested before it is scanned |
| Supply chain | Every action pinned to a full commit SHA; SBOM in SPDX; releases signed with Sigstore and attested with build provenance |
| Least privilege | Workflows default to `contents: read`; each job asks only for what it needs; checkout doesn't keep the token |

## Reuse it

Call the workflows from another repository:

```yaml
jobs:
  build-test:
    uses: MindCycle/secure-delivery-pipeline/.github/workflows/dotnet-build-test.yml@v1
    with:
      solution: MyApp.slnx
  security:
    uses: MindCycle/secure-delivery-pipeline/.github/workflows/security-scan.yml@v1
    permissions:
      contents: read
      security-events: write
```

## Run it locally

```bash
dotnet test --solution SecureDelivery.slnx      # .NET 10 SDK
docker build -t inventory-api . && docker run -p 8080:8080 inventory-api
curl localhost:8080/health
```

The API is deliberately small (`/health`, `GET/POST /items`, in memory) so the pipeline is the point.

## Results

Measured from this repository's own Actions runs:

| Run | Whole CI | Build and test | Container job |
|---|---|---|---|
| First run, cold caches (18 Dec 2026) | 3m 09s | 20s | 2m 32s |
| Re-run, warm caches | 2m 30s (−21%) | 24s | 1m 58s (−22%) |

The security jobs run beside the build, so they add no time to the critical path (build → container). The slowest remaining step is the vulnerability database download for Grype; caching it is the next speed-up.

## What I'd do next

- Deploy to a free tier with OIDC (no stored cloud credentials) and a rollback step
- Infrastructure as code for the target environment in both Bicep and Terraform
- Verify the image signature at deploy time (policy that refuses unsigned images)

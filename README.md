# dotnet-ci-cd-pipeline

[![pr](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/pr.yml/badge.svg)](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/pr.yml)
[![main](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/main.yml/badge.svg)](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/main.yml)
[![release](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/release.yml/badge.svg)](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/workflows/release.yml)

The service here is only a vehicle. The pipeline is the content: a GitHub Actions setup that takes a small
.NET service from pull request to an approved, versioned container image in GHCR. The image is built once,
smoke-tested by digest, and promoted by digest. It is never rebuilt for a release.

This is a personal portfolio project. It deploys nowhere, and nothing here is used in production.

## What this proves

- **Pull requests are gated.** Build, unit tests and a coverage gate run on every PR. `main` is protected
  and needs that check to pass. [`evidence/pr-red-green.md`](evidence/pr-red-green.md) shows a real PR going
  red on a failing test and green after the fix.
- **One build, one artifact.** On merge, `main.yml` builds the image once, tags it with the commit SHA,
  pushes it to GHCR, then pulls it **by digest** and checks `/health`.
- **What was tested is what ships.** On a `v*` tag, `release.yml` finds the digest the smoke test used,
  checks the registry still serves it, waits for approval, then adds the version tag to that same digest. The
  log prints the tested and released digests one after the other: [`evidence/release-run.md`](evidence/release-run.md).

## Key decision

Build once and promote the digest, instead of rebuilding per environment. Reasons, costs and alternatives:
[`docs/adr-001-promote-by-digest.md`](docs/adr-001-promote-by-digest.md). The same file explains why
GitHub-hosted runners are enough here and when a self-hosted runner would be worth it.

## The pipeline

| Workflow | Trigger | What it does |
|---|---|---|
| [`pr.yml`](.github/workflows/pr.yml) | pull request to `main` (and manual) | restore with a NuGet cache, build, test with Coverlet coverage, coverage gate |
| [`main.yml`](.github/workflows/main.yml) | push to `main` | build the image once and push `ghcr.io/sausoonabedian/dotnet-ci-cd-pipeline:<commit-sha>`; smoke job pulls it by digest, expects 200 from `/health`, saves `digest.txt` as an artifact and in the job summary |
| [`release.yml`](.github/workflows/release.yml) | tag `v*` | **resolve:** find the `main.yml` run for the tagged commit, download `digest.txt`, compare with the registry digest of the SHA tag. **promote** (behind the `production` Environment): `crane tag` adds the version tag to that digest, checks the tag resolves to the same digest, creates a GitHub Release |

Details worth knowing:

- **Coverage gate:** line 99%, branch 99%, measured on the calculation library. These numbers were set just below what
  the first CI run observed (100% line, 100% branch), not chosen as targets. CI measures a Release build.
  A Debug build of the same code reports lower branch coverage (96.15% locally), because the Debug compiler keeps
  branches that Release optimises away, so compare like with like.
- **Least privilege:** every workflow defaults to `contents: read`. Only the jobs that need more get it:
  `packages: write` to push, `actions: read` to download another run's artifact, `contents: write` to create the release.
- **Tag tool:** `crane tag` (go-containerregistry). It adds a tag to an existing manifest inside the registry,
  without pulling or rebuilding, and keeps the digest. The first version used `docker buildx imagetools create`,
  which wrapped the single-platform manifest in a new index with a different digest. The release's equality check
  caught that and failed the `v0.1.0` release before any GitHub Release was created
  ([`evidence/release-run.md`](evidence/release-run.md)). `v0.1.1` is the first successful release.
- **Approval:** the `production` Environment has one required reviewer, me, with self-review allowed. This is a
  single-maintainer self-approval. It shows the mechanism, not a second pair of eyes.
- **Branch protection:** `main` requires `build-and-test`, the branch must be up to date, and the rule applies to
  administrators too. A direct push to `main` is refused.
- **Cache:** cold PR build 34 s, cached 17 s ([`evidence/build-times.md`](evidence/build-times.md)).

## Run it locally

The local equivalent of the pipeline's build step is this same `docker build` call, nothing more:

```
docker build -t vehicle:local .
docker run --rm -p 5002:8080 vehicle:local
```

Then:

```
curl http://localhost:5002/health
curl -X POST http://localhost:5002/invoices/calculate -H "Content-Type: application/json" -d "{\"lines\":[{\"sku\":\"A\",\"unitPrice\":250,\"quantity\":2}],\"taxRate\":0.2}"
```

The second call returns subtotal 500, a 10% discount of 50, tax 90 and total 540. `dotnet test` runs the unit tests.

Or pull an image the pipeline built (the package may be private; if so, `docker login ghcr.io` first):

```
docker pull ghcr.io/sausoonabedian/dotnet-ci-cd-pipeline:v0.1.1
```

## The vehicle

A minimal API on .NET 10 with three endpoints: `GET /health`, `GET /work` (returns the commit SHA baked
into the image, so a running container can say which build it is) and `POST /invoices/calculate`. The calculation library
([`src/Vehicle.Calculations/InvoiceCalculator.cs`](src/Vehicle.Calculations/InvoiceCalculator.cs)) has real branching:
volume discount tiers, a discount cap, tax after discount, midpoint rounding away from zero, and validation with
the line index in each error. No database, so the smoke test needs nothing but the image.

The image is multi-stage: the SDK image builds, and the runtime is `aspnet:10.0-noble-chiseled` (no shell, no package
manager, runs as non-root user 1654, 182 MB locally). There is no `HEALTHCHECK` in the Dockerfile because the chiseled image has no
shell or curl to run one. The smoke job checks `/health` from outside instead.

## Trade-off

Promoting a digest guarantees the tested image is the shipped one. The cost is that anything that differs between
environments must be injected at runtime (environment variables, mounted config), never baked in at build time. The release also depends on
the `digest.txt` artifact, which expires after the repository's default retention of **90 days**. A tag on an older
commit cannot be released, and fails with a clear message. That failure was tested once, on a commit that never went
through `main`:

```
##[error]No image for 30c33bc...: there is no successful main.yml run for this commit. Only commits that went through main can be released.
```

([run 47668150588](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47668150588): `resolve` failed, `promote` was skipped and never asked for approval.)

## Azure Pipelines

This repository uses GitHub Actions only. [`docs/azure-pipelines-mapping.md`](docs/azure-pipelines-mapping.md)
maps each concept to its Azure Pipelines name, in words only. No Azure Pipelines YAML was written or run.

## What is deliberately not here

- Deployment to any environment (the pipeline ends at an approved, tagged image and a GitHub Release)
- Reusable workflows and composite actions (three workflows are easier to read flat)
- Integration tests and a database
- Image signing, SBOM and provenance attestations (switched off so the digest is one plain manifest; a real setup should add them)
- Registry retention for old SHA-tagged images

## Done checklist

- [x] A real PR is red on a failing test and green after the fix: [`evidence/pr-red-green.md`](evidence/pr-red-green.md)
- [x] Cold versus cached build time recorded: [`evidence/build-times.md`](evidence/build-times.md)
- [x] The digest tested in the smoke job equals the digest released, shown in the log: [`evidence/release-run.md`](evidence/release-run.md)
- [x] The release job is blocked until the reviewer approves (single-maintainer self-approval)
- [x] Local equivalent is only the same `docker build` call

## Run the pipeline in your own fork

1. Enable Actions in the fork (forks have them disabled by default).
2. Create a `production` Environment and add yourself as a required reviewer.
3. Push any commit to the fork's `main` and wait until `main.yml` is green. It pushes to your own GHCR namespace (private by default).
4. Tag that same commit and push the tag: `git tag v0.0.1`, then `git push origin v0.0.1`.
5. Approve the pending `promote to production` job.

Tagging before step 3 has finished fails on purpose, with the "no image" message above.

## Versions used

GitHub-hosted `ubuntu-latest` runners, .NET 10 SDK (`actions/setup-dotnet` 10.0.x), xUnit 2.9, Coverlet 6.0,
`actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/cache@v6`, `actions/upload-artifact@v7`, `docker/login-action@v4`,
`docker/setup-buildx-action@v4`, `docker/build-push-action@v7`. Built locally on Windows 11 with Docker Desktop.

## License

[MIT](LICENSE)

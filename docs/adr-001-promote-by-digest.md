# ADR 001: Build once, promote the image digest

**Status:** accepted

## Context

A container image can reach production in two ways:

- **Rebuild per environment.** Build a fresh image from the same commit for test, then again for
  production.
- **Build once, promote.** Build one image on merge to `main`, test that exact image, and later give
  the same bytes a version tag for production.

A rebuild from the same commit is not guaranteed to produce the same image. Base image tags move
(`aspnet:10.0-noble-chiseled` is updated for security patches), NuGet restores can resolve different
transitive versions, and build tools change. The image that passed the tests and the image that
ships can differ without anyone noticing.

## Decision

Build once, promote by digest.

1. `main.yml` builds the image once, tags it with the commit SHA and pushes it to GHCR.
2. Its smoke job pulls the image **by digest** (`image@sha256:...`), checks `/health`, and saves the
   digest to a `digest.txt` artifact.
3. `release.yml`, on a `v*` tag, finds the `main.yml` run for the tagged commit, downloads
   `digest.txt`, checks the registry still serves that digest under the SHA tag, and after approval
   adds the version tag to that digest with `crane tag`. Nothing is rebuilt.
   It prints the tested and released digests one after the other, and fails if they differ.

A digest is a hash of the image manifest, so two equal digests mean the same image, byte for byte.

## Consequences

Good:

- What was tested is what ships, and the log proves it (`evidence/release-run.md`).
- Releasing is fast: a registry operation, not a build.
- Rolling back is re-tagging an older digest.

Bad:

- **Configuration must come from outside the image.** The same image runs everywhere, so anything
  that differs per environment (connection strings, feature flags) has to be injected at runtime
  through environment variables or mounted config, never baked in at build time.
  `APP_VERSION` is the one value baked in, on purpose: it is the commit SHA, which is the same in
  every environment.
- **The release depends on an artifact with a lifetime.** `digest.txt` expires with the repository's
  artifact retention (90 days by default). A tag on an older commit cannot be released; it fails with
  a clear message. A longer-lived design would record the digest somewhere permanent, such as a release
  asset or an OCI annotation.
- **Images pile up.** Every merge pushes an image. A real registry needs a retention policy.

## Alternatives considered

- **Rebuild on tag.** Simpler workflow, but it gives up the guarantee above.
- **Look up the digest from the SHA tag only**, without the artifact. Shorter, but it trusts that
  nobody re-pushed the SHA tag after the smoke test. The artifact records what was actually tested,
  and the registry check confirms the tag still matches it.
- **`docker buildx imagetools create`** instead of `crane tag`. It was the first choice because it is
  already on GitHub-hosted runners. In practice, given one single-platform manifest, it pushed a new
  image index that wraps the manifest, so the version tag got a different digest from the tested one.
  The image inside was the same, but "same digest" is the property this pipeline promises, so the
  release check failed it (v0.1.0) and the tool was replaced with `crane tag`, which re-points a tag
  at the existing manifest unchanged.

---

## Second decision: GitHub-hosted runners

GitHub-hosted `ubuntu-latest` runners are used for every job. A self-hosted runner would make sense
for builds that need private network access (an on-premises database or registry), special hardware,
or very long builds where minutes cost money. None applies here: the repository is public (so hosted
minutes are free), the build takes about a minute, and the only external service is GHCR. A
self-hosted runner would also add machines to patch and secure, and on a public repository a
self-hosted runner can be made to run code from forked pull requests, which is a known risk.

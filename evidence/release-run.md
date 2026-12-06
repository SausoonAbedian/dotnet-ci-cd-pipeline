# Release runs

## v0.1.1: success, same digest from smoke test to release

Release run: [47669351503](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47669351503)
for tag `v0.1.1` on commit `a8145df`. GitHub Release:
[v0.1.1](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/releases/tag/v0.1.1).

The image was built once by [main run 47669198108](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47669198108),
whose smoke job printed:

```
GET /health -> 200
Smoke-tested digest: sha256:c302d11f140cc80345ac7ea84586e9629a7a94dcc08f0d919b939dfd89c78a8f
```

The release's `resolve and verify digest` job downloaded that run's `digest.txt` and compared it with the registry:

```
main.yml run:        47669198108
smoke-tested digest: sha256:c302d11f140cc80345ac7ea84586e9629a7a94dcc08f0d919b939dfd89c78a8f
registry digest:     sha256:c302d11f140cc80345ac7ea84586e9629a7a94dcc08f0d919b939dfd89c78a8f  (ghcr.io/sausoonabedian/dotnet-ci-cd-pipeline:a8145df48b71bd38a57282830a28cc197475fb95)
```

The `promote to production` job waited for approval of the `production` Environment (approved by
SausoonAbedian: single-maintainer self-approval). Then it ran `crane tag` and checked the result:

```
smoke-tested digest: sha256:c302d11f140cc80345ac7ea84586e9629a7a94dcc08f0d919b939dfd89c78a8f
released digest:     sha256:c302d11f140cc80345ac7ea84586e9629a7a94dcc08f0d919b939dfd89c78a8f  (ghcr.io/sausoonabedian/dotnet-ci-cd-pipeline:v0.1.1)
```

## v0.1.0: failed on purpose, by the digest check

Release run: [47668202454](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47668202454)
for tag `v0.1.0` on commit `c170897`.

The resolve job passed: the tested digest and the registry digest of the SHA tag were both
`sha256:1c7a59be...567454`. After approval, the promote job added the version tag with
`docker buildx imagetools create`, and the check that follows it failed:

```
smoke-tested digest: sha256:1c7a59bead08e641fde023dab78f17a7602928409d806aeb17a4b1f267567454
released digest:     sha256:ba0fb739b99a826dbeb12faebc5dceb09bb67ad2bc0270875aee63f7b18fc6a8  (ghcr.io/sausoonabedian/dotnet-ci-cd-pipeline:v0.1.0)
##[error]The version tag does not point at the tested digest.
```

Given a single-platform image manifest, `imagetools create` pushed a new image index that wraps it.
The image inside is the same, but the tag's digest is not, and "the released digest equals the tested
digest" is the promise of this pipeline. The job stopped before creating a GitHub Release, so no
`v0.1.0` release exists. The workflow now uses `crane tag`, which re-points a tag at the existing
manifest unchanged, and `v0.1.1` above is the first successful release.

The `v0.1.0` tag in GHCR still points at that wrapping index. It is left in place as a record of the
failed run; it was never published as a release.

## A commit that never went through main

Release run: [47668150588](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47668150588)
for a test tag on commit `30c33bc` (the red commit of PR #2, never merged on its own). The tag was deleted afterwards.

```
##[error]No image for 30c33bc763a10453888031c2bfbcfa3ea9165c05: there is no successful main.yml run for this commit. Only commits that went through main can be released.
```

`resolve` failed and `promote` was skipped, so no approval was ever requested.

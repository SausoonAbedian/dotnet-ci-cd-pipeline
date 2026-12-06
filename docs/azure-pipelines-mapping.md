# GitHub Actions concepts and their Azure Pipelines equivalents

This pipeline runs on GitHub Actions only. This page maps each concept to its Azure Pipelines name, in
words, so the design can be discussed with a team that uses Azure DevOps. No Azure Pipelines YAML is
in this repository and none was run.

| In this repository (GitHub Actions) | Azure Pipelines equivalent |
|---|---|
| Workflow file in `.github/workflows/` | Pipeline YAML (`azure-pipelines.yml`) |
| `on: pull_request` trigger | `pr:` trigger, or a build validation policy on the branch |
| `on: push` to `main` | `trigger:` with a branch filter |
| `on: push: tags: ['v*']` | `trigger:` with a tag filter (`refs/tags/v*`) |
| Job | Job |
| Step using `uses:` (an action) | Task (for example `DotNetCoreCLI@2`, `Docker@2`) |
| Step using `run:` | `script:` or `bash:` step |
| `needs:` between jobs | `dependsOn:` |
| Job `outputs:` | Output variables (`isOutput=true`) read through `dependencies.<job>.outputs[...]` |
| `actions/cache` for `~/.nuget/packages` | `Cache@2` task |
| `actions/upload-artifact` (`digest.txt`) | Pipeline artifact (`PublishPipelineArtifact`) |
| `gh run download` from another workflow run | `DownloadPipelineArtifact` from a specific pipeline run, or pipeline resources |
| `GITHUB_TOKEN` with `permissions:` | `System.AccessToken` with project or pipeline permissions |
| GHCR (`ghcr.io`) | Azure Container Registry, through a service connection |
| Environment `production` with a required reviewer | Environment with an Approvals and checks entry |
| Branch protection with a required status check | Branch policy with build validation |
| Job summary (`GITHUB_STEP_SUMMARY`) | Pipeline run summary / `##vso[task.uploadsummary]` |
| GitHub-hosted runner (`ubuntu-latest`) | Microsoft-hosted agent (`ubuntu-latest` pool) |
| Self-hosted runner | Self-hosted agent |

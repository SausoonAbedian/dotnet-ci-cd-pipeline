# Cold versus cached PR build

Both runs are the `pr` workflow on the same commit of `main`, started by hand (`workflow_dispatch`)
one after the other. Before the cold run, every Actions cache in the repository was deleted with
`gh cache delete --all`.

| Run | NuGet cache | `Restore` step | Whole job |
|---|---|---|---|
| [47668001194](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47668001194) | `Cache not found for input keys: nuget-Linux-0fbe...` | 10 s | 34 s |
| [47668074803](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47668074803) | `Cache restored from key: nuget-Linux-0fbe...` | 2 s | 17 s |

Times are from the job and step start and end timestamps the GitHub API reports for each run, rounded
to the second. One pair of runs on a hosted runner. Expect noise of a few seconds either way.

The saving is small in absolute terms because the solution has only four direct NuGet packages, all in the test project. The cache key is a hash of every
`.csproj`, so adding or upgrading a package invalidates it, and the `restore-keys` prefix still restores the
previous cache as a starting point.

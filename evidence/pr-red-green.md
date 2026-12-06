# Red, then green, on a real pull request

Pull request: [#2 Limit quantity per invoice line to 1000](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/pull/2)

The first commit added the tests for a new rule before the rule existed, so the first run had to fail.

| Commit | What it did | `build-and-test` run | Result |
|---|---|---|---|
| `30c33bc` | Tests for the 1000-unit limit, rule not implemented | [run 47667691969](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47667691969) | failure |
| `5722b49` | Rule implemented | [run 47667791191](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47667791191) | success |

From the red run's log:

```
Vehicle.UnitTests.InvoiceCalculatorTests.Quantity_above_1000_on_one_line_is_rejected [FAIL]
  Assert.Throws() Failure: No exception was thrown
Failed!  - Failed:     1, Passed:    24, Skipped:     0, Total:    25
```

While the check was red, GitHub reported the pull request's merge state as `BLOCKED`. After the green
run it was `CLEAN` and could be merged.

## Branch protection

- `main` requires the `build-and-test` check, and the branch must be up to date before merging.
- The rule also applies to administrators. A direct push to `main` was refused:

```
remote: error: GH006: Protected branch update failed for refs/heads/main.
 ! [remote rejected] main -> main (protected branch hook declined)
```

- The check was made required only after it had run once, on
  [pull request #1](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/pull/1)
  ([run 47667538824](https://github.com/SausoonAbedian/dotnet-ci-cd-pipeline/actions/runs/47667538824)).
  GitHub only offers a check as "required" once it has reported at least once.

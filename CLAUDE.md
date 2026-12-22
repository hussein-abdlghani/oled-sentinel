# Claude Code

Follow the project contract:

@AGENTS.md

## CI loop

After pushing, watch the run that belongs to the pushed commit, not simply the latest one:

```sh
sha=$(git rev-parse HEAD)
id=$(gh run list --commit "$sha" --workflow CI --json databaseId --jq '.[0].databaseId')
gh run watch "$id" --exit-status || gh run view "$id" --log-failed
```

Fix the cause, run the core tests locally, push, and watch again. After about five failed attempts at the same problem, stop and report it.

The `test-output` artifact contains WPF renders of all effects and windows. Look at them after visual changes: `gh run download "$id" -n test-output -D <folder>`.

# Remote Unity driving evidence

The **Unity driving evidence** workflow records the same Play Mode report as the [driving audit](../DRIVING.md) using the recorder from `main`. It runs only on manual dispatch from Game `main`. It accepts a pull request targeting `main` from this repository and checks the reviewed head commit before sending work to Unity.

## Set up a runner

1. Use a dedicated remote host with a licensed Unity editor matching `ProjectSettings/ProjectVersion.txt`, Python 3.11 or later, Bash, Git, and a current Actions runner. Restore the town assets in a separate checkout using [TOWN-FILES.md](../TOWN-FILES.md). The runner service needs the editor executable as `AMHERST_UNITY_EDITOR` and the restored checkout path as `AMHERST_GAME_ASSETS`.
2. In the Amherst-Studio organization, create runner group `amherst-unity-evidence` for the Game repository. Restrict the group to the selected workflow `Amherst-Studio/game/.github/workflows/unity-driving-evidence.yml@refs/heads/main` before enabling public-repository access. A repository-level runner or unrestricted group would expose a licensed host to other workflows. Register the remote host in that group with label `amherst-unity-driving`.
3. Once the restricted runner is online, set the Game Actions repository variable `AMHERST_UNITY_RUNNER_READY` to `true`. Without that variable the workflow can verify a revision and stops recording requests in the hosted validation job.

[GitHub runner group access](https://docs.github.com/en/actions/how-tos/manage-runners/self-hosted-runners/manage-access) · [Unity container licensing](https://docs.unity.com/en-us/engine/6000.7/manual/building-and-publishing/docker/requirements-reference)

## Record evidence

From a checkout of Game, use the same-repository pull request number and the exact commit you reviewed.

```sh
gh workflow run unity-driving-evidence.yml --ref main \
  -f pull_request="$PR_NUMBER" -f revision="$REVIEWED_SHA"
```

Set `-f record=false` to check the pull request and SHA on a GitHub-hosted runner without scheduling Unity. A successful recording produces an artifact named `driving-evidence-<sha>` containing the report and `revision.txt`. Match `revision.txt` to the tested pull request head before committing the report to `scripts/driving-evidence.txt`. A different driving revision needs a fresh recording. Raw logs and town assets stay on the remote runner.

# Contributing

You can contribute to RepoXR in multiple ways.

## By reporting issues

You can report issues directly here on GitHub using the [Issues](https://github.com/DaXcess/RepoXR/issues) tab, or by reporting them in the [Discord Server](https://discord.gg/2DxNgpPZUF). Reporting issues helps us to fix bugs that we may not have found during testing or development, so please feel free to report any you see. Just make sure that:

- You are certain that the issue is because of RepoXR (e.g. base game bugs do not count)
- If playing with other mods, you disable those other mods and try again
- You can reproduce the issue, or at the very least give a detailed recount of what happened leading up to experiencing the issue

## By contributing code

If you think of a new cool thing to add to RepoXR, you can fork this repository and code this new feature yourself. If you intend to get your contribution merged into the main RepoXR codebase, make sure you follow the correct steps and guidelines:

- When checking out the repo locally, make sure you write your changes in the `dev` branch. PRs made that target the `main` branch will be automatically blocked.
- Make sure you have read [GUIDELINES.md](GUIDELINES.md), which explains how AI can and cannot be used in your contributions.
- Your code cannot break compatibility with vanilla players. The goal of RepoXR is that it can be used with vanilla players as well, so changes that would **require** other players to also have the RepoXR mod to even be able to join the lobby are not allowed.
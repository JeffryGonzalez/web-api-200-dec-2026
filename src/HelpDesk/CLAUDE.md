# Help desk

Another team's app, where people say what's wrong with the software they have. Start with `README.md`, then
`.norn/orientation.md`.

## What it knows about the Software Center

- **Only what that publishes, and we've adopted** (`.norn/externals/raw.githubusercontent.com/hypertheory-labs/software-center/`):
  `titles.md`, what software there is, and `intent.md`, how to let people ask for something that's decided later. Read
  `intent.md` before deciding how anything is reported or answered.
- Reading the Software Center's code to see how *they* do something (Aspire, type loading, sign-in) is fine. Reading it
  to learn what they *send* isn't. If a page we adopted doesn't say, it's too thin: write that in a `.gaps.md` beside
  the copy, and tell Jeff.
- What we send is `.norn/published/issues.md`. Others adopt it, so changing it is a plan of its own.

## What it's for

In a three-day class, students are given the Software Center and build a help desk. Theirs may be nothing like this one.
This is "how we'd really do it, mostly", with more services than we'd make for real. It's read more than it's run, so
plain code beats clever code, and each commit should read as a step.

## Plans

Decisions are recorded as plans, with [phoropter](https://github.com/hypertheory-labs/phoropter). `phoropter guide`
prints the format. Read it before other work. How Jeff works with an agent is in the Software Center's
[hopsack](https://github.com/hypertheory-labs/software-center/blob/help-desk-left-here/plans/2026-12-03-hopsack.md).

- Nearly everything goes up as a draft first (`drafts/plan.draft.md`, not committed), and then an as-built after the work.
- `phoropter affected <file>` lists what was decided about a file. If `phoropter url` finds no server, start `phoropter`.
- A **test double** is inside our code, in place of some of it. A **stand-in** is outside it, like SQL Server in a
  container. Not "mock" for both.

## Rules the design depends on

- **The same request gets the same answer.** One id the whole way, so asking again is always safe.
- **Only the owner decides.** Everyone else has a copy, which may be old. Our titles are a copy.
- **What leaves a service is immutable or carries a version** (Pat Helland, "Data on the Outside versus Data on the
  Inside").
- **Nobody else's service joins your transaction.**

## Working here

- Run alone, the stand-in for the Software Center is three buttons on `nats` (`AppHost/SoftwareCenter.cs`). They send
  plain JSON with no Wolverine header, on purpose.
- **Polecat, on SQL Server 2025**, where the Software Center uses Marten on Postgres. On an arm64 Mac it runs under
  emulation, which Microsoft doesn't support but which works. If it ever misbehaves, the fallback is Postgres. The image
  tag and NATS's version are in `StandIns.cs`.
- A title is reference data: one document, and only a newer `version` replaces it. `Title` is `IRevisioned`, so the
  database refuses an older one (`Issues/Titles.cs`). Don't load, compare and save: two at once lose.
- Whatever arrives on a subject is told what type it is, with `DefaultIncomingMessage<T>()`. The sender's type name is
  theirs.
- Wolverine's compiler is only referenced in Debug (hypertheory-labs/software-center#40). `build-release.sh` writes the
  code ahead. Keep every `WolverineFx.*` package on one version.
- If the Software Center's app is running too, stop ours with `aspire stop --apphost AppHost/AppHost.csproj`, or
  `aspire stop` may pick theirs.

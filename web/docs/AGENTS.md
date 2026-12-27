# Working on the visual experiments

Read [Handoff](HANDOFF.md) first for the active branch, preview links and test commands. Then read the [UI specification](SPEC.md) and [decisions](DECISIONS.md). These notes govern the visual experiments. The [repository instructions](../../AGENTS.md), [project handoff](../../docs/HANDOFF.md), [product spec](../../docs/SPEC.md) and [trial brief](../../docs/UI-TRIAL-BRIEF.md) provide project context.

## Before editing

1. Run `git status -sb` and `git worktree list`. Identify the intended worktree. The umbrella directory is a container for checkouts. Keep other worktrees and uncommitted user work intact.
2. Identify the approved change. Colin approved E as the visual reference, subsequent F experiments and a separate documentation set under `web/`. The original brief describes A/B. Its setup and closeout steps belong to that trial. Preserve its isolation and accessibility requirements.
3. For a new direction, propose options and tradeoffs before implementation. Record the choice and its status. A successful prototype alone does not constitute approval for production.
4. Keep experimental code, local assets, tests and working notes under `web/`. Leave root guidance, root documentation and changelog, the rules engine, migrations, genetic library and API untouched. Write a detailed [integration proposal](INTEGRATION.md) for cross-boundary needs. The main team implements those changes on main.
5. Follow the brief's weekly main sync guidance for ongoing trials. Check the actual upstream and review changed contracts before incorporating main into a trial. Keep the approved tag fixed. Coordinate conflicts with the main team.

## While implementing

- Use the standalone preview entries and fixtures. Never connect to the real API on 5000 or database on 1433. The studies need neither service. Avoid the Development environment. Keep any future scratch work isolated per the brief.
- Keep the existing drawing and journal code intact. Consume visible traits and stable IDs. Preserve unknown traits, fractional counts and differences between life stages. Keep illustrative values distinguishable from actual simulation results.
- Avoid editing production routes, API clients, device handling or the worker for preview work. Use strict TypeScript, bundled assets and existing dependencies. Record licence and origin for new assets. Follow the brief's content security policy.
- Maintain a usable keyboard path to each plant, readable overlays, touch targets and a still view. Test motion, focus, resizing and overlapping plants in a browser. See [design language](DESIGN-LANGUAGE.md).
- Before changing a shared renderer, check its callers in both studies. Test the stable pose with motion off, then exercise wind, rain and camera movement. See [architecture](ARCHITECTURE.md).

## End every substantive session

- Run the relevant [checks](HANDOFF.md#verification). Report what was skipped, including physical device or integration checks. Keep build output inside `web/`.
- Update [Handoff](HANDOFF.md) with the date, branch, last code revision, observed results, remaining issues and next action. Update [Changelog](CHANGELOG.md) with the changes and their scope. Use a code revision or stable milestone as the reference so a documentation commit does not have to cite itself.
- Update the affected spec, design, architecture, gap, decision, roadmap and integration entries. Keep proposals separate from commitments. Record a reason and verification evidence when closing a gap.
- Review `git diff --check`, staged paths and branch scope. Use conventional commits. Distinguish local commits from published branches. Publishing, merging, closing PRs and pruning worktrees follow Colin's instructions for the specific operation.

# Vaultbreakers project rules

- The documents in `Docs/` are the main source of truth for product intent, architecture, implementation order, acceptance criteria, and asset conventions.
- Read the relevant documents before changing the project. If implementation and documentation disagree, follow the documentation unless the user explicitly changes the requirement; update stale documentation in the same change when appropriate.
- Follow `Docs/COMBAT_POC_PLAN.md` phase order and exit gates. Do not implement later-phase or post-POC systems speculatively.
- Follow the modular character contract in `Docs/MODULAR_AVATAR_PIPELINE.md` for skeletons, sockets, modules, imports, and validation.
- Preserve user-owned and unrelated working-tree changes. Never discard them to make a task clean.
- Do not add packages without explicit approval. Keep gameplay translation out of input readers, deterministic rules covered by tests, and generated Unity assets reproducible through the project setup tooling.
- After every coherent change, compile, run the relevant automated checks, inspect Unity logs, and report any validation that still requires a physical controller, graphics device, development build, or human playtest.

## End-of-task housekeeping (required for every agent)

- Before marking a task complete, preserve intended changes through the repository's normal commit, push and review workflow. Verify the remote contains the work; retain open PR branches, unique commits, uncommitted changes, and any checkout still needed for review or another agent. Never force-delete or discard uncertain work.
- Stop only task-owned test servers and processes. Remove task-owned temporary containers, networks and disposable volumes using their project-specific teardown; never prune shared Docker resources or touch real data, shared services, deployment resources or another agent’s workspace.
- Remove one-off helper scripts, scratch files, temporary fixtures, generated build/test artifacts, temporary downloads and task-local dependencies that are no longer needed. Keep intentionally maintained, tracked, referenced or reusable scripts and evidence required for review. Do not remove unrelated ignored or untracked files.
- Remove your own disposable Git worktree only after verifying it is clean, inactive and all meaningful commits are safely retained remotely; delete a task branch only when its work is merged or otherwise safely retained and no review depends on it. Use normal non-forced Git housekeeping. Never remove the primary checkout, long-lived branches, or another agent's worktree.
- If a task cannot be safely cleaned, leave the affected resources in place and explain why. Include a short cleanup summary in your final handoff, listing resources removed and anything intentionally retained. The coordinating agent checks this for each subagent, including failed or cancelled tasks.

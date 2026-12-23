---
applyTo: "**"
---

# Commit and pull request workflow

When the user asks you to commit changes:

- Never create a commit on `master`. Before committing, make sure the current branch is named for the task, using a concise, readable kebab-case form of the task name (preserve an explicit task or issue ID when there is one).
- If already on the correct task branch, stay on it. Otherwise, switch to the existing matching local or remote branch, or create a new branch with that name before committing.
- Preserve all working-tree changes when switching or creating a branch. Do not discard, overwrite, or include unrelated user changes. If the branch operation could lose or mix changes, stop and ask before proceeding.
- Commit the requested changes on the task branch, never on `master`.
- After committing, check whether a pull request already exists for that branch. If one does not exist, create a pull request from the task branch to the repository's normal base branch. If a PR already exists, do not create a duplicate.
- If branch creation, pushing, PR lookup, or PR creation is unavailable or fails, report the specific blocker; do not silently claim success.

Do not create a commit or pull request unless the user asks for a commit. This workflow does not authorize committing unrelated changes.

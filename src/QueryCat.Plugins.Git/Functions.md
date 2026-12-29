# Functions

| Name and Description |
| --- |
| `git_commit(message: String, work_dir?: String := '.'): String`<br /><br /> Create a Git commit from staged changes and return its SHA-1. |
| `git_commits(work_dir?: String := '.', ref?: String := 'HEAD'): Object<IRowsIterator>`<br /><br /> Get Git commit history. |
| `git_create_branch(branch: String, work_dir?: String := '.', checkout?: Boolean := False, start_point?: String := ''): Void`<br /><br /> Create a Git branch, optionally from a start point, and optionally check it out. |
| `git_refs(work_dir?: String := '.'): Object<IRowsIterator>`<br /><br /> Get Git refs (branches, tags). |
| `git_remove_branch(branch: String, work_dir?: String := '.', force?: Boolean := False): Void`<br /><br /> Remove a local Git branch. Set force to true to remove an unmerged branch. |

# Functions

| Name and Description |
| --- |
| `git_commit(message: String, work_dir?: String := '.'): String`<br /><br /> Create a Git commit from staged changes and return its SHA-1. |
| `git_commits(work_dir?: String := '.', ref?: String := 'HEAD'): Object<IRowsIterator>`<br /><br /> Get Git commit history. |
| `git_create_branch(branch: String, work_dir?: String := '.', checkout?: Boolean := False, start_point?: String := ''): Void`<br /><br /> Create a Git branch, optionally from a start point, and optionally check it out. |
| `git_fetch(work_dir?: String := '.', remote?: String := 'origin'): Void`<br /><br /> Download objects and refs from a Git remote repository. |
| `git_pull(work_dir?: String := '.', remote?: String := 'origin', branch?: String := ''): Void`<br /><br /> Fetch from a Git remote repository and integrate its changes into the current branch. |
| `git_push(work_dir?: String := '.', remote?: String := 'origin', branch?: String := ''): Void`<br /><br /> Update Git remote refs using local refs. |
| `git_refs(work_dir?: String := '.'): Object<IRowsIterator>`<br /><br /> Get Git refs (branches, tags). |
| `git_remove_branch(branch: String, work_dir?: String := '.', force?: Boolean := False): Void`<br /><br /> Remove a local Git branch. Set force to true to remove an unmerged branch. |
| `git_tags(work_dir?: String := '.'): Object<IRowsIterator>`<br /><br /> Get Git tags. |

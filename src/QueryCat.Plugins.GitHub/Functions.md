# Functions

| Name and Description |
| --- |
| `github_branches(): Object<IRowsInput>`<br /><br /> Return GitHub branches of specific repository. |
| `github_commits(): Object<IRowsInput>`<br /><br /> Return GitHub commits of specific repository. |
| `github_commits_ref(): Object<IRowsInput>`<br /><br /> Return GitHub commit info of specific repository. |
| `github_gists(): Object<IRowsInput>`<br /><br /> Return GitHub gists. |
| `github_issue_comments(): Object<IRowsInput>`<br /><br /> Return GitHub comments for the specific issue. |
| `github_issue_timeline(): Object<IRowsInput>`<br /><br /> Return GitHub timeline for the specific issue. |
| `github_merge_pull_request(repository_full_name: String, number: Integer, merge_method?: String := 'merge', commit_title?: String := '', commit_message?: String := '', sha?: String := ''): String`<br /><br /> Merge GitHub pull request into the base branch. Merge method can be 'merge', 'squash' or 'rebase'. If sha is set, the pull request head must match it. Returns the merge commit SHA. |
| `github_organization_members(): Object<IRowsInput>`<br /><br /> Return GitHub organization members. |
| `github_organizations(): Object<IRowsInput>`<br /><br /> Return GitHub organizations. |
| `github_package_versions(): Object<IRowsInput>`<br /><br /> Return GitHub package versions for a specific package in an organization. |
| `github_packages(): Object<IRowsInput>`<br /><br /> Return GitHub packages for an organization. |
| `github_pull_comments(): Object<IRowsInput>`<br /><br /> Return GitHub comments for the specific pull request. |
| `github_pull_commits(): Object<IRowsInput>`<br /><br /> Return GitHub commits for the specific pull request. |
| `github_pull_files(): Object<IRowsInput>`<br /><br /> Return GitHub files for the specific pull request. |
| `github_pull_reviews(): Object<IRowsInput>`<br /><br /> Return GitHub reviews for the specific pull request. |
| `github_pull_reviews_requests(): Object<IRowsInput>`<br /><br /> Return GitHub review requests for the specific pull request. |
| `github_pulls(): Object<IRowsInput>`<br /><br /> Return GitHub pull requests of specific repository. |
| `github_rate_limits(): Object<IRowsInput>`<br /><br /> Return GitHub current account rate limit information. |
| `github_repositories(): Object<IRowsInput>`<br /><br /> Return GitHub repositories. |
| `github_repository_collaborators(): Object<IRowsInput>`<br /><br /> Return GitHub collaborators of a specific repository. |
| `github_repository_contents(): Object<IRowsInput>`<br /><br /> Return GitHub contents of a specific repository path. |
| `github_repository_deployments(): Object<IRowsInput>`<br /><br /> Return GitHub deployments of a specific repository. |
| `github_repository_environments(): Object<IRowsInput>`<br /><br /> Return GitHub environments of a specific repository. |
| `github_search_issues(): Object<IRowsInput>`<br /><br /> Search GitHub issues and pull requests. |
| `github_set_token(token: String): Void`<br /><br /> GitHub authentication. |
| `github_tags(): Object<IRowsInput>`<br /><br /> Return GitHub tags of a specific repository. |
| `github_team_members(): Object<IRowsInput>`<br /><br /> Return GitHub members of a specific team. |
| `github_team_repositories(): Object<IRowsInput>`<br /><br /> Return GitHub repositories of a specific team. |
| `github_teams(): Object<IRowsInput>`<br /><br /> Return GitHub teams of specific organization. |
| `github_tree(): Object<IRowsInput>`<br /><br /> Return GitHub tree entries of a specific repository and SHA. |
| `github_user(): Object<IRowsInput>`<br /><br /> Return GitHub user information by login. |
| `github_workflows(): Object<IRowsInput>`<br /><br /> Return GitHub Actions workflows of a specific repository. |

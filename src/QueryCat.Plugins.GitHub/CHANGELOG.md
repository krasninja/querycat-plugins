# Changelog

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.7.0]

- Replace Octokit with own HTTP client, support native AOT build.
- Breaking: `__data` column contains the original GitHub JSON with `snake_case` names (`HtmlUrl` is `html_url` now).
- Breaking: Return `NULL` instead of `0`, `False` or `0001-01-01` if GitHub does not return the value (for example, `additions` in the pull requests list).
- `files` in `github_gists` and `payload` in `github_repository_deployments` return JSON.
- `type` in `github_tree` and `state` in `github_workflows` have string type.
- Fix `github_commits_ref` failure on filter by `sha`.
- Fix `github_repository_collaborators` cast error.
- Fix `github_repository_contents` failure if `path` is not specified.
- Add `github_merge_pull_request` function.
- Add update for `github_pulls` input: `title`, `body`, `state`, `base_ref` and `maintainer_can_modify` columns.

## [0.6.2]

- Fix NRE in `github_issue_timeline`.

## [0.6.1]

- Add OAuth2 and personal access token authentication through `qcat plugin auth login github`.

## [0.6.0]

- Add `github_team_members` function.
- Add `github_team_repositories` function.
- Add `github_tree` function.
- Add `github_user` function.
- Add `github_workflows` function.
- Add `github_repository_collaborators` function.
- Add `github_repository_contents` function.
- Add `github_repository_deployments` function.
- Add `github_repository_environments` function.
- Add `github_tags` function.
- Add `github_repositories` function.
- Add `github_packages` function.
- Add `github_package_versions` function.

## [0.5.17]

- Add `github_organization_members` function.

## [0.5.16]

- Add `github_organizations` function.

## [0.5.15]

- Add `github_gists` function.
- Fix `author_login` property mapping in `github_commits` (was incorrectly mapped to email).
- Fix `body` property description in `github_pulls`.
- Fix typo in `original_commit_id` description in `github_pull_comments`.
- Fix nullable reference handling in `github_pull_reviews_requests`.

## [0.5.14]

- Add `github_teams` function.

## [0.5.13]

- Update to .NET 10.

## [0.5.11]

- Add `github_rate_limits` source.
- Small updates.

## [0.5.10]

- Fix `committer_login` resolve.

## [0.5.9]

- Add `github_pull_files` function.
- Add `committer_email`, `author_date`, `committer_date` to `github_pull_commits` source.

## [0.4.7]

- Add `github_pull_commits` function.

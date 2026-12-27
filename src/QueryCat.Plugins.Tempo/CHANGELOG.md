# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0]

- Initial release.
- OAuth2 authentication through `qcat plugin auth login tempo` with redirect URL `http://localhost:53123/`.
- API token authentication through `qcat plugin auth login tempo --api-key`.
- `tempo_worklogs` input: get worklogs with filters by worklog id, user account id, issue id, project id and date range.
- `tempo_worklogs_search` input: search worklogs by authors, issues, projects and date range.
- `tempo_worklogs` supports `INSERT`, `UPDATE` and `DELETE` statements to create, update and delete worklogs.
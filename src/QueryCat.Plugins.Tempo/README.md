# QueryCat Plugin for Tempo

- [Functions](Functions.md)
- [Schema](Schema.md)
- [Changelog](CHANGELOG.md)

[Tempo](https://www.tempo.io/) time tracking plugin for Jira Cloud: search, create, update and delete worklogs.

## Authentication

### OAuth2

Set your Jira Cloud instance URL first. Tempo requires it to select the Jira site during authorization:

```shell
qcat options set tempo:url https://your-domain.atlassian.net
```

Then log in:

```shell
qcat plugin auth login tempo --client-secret <client-secret>
```

The plugin ships the QueryCat OAuth2 application client ID and uses the redirect URL `http://localhost:53123/`.
Tempo requires the client secret to exchange the authorization code, so pass it with `--client-secret`.
The secret is stored by the host together with the token and is used to refresh it. To use your own
OAuth2 application registered in **Tempo > Settings > Data Access > OAuth 2.0 authentication**, override
both with `--client-id` and `--client-secret` (its redirect URI must be `http://localhost:53123/`).

QueryCat stores the tokens and refreshes them when needed. To log out, run `qcat plugin auth logout tempo`.

### API token

Create a token in **Tempo > Settings > Data Access > API integration** and store it instead of the OAuth2 token:

```shell
qcat plugin auth login tempo --api-key
```

The token is sent as a bearer token, the `tempo:url` option is not needed in this case.

## Example Queries

**Get worklogs for a date range** (`from` and `to` are reserved words, so quote them)

```sql
select * from tempo_worklogs()
where "from" = '2026-12-01' and "to" = '2026-12-31';
```

**Get worklogs of a user or an issue**

```sql
select * from tempo_worklogs() where account_id = '557058:01234567-89ab-cdef-0123-456789abcdef';
select * from tempo_worklogs() where issue_id = 10001;
select * from tempo_worklogs() where tempo_worklog_id = 126;
```

**Search worklogs by several authors, issues or projects** (comma-separated identifiers)

```sql
select * from tempo_worklogs_search()
where author_ids = '557058:01234567-89ab-cdef-0123-456789abcdef'
  and "from" = '2026-12-01' and "to" = '2026-12-31';

select * from tempo_worklogs_search() where issue_ids = '10001,10002';
```

**Total time spent per issue**

```sql
select issue_id, sum(time_spent_seconds) / 3600.0 as hours
from tempo_worklogs()
where "from" = '2026-12-01' and "to" = '2026-12-31'
group by issue_id;
```

**Create worklogs** (`INSERT` returns the number of created rows)

```sql
INSERT INTO tempo_worklogs() (issue_id, author_account_id, start_date, time_spent_seconds)
VALUES (10001, '557058:01234567-89ab-cdef-0123-456789abcdef', '2026-12-26', 3600);

INSERT INTO tempo_worklogs() (issue_id, author_account_id, start_date, time_spent_seconds, start_time, description)
VALUES (10001, '557058:01234567-89ab-cdef-0123-456789abcdef', '2026-12-26', 3600, '09:00:00', 'Investigating a problem'),
       (10002, '557058:01234567-89ab-cdef-0123-456789abcdef', '2026-12-26', 7200, '11:00:00', 'Code review');
```

Writable columns: `issue_id`, `author_account_id`, `start_date`, `start_time`, `time_spent_seconds`,
`billable_seconds`, `description`, `remaining_estimate_seconds`. The first four are required by the API.

**Update worklogs** (`UPDATE` returns the number of updated rows; unmatched columns keep their current values)

```sql
UPDATE tempo_worklogs() SET time_spent_seconds = 7200 WHERE tempo_worklog_id = 126;

UPDATE tempo_worklogs() SET description = 'Code review', billable_seconds = 3600
WHERE issue_id = 10001 AND "from" = '2026-12-01' AND "to" = '2026-12-31';
```

The issue of an existing worklog cannot be changed (`issue_id` is not updatable).

**Delete worklogs** (`DELETE` returns the number of deleted rows)

```sql
DELETE FROM tempo_worklogs() WHERE tempo_worklog_id = 126;
DELETE FROM tempo_worklogs() WHERE account_id = '557058:01234567-89ab-cdef-0123-456789abcdef'
  AND "from" = '2026-12-01' AND "to" = '2026-12-31';
```

## Links

- https://apidocs.tempo.io/#tag/Worklogs
- https://apidocs.tempo.io/#section/Authentication
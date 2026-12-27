# Schema

- [tempo_worklogs](#tempo_worklogs)
- [tempo_worklogs_search](#tempo_worklogs_search)

## **tempo_worklogs**

```
tempo_worklogs(): Object<IRowsInput>
```

Get Tempo worklogs. Can be filtered by worklog id, user account id, issue id, project id and date range.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `tempo_worklog_id`| `Integer` | yes |  | The worklog identifier in Tempo. |
| `issue_id`| `Integer` | yes |  | The Jira issue identifier. |
| `issue_key`| `String` |  |  | The Jira issue key. |
| `author_account_id`| `String` |  |  | The worklog author Jira account identifier. |
| `time_spent_seconds`| `Integer` |  |  | The total time spent in seconds. |
| `billable_seconds`| `Integer` |  |  | The billable time in seconds. |
| `start_date`| `String` |  |  | The worklog start date (yyyy-MM-dd). |
| `start_time`| `String` |  |  | The worklog start time (HH:mm:ss). |
| `start_date_time_utc`| `Timestamp` |  |  | The worklog start date and time in UTC. |
| `description`| `String` |  |  | The worklog description. |
| `remaining_estimate_seconds`| `Integer` |  |  | The remaining estimate in seconds. Can be set on insert and update, but is not returned by Tempo. |
| `created_at`| `Timestamp` |  |  | The date and time when the worklog was created. |
| `updated_at`| `Timestamp` |  |  | The date and time when the worklog was last updated. |
| `account_id`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `project_id`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `from`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `to`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `updated_from`| `String` | yes |  | The key column, the value is taken from the query condition. |

## **tempo_worklogs_search**

```
tempo_worklogs_search(): Object<IRowsInput>
```

Search Tempo worklogs by authors, issues, projects and date range.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `tempo_worklog_id`| `Integer` |  |  | The worklog identifier in Tempo. |
| `issue_id`| `Integer` |  |  | The Jira issue identifier. |
| `issue_key`| `String` |  |  | The Jira issue key. |
| `author_account_id`| `String` |  |  | The worklog author Jira account identifier. |
| `time_spent_seconds`| `Integer` |  |  | The total time spent in seconds. |
| `billable_seconds`| `Integer` |  |  | The billable time in seconds. |
| `start_date`| `String` |  |  | The worklog start date (yyyy-MM-dd). |
| `start_time`| `String` |  |  | The worklog start time (HH:mm:ss). |
| `start_date_time_utc`| `Timestamp` |  |  | The worklog start date and time in UTC. |
| `description`| `String` |  |  | The worklog description. |
| `remaining_estimate_seconds`| `Integer` |  |  | The remaining estimate in seconds. Can be set on insert and update, but is not returned by Tempo. |
| `created_at`| `Timestamp` |  |  | The date and time when the worklog was created. |
| `updated_at`| `Timestamp` |  |  | The date and time when the worklog was last updated. |
| `author_ids`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `issue_ids`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `project_ids`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `from`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `to`| `String` | yes |  | The key column, the value is taken from the query condition. |
| `updated_from`| `String` | yes |  | The key column, the value is taken from the query condition. |

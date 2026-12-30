# Schema

- [jira_issue](#jira_issue)
- [jira_issue_comments](#jira_issue_comments)
- [jira_issue_search](#jira_issue_search)
- [jira_issue_transitions](#jira_issue_transitions)
- [jira_myself](#jira_myself)

## **jira_issue**

```
jira_issue(): Object<IRowsInput>
```

Issues are the building blocks of any Jira project.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `id`| `String` |  |  | The issue identifier. |
| `key`| `String` | yes | yes | The issue key. |
| `jira_url`| `String` |  |  | The issue URL in the Jira web interface. |
| `project_key`| `String` |  |  | The issue project key. |
| `project_name`| `String` |  |  | The issue project name. |
| `status`| `String` |  |  | The issue status. |
| `status_id`| `String` |  |  | The issue status identifier. |
| `created`| `Timestamp` |  |  | The issue creation date and time. |
| `creator_account_id`| `String` |  |  | The issue creator account identifier. |
| `creator_display_name`| `String` |  |  | The issue creator name. |
| `reporter_account_id`| `String` |  |  | The issue reporter account identifier. |
| `reporter_display_name`| `String` |  |  | The issue reporter name. |
| `summary`| `String` |  |  | The issue summary. |
| `priority`| `String` |  |  | The issue priority. |
| `priority_id`| `String` |  |  | The issue priority identifier. |
| `description`| `String` |  |  | The issue description. |

## **jira_issue_comments**

```
jira_issue_comments(): Object<IRowsInput>
```

Get issue comments.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `id`| `String` |  |  | The comment identifier. |
| `issue_id`| `Integer` | yes | yes | The comment issue identifier. |
| `author_account_id`| `String` |  |  | Author account id. |
| `author_display_name`| `String` |  |  | Author name. |
| `author_email_address`| `String` |  |  | Author email. |
| `update_author_account_id`| `String` |  |  | Update author account id. |
| `update_author_display_name`| `String` |  |  | Update author name. |
| `update_email_address`| `String` |  |  | Update author email. |
| `body`| `String` |  |  | Comment body. |
| `created`| `Timestamp` |  |  | Creation date and time. |
| `updated`| `Timestamp` |  |  | Update date and time. |

## **jira_issue_search**

```
jira_issue_search(): Object<IRowsInput>
```

Search issues using JQL.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `id`| `String` |  |  | The issue identifier. |
| `key`| `String` |  |  | The issue key. |
| `jira_url`| `String` |  |  | The issue URL in the Jira web interface. |
| `project_key`| `String` |  |  | The issue project key. |
| `project_name`| `String` |  |  | The issue project name. |
| `status`| `String` |  |  | The issue status. |
| `status_id`| `String` |  |  | The issue status identifier. |
| `created`| `Timestamp` |  |  | The issue creation date and time. |
| `creator_account_id`| `String` |  |  | The issue creator account identifier. |
| `creator_display_name`| `String` |  |  | The issue creator name. |
| `reporter_account_id`| `String` |  |  | The issue reporter account identifier. |
| `reporter_display_name`| `String` |  |  | The issue reporter name. |
| `summary`| `String` |  |  | The issue summary. |
| `priority`| `String` |  |  | The issue priority. |
| `priority_id`| `String` |  |  | The issue priority identifier. |
| `jql`| `Void` | yes | yes | JQL. |

## **jira_issue_transitions**

```
jira_issue_transitions(): Object<IRowsInput>
```

Get the transitions (available statuses) the current user can perform on the issue.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `id`| `String` |  |  | The transition identifier. |
| `name`| `String` |  |  | The transition name. |
| `issue_key`| `String` | yes | yes | The issue key. |
| `status`| `String` |  |  | The issue status after the transition. |
| `status_id`| `String` |  |  | The issue status identifier after the transition. |
| `status_category`| `String` |  |  | The category of the issue status after the transition. |
| `has_screen`| `Boolean` |  |  | Does the transition have a screen. The screen can have required fields. |

## **jira_myself**

```
jira_myself(): Object<IRowsInput>
```

Get the current user and the Jira site.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `account_id`| `String` |  |  | The user account identifier. |
| `account_type`| `String` |  |  | The user account type. |
| `display_name`| `String` |  |  | The user name. |
| `email_address`| `String` |  |  | The user email. It can be hidden by the privacy settings. |
| `active`| `Boolean` |  |  | Is the user active. |
| `time_zone`| `String` |  |  | The user time zone. |
| `locale`| `String` |  |  | The user locale. |
| `cloud_id`| `String` |  |  | The Jira Cloud site identifier. Available only with OAuth2 authorization. |
| `site_url`| `String` |  |  | The Jira site URL. |

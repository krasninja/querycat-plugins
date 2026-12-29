# Schema

- [git_commits](#git_commits)
- [git_refs](#git_refs)
- [git_tags](#git_tags)

## **git_commits**

```
git_commits(work_dir?: String := '.', ref?: String := 'HEAD'): Object<IRowsIterator>
```

Get Git commit history.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `sha1`| `String` |  |  | Commit SHA-1. |
| `short_sha1`| `String` |  |  | Abbreviated commit SHA-1. |
| `message`| `String` |  |  | Full commit message. |
| `author_name`| `String` |  |  | Author name. |
| `author_email`| `String` |  |  | Author email. |
| `author_date`| `Timestamp` |  |  | Author date. |
| `committer_name`| `String` |  |  | Committer name. |
| `committer_email`| `String` |  |  | Committer email. |
| `committer_date`| `Timestamp` |  |  | Committer date. |

## **git_refs**

```
git_refs(work_dir?: String := '.'): Object<IRowsIterator>
```

Get Git refs (branches, tags).

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `full_name`| `String` |  |  | Branch or tag full name. |
| `name`| `String` |  |  | Branch or tag short name. |
| `upstream`| `String` |  |  | The name of a local ref which can be considered "upstream". |
| `is_current`| `Boolean` |  |  | Is it the current active ref/branch. |
| `is_remote`| `Boolean` |  |  | Is it the remote ref. |
| `is_merged`| `Boolean` |  |  | Is it merged to the current ref. |
| `is_tag`| `Boolean` |  |  | Is it the tag ref. |
| `sha1`| `String` |  |  | Branch or tag SHA-1. |
| `message`| `String` |  |  | Branch or tag message. |
| `author_name`| `String` |  |  | Author name. |
| `author_email`| `String` |  |  | Author email. |
| `author_date`| `Timestamp` |  |  | Author date. |
| `committer_name`| `String` |  |  | Committer name. |
| `committer_email`| `String` |  |  | Committer email. |
| `committer_date`| `Timestamp` |  |  | Committer date. |

## **git_tags**

```
git_tags(work_dir?: String := '.'): Object<IRowsIterator>
```

Get Git tags.

| Name | Type | Key | Required | Description |
| --- | --- | --- | --- | --- |
| `full_name`| `String` |  |  | Tag full name. |
| `name`| `String` |  |  | Tag short name. |
| `upstream`| `String` |  |  | The name of a local ref which can be considered "upstream". |
| `is_current`| `Boolean` |  |  | Is it the current active ref. |
| `is_remote`| `Boolean` |  |  | Is it the remote ref. |
| `is_merged`| `Boolean` |  |  | Is it merged to the current ref. |
| `is_tag`| `Boolean` |  |  | Is it the tag ref. |
| `sha1`| `String` |  |  | Tag SHA-1. |
| `message`| `String` |  |  | Tag message. |
| `author_name`| `String` |  |  | Author name. |
| `author_email`| `String` |  |  | Author email. |
| `author_date`| `Timestamp` |  |  | Author date. |
| `committer_name`| `String` |  |  | Committer name. |
| `committer_email`| `String` |  |  | Committer email. |
| `committer_date`| `Timestamp` |  |  | Committer date. |

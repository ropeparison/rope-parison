# Rope history

30 December 2026. The owner asked for a lasting record of submissions and decisions. Pending edits are still removed once they are approved or rejected, but the history now keeps what they said.

## What is recorded

One entry per event, in `dbo.RopeHistory`: the time (UTC), the action, the rope's ID and name at that moment, the submission ID, and each field's value before and after.

| Action | Changes recorded |
| --- | --- |
| Rope added | Every value given |
| Edit submitted | The proposed changes |
| Edit approved | The changes made to the rope, including measurements cleared by a new category |
| Edit rejected | The proposed changes, against the rope at that time |
| Rope verified | None |
| Rope deleted | Every value it had |
| Edit discarded | The proposed changes of an edit still waiting when its rope was deleted |

`RopeUpdated` covers the direct update in the service, which no page uses.

- An entry is saved in the same transaction as its change, so neither can exist without the other.
- Entries have no foreign keys, so they survive when a rope or brand is deleted. Brands and categories are stored by name.
- An edit's entries share its submission ID. Old ungrouped edits have none.
- Nothing in the app changes or deletes an entry.

**It does not record who.** Visitors have no accounts and moderators share a password, so the app doesn't know. No address or device details are stored. This needs [individual sign-in](BACKEND_AUTHORIZATION.md).

History starts when the table is added. Earlier decisions can't be recovered. Edits already waiting then have no "submitted" entry, but their decision entry shows what they proposed.

## Reading it

The classic site's menu has **Rope History** (`/ropeHistory`), 50 entries to a page. It needs the password for processing edits. There is no HTTP route, because nothing else needs one yet.

## Release

The owner ran [the script](../deployment/Add-RopeHistory.sql) on `RopeParisonData` on 30 December 2026. It reported 164 ropes and an empty history. It had to run before merging, because a merge to main can deploy by itself. Without the table, the new app cannot save additions, edits or decisions. The live app ignores the table, so the script can run at any time before the merge.

The script applies migration 15 (`20261230123000_RopeHistory`). It adds one empty table and changes nothing else. It can be rerun, refuses other databases, and refuses a database without migration 14.

## Checks

- The script ran twice on `RopeParison_Local`, and twice in a disposable test database, which then had no pending migrations and accepted an update.
- New SQL tests cover every action except the unused direct update, the order of entries, entries outliving their rope, paging, the password, and no entry after a failed or refused change.
- In Edge, on a throwaway copy of the local database: an edit and a new rope sent from the new site, one approval and one rejection on the classic site, then all four entries on the history page. A wrong password showed nothing.

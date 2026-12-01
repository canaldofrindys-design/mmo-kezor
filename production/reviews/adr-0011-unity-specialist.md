# ADR-0011 review (unity-specialist)

**Verdict: CONCERNS.** The approach is sound: the interfaces use only BCL types (netstandard2.1 is fine) and the drivers stay in the host. Two holes can still duplicate items, and the migration plan leaves out the synchronous loads.

1. **Blocking — Implementation Guidelines + Decision §5.** The hero is enqueued by the World (autosave, trade) and by the Realm (`VaultCommit`, one hop later). An old snapshot can arrive after a trade and undo it. Coalescing "in place" does the same. Fix: "Every `SnapshotItem` **must** carry `Seq` per key from the owning thread. The writer skips any `Seq` ≤ the last one written. Coalescing removes the pending batch and appends the new one at the tail, only when both have the same set of keys."

2. **Blocking — Migration Plan.** `Create`, `Register`, `Auth`, `CharList` (N `Load`s), `Play`, `Login` and `DeleteChar` touch the repository inside the tick. Only `SaveCharacter`/`SaveAll` are listed. With async writes, two `CREATE`s with the same name both pass the check, and the `UPSERT` overwrites the first. Add: "3a. Checks and the list come from `LoadRequest` (`LoadCharacterList` reads the index columns). Creating a character or account uses an `INSERT`-only item that fails on conflict. `DeleteChar` is one `SaveBatch`."

3. **Should-fix — Key Interfaces.** `CharacterSnapshot` and the others from ADR-0010 do not derive from `SnapshotItem`. `LoadRequest`/`LoadResult` and the backup item are not defined. Define the subtypes (`CharItem`…`CreateItem`, `BackupItem`). Add: "`Items` **must** be an array copied by the producer." Cite the `IsExternalInit` polyfill from ADR-0010.

4. **Should-fix — Guidelines (SQLite).** `Open` uses `Cache=Shared`. Its table locks return `SQLITE_LOCKED` and ignore `busy_timeout`. Write: "`Cache=Private`, one connection held by the writer, WAL, `synchronous=NORMAL` (may lose the last commit on power loss), `busy_timeout=5000` + `Default Timeout=5`." Microsoft.Data.Sqlite retries until `CommandTimeout`, which defaults to 30 s. Add: "`VACUUM INTO` outside a transaction, target must not exist."

5. **Should-fix — Migration Plan §2 (driver API).** Microsoft.Data.Sqlite and MySqlConnector throw if `cmd.Transaction` is not set while a transaction is open. The `Exec`/`Query` helpers do not set it. Add: "helpers take `DbTransaction`. MySQL: retry the batch on 1213/1205 and on a dropped connection." Nit: `VALUES(col)` is deprecated since MySQL 8.0.20.

6. **Should-fix — Decision §6.** The backup "through the queue" comes after `DrainAndStop`. `Program.cs` waits 15 s (SIGTERM) or 4.5 s (SIGHUP), which is less than the 30 s in Risks. Fix: "stop → `SaveBatch` from everyone → `BackupItem` → `DrainAndStop(10 s)` → `pending/*.json` → `stop.Set()`. `Enqueue` after stop goes to `pending/`, never dropped silently."

7. **Should-fix — Verification Required (editor).** `ServerBootstrap` saves in both `OnApplicationQuit` and `OnDestroy`. The second call enqueues to a stopped writer. Since Play Mode runs without domain reload, add: "the writer is owned by `RealmHost` (never `static`), uses `IsBackground` and no `Thread.Abort`. `OnDisable`/`OnApplicationQuit`/`beforeAssemblyReload` call an idempotent `Stop` (drain + `Join`). Replies to a destroyed `World` are discarded. `JsonFileRepository`: `File.Replace` retries 3× (antivirus), and `Dispose` without `Commit` deletes the `.tmp` files."

8. **Should-fix — Guidelines (retry).** The writer (backoff) and the owner ("dirty") both retry the same failure. Pick one: "the writer retries at the head of the queue. `Ok:false` only after N failures."

9. **Should-fix — Migration Plan (import/load).** `ImportJson` saves row by row with no transaction. A partial failure leaves `accounts>0` and the import never runs again. Fix: "a single UoW, before the writer starts". Add: "`Load*` return JSON. `CharacterFromJson` (which assigns the id) runs on the World. `_nextId` comes out of the repositories."

10. **Nit — Problem Statement.** The first backup runs about 60 s after startup, then every 6 h. Existing databases have no `schema_version`, so treat them as v1.

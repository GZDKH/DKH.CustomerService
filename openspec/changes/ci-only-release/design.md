## Decisions
Use the shared CI-only include after the service templates. The root CI
file must change. Only named review and OpenSpec evidence and README may
accompany it. The verification job checks both revisions. A failed diff
fails the check. Other changes retain the original release paths.

## Cross-repository impact
No changes to application contracts, packages, events, migrations,
downstream consumers, or production settings.

## Rollback
Revert the entrypoint and its evidence together to restore the previous graph.

## Check scheduling
Use the shared OpenSpec fast route for the matching project on merge
requests and default branch pushes. Evidence and archive checks retain
their normal Docker fallback for other sources. The validator uses the
dedicated runner and fast cache compression. The three jobs use the
approved Python and Node images without services or a Docker socket.

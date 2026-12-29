## 1. Service CI
- [x] 1.1 Check the service profile and verify native selection with a full fallback.

Shared checks ran in [Infrastructure validation](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/jobs/275820).

- **Changed C# file**. Formatter replay on `ExperienceEntryTests.cs` includes that file alone.
- **Native build**. Local Release run of the integration project builds its references and returns passing native tests. CI Lint preserves the independent native build.
- **Unknown inputs**. `test_broad_or_unavailable_base_keeps_full_commands` preserves full checks for broad changes.
- **Current isolated class**. Git selector replay of `ExperienceEntryTests.cs` selects just `ExperienceEntryTests`.
- **Mandatory native checks**. `test_custom_consumers_keep_outputs_for_downstream_commands` retains the full integration commands. The native boundary test writes compiler evidence and production roles.

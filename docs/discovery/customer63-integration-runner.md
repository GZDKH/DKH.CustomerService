# Customer integration runner

[Issue 63](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/issues/63) tracks the Platform 1.9.1 qualification. The package reached main through !234. The only remaining change here is the integration runner selection.

Discovery decision **fix**. The inherited integration template at Infrastructure e46bbd3f uses a separate job network and reaches Docker-published ports at 172.17.0.1. The runner with tag dkh satisfies that contract. The um890 runner uses a separate Docker bridge and needs a different profile. Both had the original dkh-dotnet-build tag.

| Customer job | Runner | Job gateway | Result |
|---|---|---|---|
| [249812](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/jobs/249812) | 5 | 172.18.0.1 | Passed |
| [251271](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/jobs/251271) | 2 | 172.30.7.1 | ResourceReaper initialization failed |
| [255879](https://gitlab.xnata.com/gzdkh/services/DKH.CustomerService/-/jobs/255879) | 2 | 172.30.9.1 | Same fixture initialization failure with the prerequisite image |

GitLab CI lint accepted the merged YAML. Comparing the job tags with online project runners selected runners 2 and 5 before the change and only 5 afterwards. Recheck this match if runner tags or Docker bridges change. The extra tag may increase queue time. Keep per-build isolation, Ryuk, the complete test command and the compiler evidence checks enabled. No changes to runner configuration, product code or deployment rules.

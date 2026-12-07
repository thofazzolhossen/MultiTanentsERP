# Developer tooling (Docker Compose)

Local, disposable infrastructure for development. Nothing in this folder is
required to run MultiTERP; it is only used by developers and CI.

Currently included:

| Tool | URL | Purpose |
|---|---|---|
| SonarQube | http://localhost:9000 | Static analysis + test coverage |

## Layout

```
devops/
├── compose.yaml          # all local tools live here
├── .env.example          # template for local secrets/settings
├── sonar/
│   ├── scan.ps1          # Windows / PowerShell scanner
│   └── scan.sh           # Linux / macOS scanner
└── README.md
```

## First run

```powershell
cd devops
Copy-Item .env.example .env
docker compose up -d
cd ..
```

The first start takes about a minute. Open <http://localhost:9000> and log in
with `admin` / `admin`, change the password, then create a token under
**My Account → Security**.

Run an analysis from the repository root:

```powershell
$env:SONAR_TOKEN = "<token>"
pwsh devops/sonar/scan.ps1
```

The script installs `dotnet-sonarscanner` if needed, builds the solution, runs
the tests with OpenCover coverage, and uploads the results. On Linux/macOS use
`./devops/sonar/scan.sh` instead.

> On Linux hosts, SonarQube's embedded Elasticsearch needs
> `sudo sysctl -w vm.max_map_count=524288` before the first start.

## Troubleshooting

- **SonarQube keeps restarting / `vm.max_map_count ... too low`** — raise the
  limit for the embedded Elasticsearch. On Linux: `sudo sysctl -w vm.max_map_count=524288`.
  On Docker Desktop (WSL2): `wsl -d docker-desktop sysctl -w vm.max_map_count=524288`,
  or add `kernelCommandLine = sysctl.vm.max_map_count=524288` to the `[wsl2]`
  section of `%UserProfile%\.wslconfig` and restart Docker Desktop.
- **Out of memory** — allocate at least 4 GB to Docker Desktop.
- **Port 9000 is taken** — change `SONARQUBE_PORT` in `devops/.env`.

## Day-to-day commands

```powershell
cd devops
docker compose ps
docker compose logs -f sonarqube
docker compose down          # stop, keep data
docker compose down -v       # stop and delete all tool data
```

## Adding another tool

The stack is intentionally one Compose file so future tools are additive:

1. Add the service(s) to `compose.yaml`. Prefix service names, volumes and
   environment variables with the tool name (for example `seq_data`).
2. Put credentials/settings in `.env` and document the new keys in
   `.env.example`. Never commit `devops/.env`.
3. Make optional tools opt-in with a profile, so the default stack stays small:

   ```yaml
   seq:
     image: datalust/seq:latest
     profiles: ["seq"]
     environment:
       ACCEPT_EULA: "Y"
     ports:
       - "5341:80"
   ```

   Start it with `docker compose --profile seq up -d`.
4. Add a row to the table above and, if the tool needs a CLI step, a script
   under `devops/<tool>/`.

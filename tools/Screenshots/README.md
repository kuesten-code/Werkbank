# Screenshots (Demo-Stack)

Getrennter Werkbank-Stack mit eigener Datenbank für Screenshots und Übersetzungsprüfung – berührt `./data` nicht.

```bash
python3 tools/Screenshots/make-compose.py
docker compose -f tools/Screenshots/docker-compose.screens.yml up -d --build   # Host: http://127.0.0.1:18080
# Erstes Mal: Setup (Englisch, ohne Login) per POST /api/setup/complete, Demo-Firma per PUT /api/company,
# dann: dotnet run --project tools/SeedDemo -- "Host=localhost;Port=15432;Database=kuestencode_dev;Username=postgres;Password=dev_password"
docker exec -i kuestencode_postgres_screens psql -U postgres -d kuestencode_dev < tools/Screenshots/demo-extras.sql
docker run --rm --network host -u $(id -u):$(id -g) -e HOME=/work -v $PWD/tools/Screenshots:/work -w /work \
  mcr.microsoft.com/playwright:v1.48.2-jammy sh -c "npm i --no-audit --no-fund && node shots.js pages.json out"
docker compose -f tools/Screenshots/docker-compose.screens.yml down -v   # alles wieder entfernen
```

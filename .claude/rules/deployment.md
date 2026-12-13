---
paths:
  - "Dockerfile"
  - "docker-compose.yml"
  - ".dockerignore"
  - "web/Dockerfile"
  - "web/nginx.conf.template"
  - "native/**"
  - "storage/**"
---

# Deployment and storage rules

- **Docker image:** multi-stage, the .NET 10 ASP.NET runtime image, runs as a non-root user, exposes `8080`, and
  contains the CFITSIO runtime library. `docker compose up -d --build` starts the API (`:8080`) and web UI (`:3000`).
- **CFITSIO** is built from a pinned upstream source release with checksum verification in a dedicated build
  stage, not an OS package of arbitrary version or a copied binary. Local developer binaries live in gitignored
  `native/<rid>/` and are copied by `Directory.Build.props`.
- **Storage** is the local filesystem under `Storage:RootPath` (`./storage` locally, `/app/storage` in Docker). The
  recommended deployment bind-mounts the host `storage/` directory (`./storage:/app/storage`), which is the
  persistence boundary: staged FITS files must survive container deletion and recreation.
  - No Docker-specific storage logic in the application, and no copying persistent files elsewhere in the container.
  - No database or S3 for persistence. The host `storage/` directory is never committed.
  - Back up important staged data independently of Docker.
- **No secrets** in the image, compose file or `web/` configuration.
- When a change touches native dependencies or deployment, validate the container as well as the build and tests.

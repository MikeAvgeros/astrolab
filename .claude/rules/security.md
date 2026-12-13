# Security rules (always loaded)

AstroLab has **no authentication, authorisation or rate limiting of its own**. Do not add them, or invent
identities, claims or roles, without an explicit decision. Never trust a caller-supplied identity header, and
never bypass auth to make a test pass.

- **Secrets and credentials:** none in the repo, `docker-compose.yml` or the `Dockerfile`. Never write a token or
  secret anywhere, never ask the user to paste one into chat, never mint one by hand. Examples and test data are
  synthetic.
- No production actions, remote modifications or deployments. Deployment is human-operated.
- Report concerns with evidence and a specific remediation.

Code-level rules (logging, uploads, outbound calls, information leakage) are in `security-implementation.md`,
which loads when you work on C# files.

# Review guidelines

Shared by the `code-review`, `rules-compliance-review` and `performance-review` skills, and for any diff review.
This file is not loaded automatically; the review skills read it.

- Prefer a fresh session. Read the diff against `origin/main` (ask if the base is ambiguous), the surrounding
  code and the rule file for the area (`CLAUDE.md` lists them).
- Do not modify files, approve or deploy, or re-check what the build and tests already enforce.
- Raise only findings you can support, and prefer this repository's conventions to personal preference.
- Report highest severity first with `file:line`, evidence, impact, a recommendation and a regression test.
  Separate confirmed defects from hypotheses, and note checks run and limitations.
- With no findings, say so without claiming the code is defect-free.

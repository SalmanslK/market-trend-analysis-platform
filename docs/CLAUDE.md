# Docs — rules for writing documentation

Loaded when you work under `docs/`. The Book's rules for writing documents come first, the same in every
project, imported from `.claude/book/`; this project's own follow them.

@../.claude/book/docs.md

# This project's own rules for its documents

## Requirements (`requirements/`, read-only)

- **This project has no FSD, no QA artifacts and no client documents** (`requirements/read-me.txt` lists no live source): it is a
  personal project, and the user's own requests are its requirements. What was agreed, done and decided against is
  [`TRACKER.md`](../TRACKER.md); how each feature behaves is [`SETUP_CHECKLIST.md`](../SETUP_CHECKLIST.md). Where the
  Book's rules say "the FSD", read those two and ask the user; nothing is posted as an FSD comment.
- **Permissions:** none. The app has one user, on their own computer, with no logins or roles
  ([`system-overview.md`](system-overview.md#users-and-roles)), so there is no permissions matrix or catalogue.
- **Which document wins** when two disagree: [`open-questions.md`](open-questions.md#which-document-wins).

# Upgrading Themes

- [x] Confirm the review request and check out the existing v9.1 documentation branch.
- [x] Move shared guidance for v7 through v9.1 to a versioned guide. Keep Material style changes and earlier migrations in the Material guide.
- [x] Link both guides, update the overview and navigation, and check existing references.
- [x] Build the documentation and run the documentation checks.

## Review

DocFX built the documentation with no errors. The seven warnings for references to the external Uno docs match the original PR branch. All 125 internal article and navigation links checked in the rendered output resolve.

Spell checking, generated style verification, and Markdown lint on changed files passed. Repository-wide Markdown lint reported the same 24 table alignment errors as the unmodified branch. The style generator also warned about the missing Dark definition for `CalendarDatePickerHeight`. No application code changed.

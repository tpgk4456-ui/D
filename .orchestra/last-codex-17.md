Implemented Task 17 in the main project only.

- Hints show full text without paging: 44 pt, up to three lines, bottom edge +14°.
- Dialogue pages break at clauses, prefer three lines for narration/Scripture, and retain references.
- Dialogue moved to −20°; checks enforce a 24 px margin and light-target clearance.
- Fixed S0_31 bark rewrapping; expanded ko/en fit tests.

Validation: Roslyn **0 errors, 0 warnings** across four assemblies; **53 standalone tests passed**. Supplemental font metrics passed all 132 localized lines and 44 hints.

Unity tests and fresh snapshots remain assigned to the orchestrator.
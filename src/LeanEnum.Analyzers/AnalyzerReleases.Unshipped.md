### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
LE001 | Usage | Error | A type derived from a smart enum declares a public static member of the enum
LE002 | Usage | Error | A static initializer uses the members of a smart enum before all of them exist, directly or through its own code
LE003 | Usage | Error | A smart enum instance is created outside a public static field of the enum

# Solution inspection audit

The full source was inspected with JetBrains InspectCode 2026.3.2.1, solution-wide analysis, source generation and the HINT threshold enabled, using SDK 11.0.101 on Windows

The temporary inspection solution contains all eleven existing projects: runtime, four optional aspect packages, generator, tests, sample, benchmarks, memory probe and standalone package consumer. It is an inspection input outside the repository; no new product project or dependency was added

## Results

| Severity | Before | After |
|---|---:|---:|
| Errors | 0 | 0 |
| Warnings | 69 | 0 |
| Informational/style suggestions | 329 | 75 |

## Fixes

- Explicitly initialize InvocationContext.ResultValue to default! after zeroing the struct: a logical result is unavailable before target completion or an aspect override, and the existing default-result semantics and field layout are preserved
- Guard nullable test-host metadata, annotation lookup and assertion results with explicit failures that describe the violated expectation
- Remove redundant ValueTask initialization, terminal returns, casts, generic arguments, tuple labels, imports and namespace qualifiers
- Narrow a configuration helper to private, make the stateless binding helper static and make logging configuration get-only
- Simplify trivial accessors and constant test inputs without changing their behavior
- Use the intercepted parameter metadata for benchmark validation errors, declare annotation usage and reject unknown benchmark modes
- Align the memory probe's root namespace with its existing source namespace
- Use asynchronous scope and provider disposal in the package-only consumer
- Set the repository's block namespace preference in .editorconfig instead of converting files away from the required layout
- Restore the generator release-tracking input declarations for SPG001 after a live project edit removed them, resolving build warning RS2008
- Preserve the owner's later UnitOfWork.Interfaces move and update runtime, test and package-consumer imports
- Include the root package README as hidden shared content so project-level removal of its linked None item does not break package creation

## Targeted exceptions

ReSharper comments apply to specific inspected statements or declarations, with reasons beside them. NUnit delegates run before their enclosing resource scopes end; Parallel.For joins workers and Task.WhenAll finishes tasks before provider disposal. Stateful-convention tests intentionally change their captured selector

Consumer-facing aspect hooks, metadata and fluent registration results remain available across assembly boundaries. BenchmarkDotNet writes parameters through reflection, and its toolchain constructors use null for default CLI/build paths. The four null arguments share one expression-scoped suppression with an immediate restore

Synchronous test disposal and mixed synchronous/asynchronous calls remain deliberate coverage. Indexed metadata/argument loops and the explicit invocation flag field preserve the existing runtime structure. The metadata test retains an explicit property override and event storage to exercise accessor discovery

Roslyn CA1859 is suppressed only around four benchmark baseline fields so both direct and proxied measurements use interface dispatch. CA1861 is suppressed only within the five affected test files, with restores, to keep expectation arrays local to independent test cases. Neither rule is disabled for production code

## Suggestions left visible

The 75 remaining findings are informational suggestions, not unresolved warnings. They were reviewed and remain visible: alternate switch/pattern/conditional syntax, brace removal on empty types, variable placement/type syntax, LINQ conversion, dictionary convenience calls and member/variance suggestions on test or framework contracts. No solution-wide correctness inspection was disabled and no broad cleanup was applied merely to reach a zero-suggestion count

| Inspection | Remaining suggestions |
|---|---:|
| ArrangeRedundantParentheses | 4 |
| CanSimplifyDictionaryTryGetValueWithGetValueOrDefault | 2 |
| ConvertConditionalTernaryExpressionToSwitchExpression | 2 |
| ConvertIfStatementToNullCoalescingExpression | 1 |
| ConvertIfStatementToReturnStatement | 4 |
| ConvertIfStatementToSwitchStatement | 8 |
| ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator | 1 |
| InvertIf | 8 |
| MergeIntoLogicalPattern | 7 |
| MergeIntoPattern | 7 |
| MergeSequentialChecks | 1 |
| PropertyCanBeMadeInitOnly.Global | 2 |
| RedundantTypeDeclarationBody | 15 |
| ReplaceWithFieldKeyword | 1 |
| SuggestVarOrType_SimpleTypes | 2 |
| TailRecursiveCall | 1 |
| TooWideLocalVariableScope | 2 |
| TypeParameterCanBeVariant | 2 |
| UnusedMember.Global | 2 |
| UseNegatedPatternMatching | 2 |
| UseNullPropagation | 1 |

## Validation and limits

- Release solution build with warnings as errors passed with zero compiler warnings/errors
- All 178 discovered tests passed, zero skipped
- All five 2027.0.0-preview.4 packages passed dependency/content inspection and the independent package-only consumer
- The sample passed caching, parameter contracts, Task and ValueTask checks
- InspectCode reported zero errors and zero warnings across all eleven projects

Raw before/after SARIF reports, the starting source snapshot, the final test receipt and the source/package hashes are retained in the local review bundle

The initial standalone memory-probe scan fell back to an old referenced output assembly; the authoritative before/after scans load all current projects together and resolve their source correctly. The final scan was refreshed after clearing its disposable analysis cache so shared settings applied to untouched files as well

Disk exhaustion interrupted the first source write. Only this task's interrupted edits were recovered byte-for-byte from the pre-edit snapshot, then reapplied. The ignored, reproducible verification NuGet cache was removed to recover space; source and historical benchmark evidence were retained

The existing 59 throughput/allocation cases and twenty memory-process measurements still describe the earlier Preview 3 compact snapshot. No fresh performance measurement is claimed for this cleanup. Inspector results describe the recorded command-line version/settings; personal Visual Studio/ReSharper profiles or inspections unavailable to the command-line tool may differ

The owner Core README deletion, license edit and six project-file README exclusions remain unstaged. The complete UnitOfWork interface move is included with its required consumer updates. Nothing has been committed, pushed, published or submitted remotely

# SimpleProxy issue review

Reviewed against the live issues, discussions and published 2027.0.0 behaviour on 1 January 2027. All five previously open issues have been answered and closed; no open issues remain

Each reply includes "Check out the updated version for 2027" and links to the stable [NuGet package](https://www.nuget.org/packages/SimpleProxy/2027.0.0)

| Issue | Outcome | Evidence and limits |
|---|---|---|
| [#5 Interface attributes](https://github.com/f135ta/SimpleProxy/issues/5) | Completed · [Reply](https://github.com/f135ta/SimpleProxy/issues/5#issuecomment-8283641908) | Interface method attributes select aspects without duplication on the implementation when registered through SimpleProxy. Generated DI and metadata tests cover selection and implementation precedence |
| [#14 Error handling](https://github.com/f135ta/SimpleProxy/issues/14) | Completed · [Reply](https://github.com/f135ta/SimpleProxy/issues/14#issuecomment-8283654649) | MethodAspect and AsyncMethodAspect expose OnException and Finally. Regression tests cover synchronous and awaited failures, logging, propagation, recovery, translation and cleanup |
| [#18 Framework update](https://github.com/f135ta/SimpleProxy/issues/18) | Closed as not planned for .NET 5 · [Reply](https://github.com/f135ta/SimpleProxy/issues/18#issuecomment-8283680704) | The project is maintained again and the published release targets .NET 11. This is not a claim of .NET 5 compatibility; the plan is to follow annual .NET releases |
| [#19 Awaiting BeforeInvoke](https://github.com/f135ta/SimpleProxy/issues/19) | Completed · [Reply](https://github.com/f135ta/SimpleProxy/issues/19#issuecomment-8283663033) | Use AsyncMethodAspect.BeforeAsync returning ValueTask instead of async void. Gate tests prove entry is awaited before the asynchronous target starts. Awaited hooks require Task/ValueTask service methods |
| [#20 Invocation state and concurrency](https://github.com/f135ta/SimpleProxy/issues/20) | Answered and completed · [Reply](https://github.com/f135ta/SimpleProxy/issues/20#issuecomment-8283669590) | Separate calls have separate contexts. SetTemporaryData/GetTemporaryData synchronize their key/value store, including parallel work within one asynchronous call. Writes to the same key replace each other; the last write wins. Arguments, results and typed SetState storage must not be changed concurrently. The whole context is not a concurrent-mutation API; the reply explicitly states this boundary |

Earlier closed issues also informed the refresh

| Issue | Assessment | Release requirement |
|---|---|---|
| [#6 Async methods](https://github.com/f135ta/SimpleProxy/issues/6) | Historical request was addressed for Task methods; broader modern coverage remains useful | Generated tests exercise all four Task/ValueTask result shapes, completed and suspended operations, failure and cancellation |
| [#8 Cache expiry](https://github.com/f135ta/SimpleProxy/issues/8) | Expiry exists in old code; retain and test it | Rewritten bounded cache distinguishes methods, closed generic operations, arguments and scalar representations; tests verify cached null, absolute expiry and eviction. Complex mutable keys require a custom policy |
| [#10 Parameter contracts/properties](https://github.com/f135ta/SimpleProxy/issues/10) | Valid capability request; the old explanation does not rule out method-parameter validation | Generated tests verify parameter metadata and property/indexer interception. Built-in NotNull and string NotEmpty contracts cover interface, implementation and setter parameters, including zero-allocation nullable checks. Constructor interception is outside the interface boundary |
| [#11 Service provider/lifetimes](https://github.com/f135ta/SimpleProxy/issues/11) | Lifetime correctness remains a release invariant | Generated DI tests verify actual scope resolution, tracked cleanup on failed binding, single target disposal, async-only targets, container-owned aspects, duplicate registrations and collectible non-disposable transients |
| [#15 Internal calls](https://github.com/f135ta/SimpleProxy/issues/15) | Expected interface-proxy boundary, not automatically fixed by source generation | Calls from a target directly to itself bypass its wrapper. Documented and explicitly tested on the generated path; method-body weaving is not provided |

## Verification

The release build completed with zero warnings/errors and all 211 tests passed with zero skips. The published package-only consumer passed using the public NuGet.org feed. Fully trimmed and Native AOT Windows x64 applications also passed using the packed libraries

Concurrency coverage includes 64 suspended calls with distinct contexts and 128 parallel temporary-data writes within one asynchronous context. These checks support the stated temporary-storage guarantees; they do not establish thread safety for arbitrary context mutation or reusable aspect fields

This cleanup used the existing tests and release verification; no runtime code was changed or new test run claimed. The new source and documentation remain local pending owner review; this issue cleanup did not commit or push source, and remote CI has not been exercised

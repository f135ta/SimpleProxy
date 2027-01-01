# Multi-method proxy comparison

Each row compares the same workload before and after compact contract storage. Negative change means a lower mean. Raw confidence intervals, samples and environment are retained in the JSON reports

| Workload | Parameters | Before, ns | After, ns | Change | Allocated before → after |
|---|---|---:|---:|---:|---:|
| DirectSync | Shape=Small&Aspects=1 | 4.28 | 3.71 | -13.4% | 0 → 0 B |
| ProxiedSync | Shape=Small&Aspects=1 | 27.15 | 26.87 | -1.0% | 0 → 0 B |
| CompletedTask | Shape=Small&Aspects=1 | 39.86 | 31.04 | -22.1% | 72 → 72 B |
| CompletedValueTask | Shape=Small&Aspects=1 | 33.97 | 28.75 | -15.3% | 0 → 0 B |
| MixedOperations | Shape=Small&Aspects=1 | 124.29 | 125.47 | +1.0% | 72 → 72 B |
| CreateWarm | Shape=Small&Aspects=1 | 182.28 | 97.74 | -46.4% | 144 → 120 B |
| DirectSync | Shape=Small&Aspects=3 | 3.70 | 3.68 | -0.5% | 0 → 0 B |
| ProxiedSync | Shape=Small&Aspects=3 | 57.52 | 55.02 | -4.3% | 0 → 0 B |
| CompletedTask | Shape=Small&Aspects=3 | 67.42 | 65.44 | -2.9% | 144 → 144 B |
| CompletedValueTask | Shape=Small&Aspects=3 | 65.40 | 59.54 | -9.0% | 0 → 0 B |
| MixedOperations | Shape=Small&Aspects=3 | 266.27 | 253.57 | -4.8% | 144 → 144 B |
| CreateWarm | Shape=Small&Aspects=3 | 322.72 | 163.56 | -49.3% | 312 → 208 B |
| DirectSync | Shape=Medium&Aspects=1 | 4.24 | 3.67 | -13.4% | 0 → 0 B |
| ProxiedSync | Shape=Medium&Aspects=1 | 40.00 | 28.14 | -29.7% | 0 → 0 B |
| CompletedTask | Shape=Medium&Aspects=1 | 37.91 | 31.38 | -17.2% | 72 → 72 B |
| CompletedValueTask | Shape=Medium&Aspects=1 | 29.85 | 30.64 | +2.7% | 0 → 0 B |
| MixedOperations | Shape=Medium&Aspects=1 | 390.33 | 408.44 | +4.6% | 72 → 72 B |
| CreateWarm | Shape=Medium&Aspects=1 | 412.59 | 114.56 | -72.2% | 208 → 120 B |
| DirectSync | Shape=Medium&Aspects=3 | 3.74 | 3.74 | -0.1% | 0 → 0 B |
| ProxiedSync | Shape=Medium&Aspects=3 | 54.84 | 56.79 | +3.6% | 0 → 0 B |
| CompletedTask | Shape=Medium&Aspects=3 | 72.86 | 67.37 | -7.5% | 144 → 144 B |
| CompletedValueTask | Shape=Medium&Aspects=3 | 62.16 | 59.42 | -4.4% | 0 → 0 B |
| MixedOperations | Shape=Medium&Aspects=3 | 892.69 | 903.44 | +1.2% | 144 → 144 B |
| CreateWarm | Shape=Medium&Aspects=3 | 567.65 | 247.55 | -56.4% | 376 → 208 B |
| DirectSync | Shape=Large&Aspects=1 | 3.71 | 3.67 | -0.9% | 0 → 0 B |
| ProxiedSync | Shape=Large&Aspects=1 | 27.19 | 28.21 | +3.8% | 0 → 0 B |
| CompletedTask | Shape=Large&Aspects=1 | 30.42 | 32.97 | +8.4% | 72 → 72 B |
| CompletedValueTask | Shape=Large&Aspects=1 | 31.93 | 31.96 | +0.1% | 0 → 0 B |
| MixedOperations | Shape=Large&Aspects=1 | 1284.63 | 1289.59 | +0.4% | 72 → 72 B |
| CreateWarm | Shape=Large&Aspects=1 | 1013.71 | 156.34 | -84.6% | 368 → 120 B |
| DirectSync | Shape=Large&Aspects=3 | 3.73 | 3.72 | -0.3% | 0 → 0 B |
| ProxiedSync | Shape=Large&Aspects=3 | 58.34 | 55.65 | -4.6% | 0 → 0 B |
| CompletedTask | Shape=Large&Aspects=3 | 66.80 | 72.69 | +8.8% | 144 → 144 B |
| CompletedValueTask | Shape=Large&Aspects=3 | 62.07 | 60.65 | -2.3% | 0 → 0 B |
| MixedOperations | Shape=Large&Aspects=3 | 2519.51 | 2484.87 | -1.4% | 144 → 144 B |
| CreateWarm | Shape=Large&Aspects=3 | 1387.00 | 469.39 | -66.2% | 536 → 208 B |

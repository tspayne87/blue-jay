```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.26300.9974)
Unknown processor
.NET SDK 10.0.404
  [Host]   : .NET 8.0.11 (8.0.1124.51707), X64 RyuJIT AVX2
  ShortRun : .NET 8.0.11 (8.0.1124.51707), X64 RyuJIT AVX2

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | Entities | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------------- |--------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| DenseQuery             | 10000    |  38.01 μs |  4.738 μs | 0.260 μs |  1.00 |    0.01 |         - |          NA |
| SparseQuery            | 10000    |  30.15 μs |  3.726 μs | 0.204 μs |  0.79 |    0.01 |         - |          NA |
| FourAddonQuery         | 10000    |  29.39 μs |  2.053 μs | 0.113 μs |  0.77 |    0.01 |         - |          NA |
| LayerFilteredQuery     | 10000    |  11.40 μs |  1.865 μs | 0.102 μs |  0.30 |    0.00 |         - |          NA |
| DenseQueryWithGetAddon | 10000    | 179.06 μs | 65.295 μs | 3.579 μs |  4.71 |    0.09 |         - |          NA |

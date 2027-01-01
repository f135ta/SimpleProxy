namespace SimpleProxy.Benchmarks
{
    using BenchmarkDotNet.Configs;
    using BenchmarkDotNet.Environments;
    using BenchmarkDotNet.Jobs;
    using BenchmarkDotNet.Running;
    using BenchmarkDotNet.Toolchains;
    using BenchmarkDotNet.Toolchains.CsProj;
    using BenchmarkDotNet.Toolchains.DotNetCli;

    /// <summary>
    /// Runs the proxy throughput and allocation benchmarks selected on the command line
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Runs the selected benchmark cases in isolated processes
        /// </summary>
        /// <param name="args">BenchmarkDotNet command-line options</param>
        private static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--retention")
            {
                CompositeBenchmarks.MeasureRetention();
                return;
            }

            // This release's SDK validator does not recognize the .NET 11 runtime moniker
            // Use its normal generator, builder and isolated executor with an explicit target
            // BenchmarkDotNet uses null to select the installed CLI and default build paths
            // ReSharper disable AssignNullToNotNullAttribute
            var toolchain = new Toolchain("net11.0", new CsProjGenerator("net11.0", null, null, null), new DotNetCliBuilder("net11.0"), new DotNetCliExecutor(null));

            // ReSharper restore AssignNullToNotNullAttribute
            var job = Job.ShortRun.WithRuntime(CoreRuntime.CreateForNewVersion("net11.0", ".NET 11")).WithToolchain(toolchain).WithId("net11-short");

            var config = DefaultConfig.Instance.WithOptions(ConfigOptions.DisableParallelBuild).AddJob(job);

            BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
        }
    }
}

using Chatter.CQRS;
using Chatter.CQRS.DependencyInjection;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Serialization.UsingChatterJson
{
    // A trimmed (non-AOT) app runs the JIT with reflection-based serialization off. The switch is read once per
    // process, so this test reruns this assembly in a child process with the switch off in its runtimeconfig.
    public partial class WhenReflectionIsDisabledUnderTheJit
    {
        private const string ProbeArg = "trimmed-jit-probe";
        private const string NoDynamicCodeProbeArg = "no-dynamic-code-probe";

        public class DeclaredDto { public string Name { get; set; } }
        public class UndeclaredDto { public string Name { get; set; } }
        public enum ProbeStatus { Open, Closed }
        public enum ProbeULong : ulong { Max = ulong.MaxValue }
        public class EnumDto { public ProbeStatus Status { get; set; } public ProbeStatus? Nullable { get; set; } public ProbeULong Big { get; set; } }

        [JsonSerializable(typeof(DeclaredDto))]
        private partial class ProbeJsonContext : JsonSerializerContext { }

        public static int Main(string[] args)
        {
            if (args is [NoDynamicCodeProbeArg])
            {
                Console.WriteLine(ChatterJson.Options.GetConverter(typeof(ProbeStatus)) is JsonConverter<ProbeStatus>);
                Console.WriteLine(ChatterJson.Serialize(new EnumDto { Status = ProbeStatus.Closed, Nullable = ProbeStatus.Closed, Big = ProbeULong.Max }));
                var dto = ChatterJson.Deserialize<EnumDto>("{\"Status\":\"closed\",\"Nullable\":1,\"Big\":18446744073709551615}");
                Console.WriteLine($"{dto.Status} {dto.Nullable} {dto.Big}");
                return 0;
            }

            if (args is not [ProbeArg]) return 0;

            new ServiceCollection().AddChatterCqrs(new ConfigurationBuilder().Build(), typeof(IMessage).Assembly)
                .WithAotJsonSerialization(ProbeJsonContext.Default);

            Console.WriteLine(ChatterJson.Deserialize<DeclaredDto>(ChatterJson.Serialize(new DeclaredDto { Name = "declared" })).Name);
            try { ChatterJson.Serialize(new UndeclaredDto()); }
            catch (NotSupportedException e) { Console.WriteLine(e.Message); }
            return 0;
        }

        [Fact]
        public void MustUseSourceGeneratedMetadataOnly()
        {
            var output = RunProbe("System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault", ProbeArg);

            output.Should().HaveCount(2);
            output[0].Should().Be("declared");
            output[1].Should().Contain(nameof(UndeclaredDto), "an undeclared type must fail, not fall back to reflection");
        }

        // Native AOT cannot construct a typed converter per enum, so the factory falls back to a boxed converter per enum.
        [Fact]
        public void MustReadEnumsLenientlyWithoutDynamicCode()
        {
            var output = RunProbe("System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported", NoDynamicCodeProbeArg);

            output.Should().Equal("False", "{\"Status\":1,\"Nullable\":1,\"Big\":18446744073709551615}", "Closed Closed Max");
        }

        private static string[] RunProbe(string disabledSwitch, string probeArg)
        {
            var dll = typeof(WhenReflectionIsDisabledUnderTheJit).Assembly.Location;
            var config = JsonNode.Parse(File.ReadAllText(Path.ChangeExtension(dll, ".runtimeconfig.json")));
            config["runtimeOptions"]["configProperties"] ??= new JsonObject();
            config["runtimeOptions"]["configProperties"][disabledSwitch] = false;
            var runtimeConfig = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.runtimeconfig.json");
            File.WriteAllText(runtimeConfig, config.ToJsonString());

            try
            {
                using var probe = Process.Start(new ProcessStartInfo("dotnet", ["exec", "--runtimeconfig", runtimeConfig, dll, probeArg]) { RedirectStandardOutput = true, RedirectStandardError = true });
                var output = probe.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
                probe.WaitForExit();

                probe.ExitCode.Should().Be(0, probe.StandardError.ReadToEnd());
                return output;
            }
            finally
            {
                File.Delete(runtimeConfig);
            }
        }
    }
}

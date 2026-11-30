using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using OrderPipelineDemo;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace OrderPipeline.ArchitectureTests;

// Runs against OrderPipelineDemo, where OrderProcessor still takes a BlobContainerClient.
public class FirstAttemptTests
{
    private static readonly Architecture Before = new ArchLoader()
        .LoadAssemblies(typeof(OrderProcessor).Assembly)
        .Build();

    [Fact]
    public void Types_without_referenced_types_misses_the_blob_client()
    {
        var rule = Types().That().HaveName("OrderProcessor").Should()
            .NotDependOnAny(Types().That().ResideInNamespaceOrBelow("Azure.Storage"));

        Assert.True(rule.HasNoViolations(Before));
    }

    [Fact]
    public void Types_with_referenced_types_catches_the_blob_client()
    {
        var rule = Types().That().HaveName("OrderProcessor").Should()
            .NotDependOnAny(Types(true).That().ResideInNamespaceOrBelow("Azure.Storage"));

        var failure = Assert.Throws<FailedArchRuleException>(() => rule.Check(Before));
        Assert.Contains("Azure.Storage.Blobs.BlobContainerClient", failure.Message, StringComparison.Ordinal);
    }
}

using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Extensions;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using OrderPipeline.Application;
using OrderPipeline.Domain;
using OrderPipeline.Functions;
using OrderPipeline.Infrastructure;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace OrderPipeline.ArchitectureTests;

public class LayerRulesTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            typeof(Order).Assembly,
            typeof(IssueInvoice).Assembly,
            typeof(BlobInvoiceStore).Assembly,
            typeof(OrderProcessor).Assembly)
        .Build();

    private static readonly IObjectProvider<IType> Domain =
        Types().That().ResideInAssembly(typeof(Order).Assembly).As("Domain");

    private static readonly IObjectProvider<IType> Application =
        Types().That().ResideInAssembly(typeof(IssueInvoice).Assembly).As("Application");

    private static readonly IObjectProvider<IType> Infrastructure =
        Types().That().ResideInAssembly(typeof(BlobInvoiceStore).Assembly).As("Infrastructure");

    // The host assembly also holds Program.cs (the composition root, allowed to wire up Infrastructure)
    // and the types the Worker SDK generates; the rule is about the trigger classes.
    private static readonly IObjectProvider<IType> Functions =
        Classes().That().FollowCustomPredicate(DeclaresFunction, "declare [Function] methods").As("Functions");

    // Types(true): the SDK assemblies are not loaded, so Types() would hold none of their types.
    private static readonly IObjectProvider<IType> AzureSdk =
        Types(true).That().ResideInNamespaceOrBelow("Azure")
            .Or().ResideInNamespaceOrBelow("Microsoft.Azure")
            .As("Azure SDK types");

    private static readonly IObjectProvider<IType> StorageClients =
        Types(true).That().ResideInNamespaceOrBelow(typeof(BlobContainerClient).Namespace!)
            .As("Blob Storage client types");

    [Fact]
    public void Domain_does_not_depend_on_the_Azure_SDK() =>
        Types().That().Are(Domain).Should().NotDependOnAny(AzureSdk).Check(Architecture);

    [Fact]
    public void Application_does_not_depend_on_Infrastructure() =>
        Types().That().Are(Application).Should().NotDependOnAny(Infrastructure).Check(Architecture);

    [Fact]
    public void Functions_do_not_depend_on_Infrastructure_or_storage_clients() =>
        Types().That().Are(Functions).Should()
            .NotDependOnAny(Infrastructure)
            .AndShould().NotDependOnAny(StorageClients)
            .Check(Architecture);

    // NotDependOnAny passes on an empty set, so a typo in a namespace would turn a rule into a no-op.
    [Fact]
    public void Forbidden_sets_are_not_empty()
    {
        Assert.NotEmpty(AzureSdk.GetObjects(Architecture));
        Assert.NotEmpty(StorageClients.GetObjects(Architecture));
        Assert.NotEmpty(Infrastructure.GetObjects(Architecture));
    }

    private static bool DeclaresFunction(Class type) =>
        type.Members.Any(member => member.HasAttribute(typeof(FunctionAttribute).FullName!));
}

using System.Reflection;

namespace BashaHishab.UnitTests;

public sealed class ArchitectureBoundaryTests
{
    [Theory]
    [InlineData("BashaHishab.Domain")]
    [InlineData("BashaHishab.Application")]
    public void CoreAssembliesDoNotDependOnWebOrPersistence(string assemblyName)
    {
        var references = Assembly.Load(assemblyName).GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference =>
            reference.Name is "BashaHishab.Web" or "BashaHishab.Infrastructure"
            || reference.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true
            || reference.Name?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true);
    }
}

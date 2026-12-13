using System.Reflection;
using Core.Domain;

namespace Core.Tests;

public class CoreLayerGuardTests
{
    [Fact]
    public void CoreAssembly_DoesNotReferenceEfAspNetOrOuterLayers()
    {
        AssemblyName[] references = typeof(BookCopy).Assembly.GetReferencedAssemblies();
        string[] names = references
            .Select(reference => reference.Name ?? "")
            .ToArray();

        string[] forbidden =
        [
            "Microsoft.EntityFrameworkCore",
            "Microsoft.EntityFrameworkCore.Sqlite",
            "Microsoft.EntityFrameworkCore.Relational",
            "Microsoft.AspNetCore",
            "Microsoft.AspNetCore.App",
            "Microsoft.Data.Sqlite",
            "Infrastructure",
            "Api",
            "Cli",
            "Web"
        ];

        foreach (string name in names)
        {
            Assert.DoesNotContain(
                forbidden,
                item => name.Equals(item, StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith(item + ".", StringComparison.OrdinalIgnoreCase));
        }
    }
}

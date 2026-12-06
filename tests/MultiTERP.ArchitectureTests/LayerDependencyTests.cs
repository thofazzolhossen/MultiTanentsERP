using MultiTERP.Application;
using MultiTERP.Domain.Common;
using MultiTERP.Infrastructure.Persistence;
using MultiTERP.Web.Controllers;
using Xunit;

namespace MultiTERP.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private static IEnumerable<string> References(Type type) =>
        type.Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

    [Fact]
    public void Domain_has_no_framework_or_outer_layer_dependencies()
    {
        var refs = References(typeof(BaseEntity)).ToList();

        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("MultiTERP.Infrastructure", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("MultiTERP.Web", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_web()
    {
        var refs = References(typeof(DependencyInjection)).ToList();

        Assert.DoesNotContain(refs, r => r.StartsWith("MultiTERP.Infrastructure", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(refs, r => r.StartsWith("MultiTERP.Web", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_web()
    {
        var refs = References(typeof(ApplicationDbContext)).ToList();
        Assert.DoesNotContain(refs, r => r.StartsWith("MultiTERP.Web", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Web_is_the_composition_root()
    {
        var refs = References(typeof(AccountController)).ToList();

        Assert.Contains(refs, r => r.StartsWith("MultiTERP.Application", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(refs, r => r.StartsWith("MultiTERP.Infrastructure", StringComparison.OrdinalIgnoreCase));
    }
}

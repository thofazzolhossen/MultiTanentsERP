using MultiTERP.Shared.Enums;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class CrudActionTests
{
    [Fact]
    public void Combines_flags_and_short_string()
    {
        var flags = CrudAction.Create | CrudAction.Read;

        Assert.True(flags.Has(CrudAction.Create));
        Assert.True(flags.Has(CrudAction.Read));
        Assert.False(flags.Has(CrudAction.Update));
        Assert.Equal("CR--", flags.ToShortString());
        Assert.Equal(CrudAction.Full, CrudAction.Create | CrudAction.Read | CrudAction.Update | CrudAction.Delete);
    }

    [Fact]
    public void None_only_matches_none()
    {
        Assert.True(CrudAction.None.Has(CrudAction.None));
        Assert.False(CrudAction.Read.Has(CrudAction.None));
    }
}

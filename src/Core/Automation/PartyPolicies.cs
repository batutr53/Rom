using BabeMacro.Core.Models;

namespace BabeMacro.Core.Automation;

public static class PartyPolicies
{
    public static PartyMemberStatus? SelectHealTarget(IEnumerable<PartyMemberStatus> members)
    {
        return members
            .Where(member => member.IsVisible && !member.IsDead && member.NeedsHeal)
            .OrderByDescending(member => GetRolePriority(member.Role) + ((100 - member.HpPercent) * 2))
            .FirstOrDefault();
    }

    public static int GetRolePriority(PartyRole role)
    {
        return role switch
        {
            PartyRole.Tank => 100,
            PartyRole.Healer => 90,
            PartyRole.Self => 85,
            PartyRole.Dps => 50,
            PartyRole.Support => 40,
            _ => 0
        };
    }
}

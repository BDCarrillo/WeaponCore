using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using ProtoBuf;
using VRage;
using VRage.Collections;
using VRageMath;
using static CoreSystems.Support.WeaponDefinition;
using static CoreSystems.Support.WeaponDefinition.AmmoDef.EwarDef;
using static CoreSystems.Support.WeaponDefinition.AmmoDef.EwarDef.PushPullDef;
using static CoreSystems.Support.WeaponDefinition.AmmoDef.EwarDef.EwarType;
using static CoreSystems.Projectiles.Projectiles;

namespace CoreSystems.Support
{
    internal static class DSCoreResistanceIds
    {
        internal static readonly Dictionary<EwarType, string> EwarStringIds = new Dictionary<EwarType, string>
        {
            { JumpNull, "WeaponCore.Ewar.JumpNull" },
            { EnergySink, "WeaponCore.Ewar.EnergySink" },
            { Anchor, "WeaponCore.Ewar.Anchor" },
            { Emp, "WeaponCore.Ewar.Emp" },
            { Offense, "WeaponCore.Ewar.Offense" },
            { Nav, "WeaponCore.Ewar.Nav" },
            { Dot, "WeaponCore.Ewar.Dot" },
            { Push, "WeaponCore.Ewar.Push" },
            { Pull, "WeaponCore.Ewar.Pull" },
            { Tractor, "WeaponCore.Ewar.Tractor" },
        };

        internal const string EwarAllEmp = "WeaponCore.Ewar.AllEmp";

        internal const string WeaponRecoil = "WeaponCore.Weapon.RecoilMultiplier";
        internal const string WeaponDamageMultiplier = "WeaponCore.Weapon.DamageMultiplier";

        internal const string ImpactShieldImpulse = "WeaponCore.Impact.ShieldImpulseMultiplier";
    }
}

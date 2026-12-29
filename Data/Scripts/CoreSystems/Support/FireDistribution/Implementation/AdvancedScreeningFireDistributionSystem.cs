using CoreSystems.Platform;

namespace WeaponCore.Data.Scripts.CoreSystems.Support.FireDistribution.Implementation
{
    /// <summary>
    ///     Fire distribution system that tries to distribute fire evenly, using seekers.
    /// </summary>
    internal sealed class AdvancedScreeningFireDistributionSystem : AdvancedFireDistributionSystem
    {
        public AdvancedScreeningFireDistributionSystem(FireDistributionManager manager) : base(manager)
        {
            
        }
        
        public override bool IsWeaponForSystem(Weapon weapon)
        {
            return FireDistributionSupport.IsValidWeaponForFireDistribution(weapon) && weapon.System.AdvancedFireDistribution && !(weapon.System.AllowSwitchTargetPriority ? weapon.Comp?.MasterOverrides?.TargetClosest ?? weapon.System.ClosestFirst : weapon.System.ClosestFirst);
        }

        protected override void SetupTickStartCore()
        {
            base.SetupTickStartCore();
            
            FireDistributionSupport.InsertionSortBySeekers(Matrix);
            
            // Copy new indices after sorting:
            Matrix.CopyIndices();
            
            ComputeAssignments();
        }
    }
}
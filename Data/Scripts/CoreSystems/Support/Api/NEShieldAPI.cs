using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage;
using VRage.Game.Entity;
using VRage.Utils;
using VRageMath;

namespace CoreSystems.Support
{
    /// <summary>
    /// Standalone API client for NE Shields (hull-conforming mesh + SDF energy shields).
    /// Communicates via ModMessage channel 3651874886 with safe fallback when either side
    /// is on an older revision.
    /// </summary>
    internal class NEShieldAPI
    {
        public const int ExpectedApiVersion = 1;
        public const long Channel = 3651874886L;

        private bool _registered;
        private Func<bool> _hasActiveShields;
        private Func<LineD, Vector3D, long, bool, MyTuple<MyEntity, Vector3D, Vector3D, double>?> _intersectLine;
        private Func<BoundingSphereD, Vector3D, long, bool, MyTuple<MyEntity, Vector3D, Vector3D, double>?> _intersectSphere;
        private Func<MyEntity, Vector3D, long, float, float, bool, bool, bool, float, float> _damageShield;
        private Func<MyEntity, MyTuple<bool, float, float, float, float>> _getShieldInfo;
        private Func<MyEntity, bool> _isGridProtected;
        private Func<MyEntity, MyEntity, bool> _isSameShield;

        public bool IsReady { get; private set; }

        public bool Load()
        {
            if (!_registered && MyAPIGateway.Utilities != null)
            {
                _registered = true;
                MyAPIGateway.Utilities.RegisterMessageHandler(Channel, HandleMessage);
            }

            if (!IsReady && MyAPIGateway.Utilities != null)
                MyAPIGateway.Utilities.SendModMessage(Channel, "ApiEndpointRequest");

            return IsReady;
        }

        public void Unload()
        {
            if (_registered && MyAPIGateway.Utilities != null)
            {
                _registered = false;
                MyAPIGateway.Utilities.UnregisterMessageHandler(Channel, HandleMessage);
            }

            IsReady = false;
            _hasActiveShields = null;
            _intersectLine = null;
            _intersectSphere = null;
            _damageShield = null;
            _getShieldInfo = null;
            _isGridProtected = null;
            _isSameShield = null;
        }

        private void HandleMessage(object obj)
        {
            if (IsReady)
                return;

            var dict = obj as IReadOnlyDictionary<string, Delegate>;
            if (dict == null)
                return;

            try
            {
                Delegate versionDel;
                if (dict.TryGetValue("GetApiVersion", out versionDel))
                {
                    var getVersion = versionDel as Func<int>;
                    if (getVersion != null && getVersion() != ExpectedApiVersion)
                    {
                        MyLog.Default.WriteLine("[WeaponCore] NEShieldAPI version mismatch, falling back safely.");
                        return;
                    }
                }

                if (!AssignRequired(dict, "HasActiveShields", ref _hasActiveShields) ||
                    !AssignRequired(dict, "IntersectLine", ref _intersectLine) ||
                    !AssignRequired(dict, "IntersectSphere", ref _intersectSphere) ||
                    !AssignRequired(dict, "DamageShield", ref _damageShield))
                {
                    MyLog.Default.WriteLine("[WeaponCore] NEShieldAPI missing required endpoint, falling back safely.");
                    ClearDelegates();
                    return;
                }

                AssignOptional(dict, "GetShieldInfo", ref _getShieldInfo);
                AssignOptional(dict, "IsGridProtected", ref _isGridProtected);
                AssignOptional(dict, "IsSameShield", ref _isSameShield);

                IsReady = true;
                MyLog.Default.WriteLine("[WeaponCore] NEShieldAPI connected.");
            }
            catch (Exception ex)
            {
                ClearDelegates();
                MyLog.Default.WriteLine("[WeaponCore] NEShieldAPI init error: " + ex);
            }
        }

        private void ClearDelegates()
        {
            IsReady = false;
            _hasActiveShields = null;
            _intersectLine = null;
            _intersectSphere = null;
            _damageShield = null;
            _getShieldInfo = null;
            _isGridProtected = null;
            _isSameShield = null;
        }

        private static bool AssignRequired<T>(IReadOnlyDictionary<string, Delegate> dict, string name, ref T field) where T : class
        {
            Delegate del;
            if (!dict.TryGetValue(name, out del))
                return false;
            field = del as T;
            return field != null;
        }

        private static void AssignOptional<T>(IReadOnlyDictionary<string, Delegate> dict, string name, ref T field) where T : class
        {
            Delegate del;
            if (dict.TryGetValue(name, out del))
                field = del as T;
        }

        /// <summary>Fast thread-safe check whether any NE shield shell is currently protecting a grid.</summary>
        public bool HasActiveShields()
        {
            var fn = _hasActiveShields;
            return fn != null && fn();
        }

        /// <summary>
        /// Thread-safe segment test against all active hull-conforming NE shield shells.
        /// Returns (shieldGrid, worldHitPos, worldHitNormal, hitDistance) or null.
        /// </summary>
        public MyTuple<MyEntity, Vector3D, Vector3D, double>? IntersectLine(LineD line, Vector3D origin, long firingGridId, bool allowSelfDamage)
        {
            var fn = _intersectLine;
            return fn != null ? fn(line, origin, firingGridId, allowSelfDamage) : null;
        }

        /// <summary>
        /// Thread-safe sphere test against all active hull-conforming NE shield shells.
        /// Returns (shieldGrid, worldHitPos, worldHitNormal, hitDistance) or null.
        /// </summary>
        public MyTuple<MyEntity, Vector3D, Vector3D, double>? IntersectSphere(BoundingSphereD sphere, Vector3D origin, long firingGridId, bool allowSelfDamage)
        {
            var fn = _intersectSphere;
            return fn != null ? fn(sphere, origin, firingGridId, allowSelfDamage) : null;
        }

        /// <summary>
        /// Main-thread damage/heal/EWAR delivery to an NE shield. Returns unabsorbed overflow damage.
        /// </summary>
        public float DamageShield(MyEntity shieldGrid, Vector3D hitPos, long attackerId, float primaryDamage, float areaDamage, bool isEnergy, bool isHeal, bool isEwarEmp, float heatScaler)
        {
            var fn = _damageShield;
            return fn != null ? fn(shieldGrid, hitPos, attackerId, primaryDamage, areaDamage, isEnergy, isHeal, isEwarEmp, heatScaler) : primaryDamage + areaDamage;
        }

        /// <summary>
        /// Main-thread HUD query: (shieldActive, hpPercent 0..100, overheatPercent 0..200+, currentHp, maxHp).
        /// </summary>
        public MyTuple<bool, float, float, float, float> GetShieldInfo(MyEntity entity)
        {
            var fn = _getShieldInfo;
            return fn != null ? fn(entity) : new MyTuple<bool, float, float, float, float>();
        }

        /// <summary>True if the grid currently has an active protecting NE shield.</summary>
        public bool IsGridProtected(MyEntity entity)
        {
            var fn = _isGridProtected;
            return fn != null && fn(entity);
        }

        /// <summary>True if both grids are protected by the same NE shield instance.</summary>
        public bool IsSameShield(MyEntity gridA, MyEntity gridB)
        {
            var fn = _isSameShield;
            return fn != null && fn(gridA, gridB);
        }
    }
}

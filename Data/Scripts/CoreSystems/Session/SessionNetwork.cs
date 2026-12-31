using System;
using System.Collections.Generic;
using System.Text;
using CoreSystems.Platform;
using CoreSystems.Projectiles;
using CoreSystems.Support;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Game.Entity;
using VRageMath;
using WeaponCore.Data.Scripts.CoreSystems.Support;
// ReSharper disable ForCanBeConvertedToForeach

namespace CoreSystems
{
    public partial class Session
    {
        private void StringReceived(ushort channelId, byte[] rawData, ulong senderId, bool fromServer)
        {
            try
            {
                var message = Encoding.UTF8.GetString(rawData, 0, rawData.Length); 
                if (string.IsNullOrEmpty(message)) return;

                if (!fromServer)
                {
                    DebugLog.Warning($"Error: message {message} from sender {senderId} was not server!");
                    return;
                }

                var firstChar = message[0];
                int logId;
                if (!int.TryParse(firstChar.ToString(), out logId))
                    return;
                message = message.Substring(1);

                switch (logId) {
                    case 0: {
                        Log.LineShortDate(message);
                        break;
                    }
                    case 1: {
                        Log.LineShortDate(message, Log.PerfLog);
                        break;
                    }
                    case 2: {
                        Log.LineShortDate(message, Log.StatsLog);
                        break;
                    }
                    case 3: { 
                        Log.LineShortDate(message, Log.NetLog);
                        break;
                    }
                    case 4: {
                        Log.LineShortDate(message);
                        break;
                    }
                    default:
                        Log.LineShortDate(message);
                        break;
                }
            }
            catch (Exception ex) { Log.Line($"Exception in StringReceivedPacket: {ex}"); }
        }

        #region NewClientSwitch

        private void ClientReceivedPacket(ushort channelId, byte[] rawData, ulong senderId, bool fromServer)
        {
            try
            {
                var packet = MyAPIGateway.Utilities.SerializeFromBinary<Packet>(rawData);
                if (packet == null)
                {
                    Log.Line("ClientReceivedPacket null packet");
                    return;
                }

                packet.SenderId = senderId;

                if (packet.PType == PacketType.PingPong)
                {
                    var ping = (PingPacket)packet;
                    ClientOwlTicks = ping.OwlTicks;
                    PingPong(ping.RelativeTime);
                    return;
                }
                var packetSize = rawData.Length;
                var report = Reporter.ReportPool.Get();
                report.Receiver = NetworkReporter.Report.Received.Client;
                report.PacketSize = packetSize;
                Reporter.ReportData[packet.PType].Add(report);
                var packetObj = PacketObjPool.Get();
                packetObj.ErrorPacket.RecievedTick = Tick;
                packetObj.Packet = packet; packetObj.PacketSize = packetSize; packetObj.Report = report;
                ProccessClientPacket(packetObj);
            }
            catch (Exception ex) { Log.Line($"Exception in ClientReceivedPacket: {ex}", null, true); }
        }

        private bool ProccessClientPacket(PacketObj packetObj, bool firstRun = true)
        {
            try {
                var invalidType = false;
                switch (packetObj.Packet.PType) {

                    case PacketType.ShootSync:
                    {
                        ClientShootSyncs(packetObj);
                        break;
                    }
                    case PacketType.AdvProjectileSpawnSyncs:
                    {
                        ClientAdvProjectileSpawnSync(packetObj);
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    }
                    case PacketType.AdvProjectileDeathSyncs:
                    {
                        HandleClientAdvProjectileDeathSync(packetObj);
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    }
                    case PacketType.AdvProjectileUpdateTargetSyncs:
                    {
                        HandleClientAdvProjectileTargetSync(packetObj);
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    }
                    case PacketType.AdvProjectilePositionSyncs:
                    {
                        HandleClientAdvProjectilePositionSyncBatch(packetObj);
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    }
                    case PacketType.AimTargetUpdate: 
                    {
                            ClientFakeTargetUpdate(packetObj);
                            break;
                    }
                    case PacketType.PaintedTargetUpdate:
                    {
                            ClientPaintedTargetUpdate(packetObj);
                            break;
                    }
                    case PacketType.PlayerIdUpdate: 
                    {
                            ClientPlayerIdUpdate(packetObj); 
                            break;
                    }
                    case PacketType.ServerData:
                    {
                        ClientServerData(packetObj);
                        break;
                    }
                    case PacketType.Construct:
                    {
                        ClientConstruct(packetObj);
                        break;
                    }
                    case PacketType.ConstructFoci:
                    {
                        ClientConstructFoci(packetObj);
                        break;
                    }
                    case PacketType.AiData: 
                    {
                        ClientAiDataUpdate(packetObj);
                        break;
                    }
                    case PacketType.WeaponComp:
                    {
                        ClientWeaponComp(packetObj);
                        break;
                    }
                    case PacketType.WeaponState:
                    {
                        ClientWeaponState(packetObj);
                        break;
                    }
                    case PacketType.UpgradeComp:
                    {
                        ClientUpgradeComp(packetObj);
                        break;
                    }
                    case PacketType.UpgradeState:
                    {
                        ClientUpgradeState(packetObj);
                        break;
                    }
                    case PacketType.SupportComp:
                    {
                        ClientSupportComp(packetObj);
                        break;
                    }
                    case PacketType.SupportState:
                    {
                        ClientSupportState(packetObj);
                        break;
                    }
                    case PacketType.ControlComp:
                    {
                        ClientControlComp(packetObj);
                        break;
                    }
                    case PacketType.ControlOnOff:
                    {
                        ClientControlOnOff(packetObj);
                        break;
                    }
                    case PacketType.ControlState:
                    {
                        ClientControlState(packetObj);
                        break;
                    }
                    case PacketType.WeaponReload:
                    {
                        ClientWeaponReloadUpdate(packetObj);
                        break;
                    }
                    case PacketType.WeaponAmmo:
                    {
                        ClientWeaponAmmoUpdate(packetObj);
                        break;
                    }
                    case PacketType.TargetChange:
                    {
                        ClientTargetUpdate(packetObj);
                        break;
                    }
                    case PacketType.ProblemReport: 
                    {
                        ClientSentReport(packetObj);
                        break;
                    }
                    case PacketType.ClientNotify:
                    {
                        ClientNotify(packetObj);
                        break;
                    }
                    case PacketType.EwaredBlocks:
                    {
                        ClientEwarBlocks(packetObj);
                        break;
                    }
                    case PacketType.ShootingChanged:
                    {
                        if (Settings.Enforcement.ProhibitShooting != ((ShootingChangedPacket)packetObj.Packet).Value)
                        {
                            Settings.Enforcement.ProhibitShooting = ((ShootingChangedPacket)packetObj.Packet).Value;
                            string s = $"Shooting {(Settings.Enforcement.ProhibitShooting ? "Disabled" : "Enabled")}";
                            ShowLocalNotify(s, 5000, "White");
                            Log.Line(s);
                            }

                            break;
                    }
                    case PacketType.WeaponHeatSync:
                    {
                        HandleClientWeaponHeatSync(packetObj);
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    }
                    case PacketType.DebugTogglePacket:
                        if (((DebugTogglePacket)packetObj.Packet).Value != DebugMod)
                        {
                            DebugMod = ((DebugTogglePacket)packetObj.Packet).Value;
                            string s = $"Debug changed from server: now {DebugMod}";
                            ShowLocalNotify(s, 5000, "White");
                            Log.Line(s);
                        }
                        break;
                    case PacketType.AdvProjectileStageSync:
                        HandleAdvProjStagePacket(packetObj);
                        break;
                    case PacketType.ApproachStartStorageSync:
                        HandleApproachStartStorageSync(packetObj);
                        break;
                    case PacketType.DeltaVUsedSync:
                        Projectile p;
                        var usedNetId = ((DeltaVUsedPacket)packetObj.Packet).NetId;
                        if (ProjectilesByNetId.TryGetValue(usedNetId, out p))
                            p.Info.TotalAcceleration = double.MaxValue;
                        else
                            PendingDeltaVUsed[usedNetId] = Tick + 600;
                        packetObj.Packet.CleanUp();
                        packetObj.Report.PacketValid = true;
                        break;
                    case PacketType.Invalid:
                    {
                        Log.Line($"invalid packet: {packetObj.PacketSize} - {packetObj.Packet.PType}");
                        invalidType = true;
                        packetObj.Report.PacketValid = false;
                        break;
                    }
                    default:
                    {
                        Log.LineShortDate(
                            $"        [BadClientPacket] Type:{packetObj.Packet.PType} - Size:{packetObj.PacketSize}",
                            Log.NetLog);
                        Reporter.ReportData[PacketType.Invalid].Add(packetObj.Report);
                        invalidType = true;
                        packetObj.Report.PacketValid = false;
                        break;
                    }
                }
                if (firstRun && !packetObj.Report.PacketValid && !invalidType && !packetObj.ErrorPacket.Retry && !packetObj.ErrorPacket.NoReprocess)
                {
                    if (!ClientSideErrorPkt.Contains(packetObj))
                        ClientSideErrorPkt.Add(packetObj);
                    else
                        Log.Line($"ClientSideErrorPkt: this should be impossible: {packetObj.Packet.PType}");
                }

                if (firstRun)  {

                    ClientSideErrorPkt.ApplyChanges();
                    
                    if (!ClientSideErrorPkt.Contains(packetObj))  {
                        ClientPacketsToClean.Add(packetObj);
                        return true;
                    }
                }
            }
            catch (Exception ex) { Log.Line($"Exception in ProccessClientPacket: {ex} - packetSize:{packetObj?.PacketSize} - pObjNull:{packetObj == null} - packetNull:{packetObj?.Packet == null} - error:{packetObj?.ErrorPacket == null} - report:{packetObj?.Report == null}"); }
            return false;
        }
        #endregion

        #region NewServerSwitch
        internal void ProccessClientPacketsForServer()
        {
            if (!IsClient || !MpActive)
            {
                Log.Line("trying to process client packets on a non-client");
                PacketsToServer.Clear();
                return;
            }

            for (int i = 0; i < PacketsToServer.Count; i++)
                MyModAPIHelper.MyMultiplayer.Static.SendMessageToServer(ServerPacketId, MyAPIGateway.Utilities.SerializeToBinary(PacketsToServer[i]), true);

            PacketsToServer.Clear();
        }

        private void ProccessServerPacket(ushort channelId, byte[] rawData, ulong senderId, bool fromServer)
        {
            var packet = MyAPIGateway.Utilities.SerializeFromBinary<Packet>(rawData);
            if (packet == null) return;

            packet.SenderId = senderId;

            if (packet.PType == PacketType.PingPong)
            {
                RecordClientLatency((PingPacket)packet);
                return;
            }

            var packetSize = rawData.Length;

            var report = Reporter.ReportPool.Get();
            report.Receiver = NetworkReporter.Report.Received.Server;
            report.PacketSize = packetSize;
            Reporter.ReportData[packet.PType].Add(report);

            var packetObj = PacketObjPool.Get();
            packetObj.ErrorPacket.RecievedTick = Tick;
            packetObj.Packet = packet; packetObj.PacketSize = packetSize; packetObj.Report = report;

            switch (packetObj.Packet.PType) {

                case PacketType.ForceReload:
                {
                    ServerForceReload(packetObj);
                    break;
                }
                case PacketType.BlackListRequest:
                {
                    ServerBlackList(packetObj);
                    break;
                }
                case PacketType.ShootSync:
                {
                    ServerShootSyncs(packetObj);
                    break;
                }
                case PacketType.ActiveControlUpdate: {
                    ServerActiveControlUpdate(packetObj);
                    break;
                }
                case PacketType.AimTargetUpdate: {
                    ServerAimTargetUpdate(packetObj);
                    break;
                }
                case PacketType.PaintedTargetUpdate:
                {
                    ServerPaintedTargetUpdate(packetObj);
                    break;
                }
                case PacketType.AmmoCycleRequest: {
                    ServerAmmoCycleRequest(packetObj);
                    break;
                }
                case PacketType.ReticleUpdate: {
                    ServerReticleUpdate(packetObj);
                    break;
                }
                case PacketType.CountingDownUpdate:
                {
                    ServerCountingDownUpdate(packetObj);
                    break;
                }
                case PacketType.PlayerControlRequest:
                {
                    ServerPlayerControlRequest(packetObj);
                    break;
                }
                case PacketType.ClientAiAdd:
                case PacketType.ClientAiRemove: {
                    ServerClientAiExists(packetObj);
                    break;
                }
                case PacketType.OverRidesUpdate: {
                    ServerOverRidesUpdate(packetObj);
                    break;
                }
                case PacketType.WeaponOverridesUpdate: {
                    ServerWeaponOverridesUpdate(packetObj);
                    break;
                }
                case PacketType.UserTagUpdate: {
                    ServerUserTagUpdate(packetObj);
                    break;
                }
                case PacketType.RequestDroneSet:
                {
                    ServerDroneUpdate(packetObj);
                    break;
                }
                case PacketType.ClientReady:
                {
                        ServerClientReady(packetObj);
                    break;
                }
                case PacketType.ClientAmmoRequest:
                {
                    ServerClientAmmoRequest(packetObj);
                    break;
                }
                case PacketType.RequestShootUpdate: {
                    //ServerRequestShootUpdate(packetObj);
                    break;
                }
                case PacketType.FixedWeaponHitEvent: {
                    ServerFixedWeaponHitEvent(packetObj);
                    break;
                }
                case PacketType.RequestSetRof:
                case PacketType.RequestSetReportTarget:
                case PacketType.RequestSetOverload:
                case PacketType.RequestSetRange:
                case PacketType.RequestSetDps:
                case PacketType.RequestSetGravity:
                {
                    ServerUpdateSetting(packetObj);
                    break;
                }
                case PacketType.FocusUpdate:
                case PacketType.FocusLockUpdate:
                case PacketType.ReleaseActiveUpdate: {
                    ServerFocusUpdate(packetObj);
                    break;
                }
                case PacketType.ProblemReport: {
                    ServerRequestReport(packetObj);
                    break;
                }
                case PacketType.TerminalMonitor: {
                    ServerTerminalMonitor(packetObj);
                    break;
                }
                case PacketType.ShootingChanged:
                    if (MyAPIGateway.Session.IsUserAdmin(packet.SenderId) && MyAPIGateway.Multiplayer.IsServer)
                    {
                        var prevValue = Settings.Enforcement.ProhibitShooting;
                        Settings.Enforcement.ProhibitShooting = ((ShootingChangedPacket)packet).Value;

                        if (prevValue == Settings.Enforcement.ProhibitShooting)
                            break;

                        if (!MyAPIGateway.Utilities.IsDedicated)
                            ShowLocalNotify($"Shooting {(Settings.Enforcement.ProhibitShooting ? "Disabled" : "Enabled")}", 5000, "White");

                        PacketsToClient.Add(new PacketInfo
                        {
                            Packet = new ShootingChangedPacket
                            {
                                PType = PacketType.ShootingChanged,
                                Value = Settings.Enforcement.ProhibitShooting,
                            },
                            Entity = null,
                            Function = null,
                            SingleClient = false,
                        });
                        Log.Line($"Shooting {(Settings.Enforcement.ProhibitShooting ? "Disabled" : "Enabled")}");
                    }
                    break;
                case PacketType.DebugTogglePacket:
                    
                    if (MyAPIGateway.Session.IsUserAdmin(packet.SenderId) && MyAPIGateway.Multiplayer.IsServer)
                    {
                        var prevValue = DebugMod;
                        DebugMod = ((DebugTogglePacket)packetObj.Packet).Value;

                        if (prevValue == DebugMod)
                            break;

                        if (!MyAPIGateway.Utilities.IsDedicated)
                            ShowLocalNotify($"Debug set to {DebugMod}", 5000, "White");

                        PacketsToClient.Add(new PacketInfo
                        {
                            Packet = new DebugTogglePacket
                            {
                                PType = PacketType.DebugTogglePacket,
                                Value = DebugMod,
                            },
                            Entity = null,
                            Function = null,
                            SingleClient = false,
                        });
                        Log.Line($"Debug changed from client {packet.SenderId}: now {DebugMod}");
                    }
                    
                    break;
                default:
                    packetObj.Report.PacketValid = false;
                    Reporter.ReportData[PacketType.Invalid].Add(packetObj.Report);
                    break;
            }

            if (!packetObj.Report.PacketValid)
                Log.LineShortDate(packetObj.ErrorPacket.Error, Log.NetLog);

            PacketObjPool.Return(packetObj);
        }
        #endregion

        #region ProcessRequests

        // Not worth creating a proper networking system in WeaponCore for a single packet type.
        internal void SendAdvProjectilePositionPackets()
        {
            /*
             * Builds a queue of packets for each client.
             * The states recorded in the queue are rolled back in time by each client's estimated OWL, with some applied interpolation (for the OWL smoothing).
             */
            foreach (var packetEntry in AdvProjectilePositionFramesByNetId.Values)
            {
                var pro = packetEntry.Pro;
                var buffer = pro.Info.AdvSyncPositionBuffer;
                
                if (buffer.Count == 0 || pro.Info.AdvSyncId == 0)
                {
                    continue;
                }
                var clients = pro.Info.AdvSyncClients;
                for (var clientIndex = 0; clientIndex < clients.Count; clientIndex++)
                {
                    var steamId = clients[clientIndex];
                    
                    Queue<AdvProjectilePositionFrame> batch;
                    if (!AdvProjectilePositionQueueBySteamId.TryGetValue(steamId, out batch))
                    {
                        batch = AdvProjectilePositionQueuePool.Count > 0
                            ? AdvProjectilePositionQueuePool.Pop()
                            : new Queue<AdvProjectilePositionFrame>();
                        
                        AdvProjectilePositionQueueBySteamId.Add(steamId, batch);
                    }

                    TickLatency latency;
                    if (!PlayerTickLatency.TryGetValue(steamId, out latency))
                    {
                        latency = new TickLatency
                        {
                            CurrentLatency = 0,
                            PreviousLatency = 0
                        };
                    }

                    var newIdx = (int)Math.Floor(latency.CurrentLatency);
                    var oldIdx = newIdx + 1;

                    newIdx = MathHelper.Clamp(newIdx, 0, buffer.Count - 1);
                    oldIdx = MathHelper.Clamp(oldIdx, 0, buffer.Count - 1);

                    AdvProjectilePositionFrame adjustedFrame;
                    if (newIdx == oldIdx)
                    {
                        adjustedFrame = buffer.GetHistory(newIdx);
                    }
                    else
                    {
                        var oldFrame = buffer.GetHistory(oldIdx);
                        var newFrame = buffer.GetHistory(newIdx);
                        var t = latency.CurrentLatency - newIdx;
                        
                        adjustedFrame = new AdvProjectilePositionFrame
                        {
                            NetId = pro.Info.AdvSyncId,
                            RandOffsetDir = newFrame.RandOffsetDir,
                            OffsetTarget = newFrame.OffsetTarget,
                            AngleVariance = newFrame.AngleVariance,
                            
                            // Interpolate between these two states using the smoothed OWL.
                            WorldPosition = Vector3D.Lerp(newFrame.WorldPosition, oldFrame.WorldPosition, t),
                            Velocity = Vector3.Lerp(newFrame.Velocity, oldFrame.Velocity, t),
                            PrevVelocity0 = Vector3.Lerp(newFrame.PrevVelocity0, oldFrame.PrevVelocity0, t),
                            PrevVelocity1 = Vector3.Lerp(newFrame.PrevVelocity1, oldFrame.PrevVelocity1, t),
                            InheritedSpeed = newFrame.InheritedSpeed.HasValue || oldFrame.InheritedSpeed.HasValue ? (float?)MathHelper.Lerp(newFrame.InheritedSpeed ?? 0, oldFrame.InheritedSpeed ?? 0, (float)t) : null,
                            RelativeAge = newFrame.RelativeAge.HasValue && oldFrame.RelativeAge.HasValue ? MathHelper.Lerp(newFrame.RelativeAge.Value, oldFrame.RelativeAge.Value, (float)t) : newFrame.RelativeAge,
                            Health = newFrame.Health,
                            Frags = newFrame.Frags,
                            LastFragTime = newFrame.LastFragTime,
                            Random = newFrame.Random
                        };
                    }
                    adjustedFrame.Random = buffer.GetHistory(0).Random;
                    adjustedFrame.ApproachChangeCount = buffer.GetHistory(0).ApproachChangeCount;
                    batch.Enqueue(adjustedFrame);
                }
            }
            
            AdvProjectilePositionFramesByNetId.Clear();

            var protoContainer = new AdvProjectilePositionBatchPacket
            {
                PType = PacketType.AdvProjectilePositionSyncs
            };
            
            const int framesPerPacket = 4;
            
            /*
             * Chunks the queues to a limited binary size for unreliable transport and sends packets stamped with a sequence ID.
             */
            foreach (var kvp in AdvProjectilePositionQueueBySteamId)
            {
                var steamId = kvp.Key;
                var queue = kvp.Value;

                while (queue.Count > 0)
                {
                    protoContainer.Data.Add(queue.Dequeue());

                    if (protoContainer.Data.Count == framesPerPacket || queue.Count == 0)
                    {
                        protoContainer.SequenceId = AdvSyncSequenceCounter++;
                        
                        MyModAPIHelper.MyMultiplayer.Static.SendMessageTo(
                            ClientPacketId, 
                            MyAPIGateway.Utilities.SerializeToBinary(protoContainer),
                            steamId,
                            false
                        );
                        
                        protoContainer.Data.Clear();
                    }
                }
                
                AdvProjectilePositionQueuePool.Push(queue);
            }
            
            protoContainer.CleanUp();
            
            AdvProjectilePositionQueueBySteamId.Clear();
        }

        // Extracted legacy logic from that method.
        internal void GetPlayersInRangeForPacket(MyEntity contextEntity, List<IMyPlayer> results)
        {
             var entityId = contextEntity?.GetTopMostParent().EntityId ?? -1;
             
             foreach (var p in Players.Values)
             {
                 var steamId = p.SteamUserId;
                 var sendPacket = contextEntity == null;
                
                 if (!sendPacket)
                 {
                     HashSet<long> entityIds;
                     if (!PlayerEntityIdInRange.TryGetValue(steamId, out entityIds))
                     {
                         continue;
                     }
                     
                     if (entityIds.Contains(entityId))
                     {
                         sendPacket = true;
                     }
                     else
                     {
                         Ai rootAi;
                         CoreComponent comp;
                         var notGrid = !(contextEntity is MyCubeBlock);
                         var entity = notGrid && IdToCompMap.TryGetValue(contextEntity.EntityId, out comp) ? comp.TopEntity : contextEntity.GetTopMostParent();
                         if (entity != null && EntityToMasterAi.TryGetValue(entity, out rootAi) && PlayerEntityIdInRange[steamId].Contains(rootAi.TopEntity.EntityId))
                         {
                             sendPacket = true;
                         }
                     }
                 }

                 if (sendPacket)
                 {
                     results.Add(p);
                 }
             }
        }
        
        internal void ProcessServerPacketsForClients()
        {
            if (!IsServer || !MpActive)
            {
                Log.Line("trying to process server packets on a non-server");
                return;
            }

            PrunedPacketsToClient.Transfer(PacketsToClient);
            
            if (AdvProjectilePositionFramesByNetId.Count > 0)
            {
                SendAdvProjectilePositionPackets();
            }
            
            for (var i = 0; i < PacketsToClient.Count; i++)
            {
                var packetInfo = PacketsToClient[i];

                // I fucking hate this. Who wrote it?
                var sPlayerId = packetInfo.SpecialPlayerId;
                var hasRewritePlayer = sPlayerId > 0 && packetInfo.Function != null;
                var addOwl = sPlayerId == long.MinValue && packetInfo.Function != null;
                var hasSkipPlayer = !hasRewritePlayer && sPlayerId > 0;
                var packet = packetInfo.Packet;
                var reliable = !packetInfo.Unreliable;
                var bytes = MyAPIGateway.Utilities.SerializeToBinary(packet);
                var mustDeliver = packetInfo.MustDeliverClients;
                packetInfo.DeliveredClients?.Clear();
                if (packetInfo.SingleClient)
                {
                    MyModAPIHelper.MyMultiplayer.Static.SendMessageTo(ClientPacketId, bytes, packet.SenderId, reliable);
                    packetInfo.DeliveredClients?.Add(packet.SenderId);
                }
                else
                {
                    var entityId = packetInfo.Entity?.GetTopMostParent().EntityId ?? -1;
                    foreach (var p in Players)
                    {
                        var steamId = p.Value.SteamUserId;
                        var notSender = steamId != packet.SenderId;
                        
                        var specialPlayer = sPlayerId == p.Key;
                        var skipPlayer = hasSkipPlayer && specialPlayer;

                        byte[] bytesRewrite = null;
                        var rewrite = specialPlayer && hasRewritePlayer || addOwl;
                        if (rewrite)
                        {
                            bytesRewrite = MyAPIGateway.Utilities.SerializeToBinary((Packet)packetInfo.Function(packet, steamId));
                        }
                        
                        var sendPacket = notSender && packetInfo.Entity == null;
                        if (notSender && !sendPacket && mustDeliver != null)
                        {
                            for (var j = 0; j < mustDeliver.Count; j++) // why is this faster than List.Contains :(
                            {
                                if (mustDeliver[j] == steamId)
                                {
                                    sendPacket = true;
                                    break;
                                }
                            }
                        }
                        if (!sendPacket && !skipPlayer && notSender)
                        {
                            HashSet<long> entityIds;
                            if (PlayerEntityIdInRange.TryGetValue(steamId, out entityIds))
                            {
                                if (entityIds.Contains(entityId))
                                {
                                    sendPacket = true;
                                }
                                else
                                {
                                    Ai rootAi;
                                    CoreComponent comp;
                                    var notGrid = packetInfo.Entity != null && !(packetInfo.Entity is MyCubeBlock);
                                    var entity = notGrid && IdToCompMap.TryGetValue(packetInfo.Entity.EntityId, out comp) ? comp.TopEntity : packetInfo.Entity.GetTopMostParent();
                                    if (entity != null && EntityToMasterAi.TryGetValue(entity, out rootAi) && PlayerEntityIdInRange[steamId].Contains(rootAi.TopEntity.EntityId))
                                    {
                                        sendPacket = true;
                                    }
                                }
                            }
                        }

                        if (sendPacket)
                        {
                            MyModAPIHelper.MyMultiplayer.Static.SendMessageTo(
                                ClientPacketId, 
                                rewrite ? bytesRewrite : bytes,
                                steamId,
                                reliable
                            );
                            packetInfo.DeliveredClients?.Add(steamId);
                        }
                    }
                }

                if (mustDeliver != null)
                {
                    mustDeliver.Clear();
                    ULongListPool.Return(mustDeliver);
                }
            }

            ServerPacketsForClientsClean();
        }

        private void ServerPacketsForClientsClean()
        {
            /*if (Tick60)
            {
                Log.LineShortDate($"[PoolStats] - " +
                                  $"Cnt:{PacketConstructPool.Count} - " +
                                  $"Foc:{PacketConstructFociPool.Count} - " +
                                  $"Ai:{PacketAiPool.Count} - " +
                                  $"WComp:{PacketWeaponCompPool.Count} - " +
                                  $"UComp:{PacketUpgradeCompPool.Count} - " +
                                  $"SComp:{PacketSupportCompPool.Count} - " +
                                  $"CComp:{PacketControlCompPool.Count} - " +
                                  $"WSt:{PacketWeaponStatePool.Count} - " +
                                  $"USt:{PacketUpgradeStatePool.Count} - " +
                                  $"SSt:{PacketSupportStatePool.Count} - " +
                                  $"CSt:{PacketControlStatePool.Count} - " +
                                  $"Rel:{PacketReloadPool.Count} - " +
                                  $"Amm:{PacketAmmoPool.Count} - " +
                                  $"Tgt:{PacketTargetPool.Count} - " +
                                  $"ASpw:{AdvProjectileSpawnPacketPool.Count} - " +
                                  $"ADth:{AdvProjectileDeathPacketPool.Count} - " +
                                  $"ATgt:{AdvProjectileUpdateTargetPacketPool.Count} - " +
                                  $"Pos:{ProtoWeaponProPosPacketPool.Count}", Log.StatsLog);
            }*/

            for (var index = 0; index < PacketsToClient.Count; index++)
            {
                var pInfo = PacketsToClient[index];
                switch (pInfo.Packet.PType)
                {
                    case PacketType.AiData:
                    {
                        PacketAiPool.Return((AiDataPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.TargetChange:
                    {
                        PacketTargetPool.Return((TargetPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.WeaponReload:
                    {
                        PacketReloadPool.Return((WeaponReloadPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.Construct:
                    {
                        PacketConstructPool.Return((ConstructPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.ConstructFoci:
                    {
                        PacketConstructFociPool.Return((ConstructFociPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.WeaponAmmo:
                    {
                        PacketAmmoPool.Return((WeaponAmmoPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.WeaponComp:
                    {
                        PacketWeaponCompPool.Return((WeaponCompPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.WeaponState:
                    {
                        PacketWeaponStatePool.Return((WeaponStatePacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.UpgradeComp:
                    {
                        PacketUpgradeCompPool.Return((UpgradeCompPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.UpgradeState:
                    {
                        PacketUpgradeStatePool.Return((UpgradeStatePacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.SupportComp:
                    {
                        PacketSupportCompPool.Return((SupportCompPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.SupportState:
                    {
                        PacketSupportStatePool.Return((SupportStatePacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.ControlComp:
                    {
                        PacketControlCompPool.Return((ControlCompPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.ControlState:
                    {
                        PacketControlStatePool.Return((ControlStatePacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.AdvProjectileSpawnSyncs:
                    {
                        pInfo.Packet.CleanUp();
                        AdvProjectileSpawnPacketPool.Return((AdvProjectileSpawnPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.AdvProjectileDeathSyncs:
                    {
                        pInfo.Packet.CleanUp();
                        AdvProjectileDeathPacketPool.Return((AdvProjectileDeathPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.AdvProjectileUpdateTargetSyncs:
                    {
                        pInfo.Packet.CleanUp();
                        AdvProjectileUpdateTargetPacketPool.Return((AdvProjectileUpdateTargetPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.WeaponHeatSync:
                    {
                        pInfo.Packet.CleanUp();
                        PacketWeaponHeatSyncPool.Push((WeaponHeatSyncPacket)pInfo.Packet);
                        break;
                    }
                    case PacketType.DeltaVUsedSync:
                        pInfo.Packet.CleanUp();
                        DeltaVUsedPacketPool.Return((DeltaVUsedPacket)pInfo.Packet);
                        break;
                    case PacketType.AdvProjectileStageSync:
                        pInfo.Packet.CleanUp();
                        AdvProjectileStageSyncPacketPool.Return((AdvProjectileStageSyncPacket)pInfo.Packet);
                        break;
                    case PacketType.ApproachStartStorageSync:
                        pInfo.Packet.CleanUp();
                        ApproachStartStorageSyncPacketPool.Return((ApproachStartStorageSyncPacket)pInfo.Packet);
                        break;
                    default:
                    {
                        if (pInfo.HasPooledResource)
                        {
                            Log.Line($"Unreturned pooled packet {pInfo.Packet.PType}");
                        }

                        break;
                    }
                }
            }

            PacketsToClient.Clear();
        }
        
        #endregion
    }
}
